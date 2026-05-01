using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using OpenDeepWiki.EFCore;
using OpenDeepWiki.Entities;

namespace OpenDeepWiki.Services.Wiki;

/// <summary>
/// Catalog storage extension that propagates change notifications when catalog items
/// are written. Enables producer-consumer patterns where document generation can start
/// before the full catalog is finalized.
/// </summary>
public class ObservableCatalogStorage
{
    private readonly IContext _context;
    private readonly string _branchLanguageId;
    private readonly ConcurrentDictionary<string, (string Path, string Title)> _knownItems = new();
    private readonly Channel<(string Path, string Title)> _itemChannel;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Channel that streams catalog items as they are written.
    /// Document generators can read from this channel to start processing items immediately.
    /// </summary>
    public ChannelReader<(string Path, String Title)> ItemChannelReader => _itemChannel.Reader;

    public ObservableCatalogStorage(IContext context, string branchLanguageId)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _branchLanguageId = branchLanguageId ?? throw new ArgumentNullException(nameof(branchLanguageId));
        _itemChannel = Channel.CreateUnbounded<(string Path, string Title)>(new UnboundedChannelOptions
        {
            SingleReader = false,
            SingleWriter = true
        });
    }

    /// <summary>
    /// Writes the complete catalog structure and streams each leaf item to the channel
    /// as it is persisted, enabling consumers to begin document generation immediately.
    /// </summary>
    public async Task SetCatalogWithNotificationAsync(string catalogJson, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(catalogJson))
        {
            throw new ArgumentException("Catalog JSON cannot be empty.", nameof(catalogJson));
        }

        var root = JsonSerializer.Deserialize<CatalogRoot>(catalogJson, JsonOptions)
            ?? throw new ArgumentException("Invalid catalog JSON format.", nameof(catalogJson));

        // Persist to DB
        await SetCatalogAsync(catalogJson, cancellationToken);

        // Stream leaf items to the channel for immediate consumption
        foreach (var item in GetAllLeafItems(root.Items))
        {
            if (_knownItems.TryAdd(item.Path, item))
            {
                await _itemChannel.Writer.WriteAsync(item, cancellationToken);
            }
        }

        _itemChannel.Writer.Complete();
    }

    /// <summary>
    /// Gets the current catalog structure as JSON (read-only, no notifications).
    /// </summary>
    public async Task<string> GetCatalogJsonAsync(CancellationToken cancellationToken = default)
    {
        var catalogs = await _context.DocCatalogs
            .Where(c => c.BranchLanguageId == _branchLanguageId && !c.IsDeleted)
            .OrderBy(c => c.Order)
            .ToListAsync(cancellationToken);

        var root = BuildCatalogTree(catalogs);
        return JsonSerializer.Serialize(root, JsonOptions);
    }

    private async Task SetCatalogAsync(string catalogJson, CancellationToken cancellationToken)
    {
        var root = JsonSerializer.Deserialize<CatalogRoot>(catalogJson, JsonOptions)
            ?? throw new ArgumentException("Invalid catalog JSON format.", nameof(catalogJson));

        var existingCatalogs = await _context.DocCatalogs
            .Where(c => c.BranchLanguageId == _branchLanguageId && !c.IsDeleted)
            .ToListAsync(cancellationToken);

        foreach (var catalog in existingCatalogs)
        {
            catalog.MarkAsDeleted();
        }

        await CreateCatalogItemsAsync(root.Items, null, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task CreateCatalogItemsAsync(List<CatalogItem> items, string? parentId, CancellationToken cancellationToken)
    {
        foreach (var item in items)
        {
            var existingCatalog = await _context.DocCatalogs
                .FirstOrDefaultAsync(c => c.BranchLanguageId == _branchLanguageId && c.Path == item.Path, cancellationToken);

            string catalogId;
            if (existingCatalog != null)
            {
                existingCatalog.ParentId = parentId;
                existingCatalog.Title = item.Title;
                existingCatalog.Order = item.Order;
                existingCatalog.IsDeleted = false;
                existingCatalog.UpdateTimestamp();
                catalogId = existingCatalog.Id;
            }
            else
            {
                var catalog = new DocCatalog
                {
                    Id = Guid.NewGuid().ToString(),
                    BranchLanguageId = _branchLanguageId,
                    ParentId = parentId,
                    Title = item.Title,
                    Path = item.Path,
                    Order = item.Order
                };
                _context.DocCatalogs.Add(catalog);
                catalogId = catalog.Id;
            }

            if (item.Children.Count > 0)
            {
                await CreateCatalogItemsAsync(item.Children, catalogId, cancellationToken);
            }
        }
    }

    private CatalogRoot BuildCatalogTree(List<DocCatalog> catalogs)
    {
        var root = new CatalogRoot();
        var rootItems = catalogs.Where(c => c.ParentId == null).OrderBy(c => c.Order);
        foreach (var item in rootItems)
        {
            root.Items.Add(BuildCatalogItemWithChildren(item, catalogs));
        }
        return root;
    }

    private CatalogItem BuildCatalogItemWithChildren(DocCatalog catalog, List<DocCatalog> allCatalogs)
    {
        var item = new CatalogItem
        {
            Title = catalog.Title,
            Path = catalog.Path,
            Order = catalog.Order,
            Children = new List<CatalogItem>()
        };
        var children = allCatalogs.Where(c => c.ParentId == catalog.Id).OrderBy(c => c.Order);
        foreach (var child in children)
        {
            item.Children.Add(BuildCatalogItemWithChildren(child, allCatalogs));
        }
        return item;
    }

    private static IEnumerable<(string Path, string Title)> GetAllLeafItems(List<CatalogItem> items)
    {
        foreach (var item in items)
        {
            if (item.Children.Count > 0)
            {
                foreach (var leaf in GetAllLeafItems(item.Children))
                {
                    yield return leaf;
                }
            }
            else
            {
                yield return (item.Path, item.Title);
            }
        }
    }
}
