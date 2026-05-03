using Microsoft.EntityFrameworkCore;
using OpenDeepWiki.Entities;
using OpenDeepWiki.Entities.Tools;

namespace OpenDeepWiki.EFCore;

public interface IContext : IDisposable
{
    DbSet<User> Users { get; set; }
    DbSet<Role> Roles { get; set; }
    DbSet<UserRole> UserRoles { get; set; }
    DbSet<OAuthProvider> OAuthProviders { get; set; }
    DbSet<UserOAuth> UserOAuths { get; set; }
    DbSet<LocalStorage> LocalStorages { get; set; }
    DbSet<Department> Departments { get; set; }
    DbSet<Repository> Repositories { get; set; }
    DbSet<RepositoryBranch> RepositoryBranches { get; set; }
    DbSet<BranchLanguage> BranchLanguages { get; set; }
    DbSet<DocFile> DocFiles { get; set; }
    DbSet<DocCatalog> DocCatalogs { get; set; }
    DbSet<RepositoryAssignment> RepositoryAssignments { get; set; }
    DbSet<GitHubAppInstallation> GitHubAppInstallations { get; set; }
    DbSet<UserBookmark> UserBookmarks { get; set; }
    DbSet<UserSubscription> UserSubscriptions { get; set; }
    DbSet<RepositoryProcessingLog> RepositoryProcessingLogs { get; set; }
    DbSet<TokenUsage> TokenUsages { get; set; }
    DbSet<SystemSetting> SystemSettings { get; set; }
    DbSet<McpConfig> McpConfigs { get; set; }
    DbSet<SkillConfig> SkillConfigs { get; set; }
    DbSet<ModelConfig> ModelConfigs { get; set; }
    DbSet<ChatSession> ChatSessions { get; set; }
    DbSet<ChatMessageHistory> ChatMessageHistories { get; set; }
    DbSet<ChatShareSnapshot> ChatShareSnapshots { get; set; }
    DbSet<ChatProviderConfig> ChatProviderConfigs { get; set; }
    DbSet<ChatMessageQueue> ChatMessageQueues { get; set; }
    DbSet<UserDepartment> UserDepartments { get; set; }
    DbSet<UserActivity> UserActivities { get; set; }
    DbSet<UserPreferenceCache> UserPreferenceCaches { get; set; }
    DbSet<UserDislike> UserDislikes { get; set; }
    DbSet<ChatAssistantConfig> ChatAssistantConfigs { get; set; }
    DbSet<ChatApp> ChatApps { get; set; }
    DbSet<AppStatistics> AppStatistics { get; set; }
    DbSet<ChatLog> ChatLogs { get; set; }
    DbSet<TranslationTask> TranslationTasks { get; set; }
    DbSet<IncrementalUpdateTask> IncrementalUpdateTasks { get; set; }
    DbSet<McpProvider> McpProviders { get; set; }
    DbSet<McpUsageLog> McpUsageLogs { get; set; }
    DbSet<McpDailyStatistics> McpDailyStatistics { get; set; }
    DbSet<ApiKey> ApiKeys { get; set; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public abstract class MasterDbContext : DbContext, IContext
{
    protected MasterDbContext(DbContextOptions options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; } = null!;
    public DbSet<Role> Roles { get; set; } = null!;
    public DbSet<UserRole> UserRoles { get; set; } = null!;
    public DbSet<OAuthProvider> OAuthProviders { get; set; } = null!;
    public DbSet<UserOAuth> UserOAuths { get; set; } = null!;
    public DbSet<LocalStorage> LocalStorages { get; set; } = null!;
    public DbSet<Department> Departments { get; set; } = null!;
    public DbSet<Repository> Repositories { get; set; } = null!;
    public DbSet<RepositoryBranch> RepositoryBranches { get; set; } = null!;
    public DbSet<BranchLanguage> BranchLanguages { get; set; } = null!;
    public DbSet<DocFile> DocFiles { get; set; } = null!;
    public DbSet<DocCatalog> DocCatalogs { get; set; } = null!;
    public DbSet<RepositoryAssignment> RepositoryAssignments { get; set; } = null!;
    public DbSet<GitHubAppInstallation> GitHubAppInstallations { get; set; } = null!;
    public DbSet<UserBookmark> UserBookmarks { get; set; } = null!;
    public DbSet<UserSubscription> UserSubscriptions { get; set; } = null!;
    public DbSet<RepositoryProcessingLog> RepositoryProcessingLogs { get; set; } = null!;
    public DbSet<TokenUsage> TokenUsages { get; set; } = null!;
    public DbSet<SystemSetting> SystemSettings { get; set; } = null!;
    public DbSet<McpConfig> McpConfigs { get; set; } = null!;
    public DbSet<SkillConfig> SkillConfigs { get; set; } = null!;
    public DbSet<ModelConfig> ModelConfigs { get; set; } = null!;
    public DbSet<ChatSession> ChatSessions { get; set; } = null!;
    public DbSet<ChatMessageHistory> ChatMessageHistories { get; set; } = null!;
    public DbSet<ChatShareSnapshot> ChatShareSnapshots { get; set; } = null!;
    public DbSet<ChatProviderConfig> ChatProviderConfigs { get; set; } = null!;
    public DbSet<ChatMessageQueue> ChatMessageQueues { get; set; } = null!;
    public DbSet<UserDepartment> UserDepartments { get; set; } = null!;
    public DbSet<UserActivity> UserActivities { get; set; } = null!;
    public DbSet<UserPreferenceCache> UserPreferenceCaches { get; set; } = null!;
    public DbSet<UserDislike> UserDislikes { get; set; } = null!;
    public DbSet<ChatAssistantConfig> ChatAssistantConfigs { get; set; } = null!;
    public DbSet<ChatApp> ChatApps { get; set; } = null!;
    public DbSet<AppStatistics> AppStatistics { get; set; } = null!;
    public DbSet<ChatLog> ChatLogs { get; set; } = null!;
    public DbSet<TranslationTask> TranslationTasks { get; set; } = null!;
    public DbSet<IncrementalUpdateTask> IncrementalUpdateTasks { get; set; } = null!;
    public DbSet<McpProvider> McpProviders { get; set; } = null!;
    public DbSet<McpUsageLog> McpUsageLogs { get; set; } = null!;
    public DbSet<McpDailyStatistics> McpDailyStatistics { get; set; } = null!;
    public DbSet<ApiKey> ApiKeys { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Department>()
            .HasOne(department => department.Parent)
            .WithMany()
            .HasForeignKey(department => department.ParentId);

        modelBuilder.Entity<Repository>()
            .HasIndex(repository => new { repository.OrgName, repository.RepoName })
            .IsUnique();

        modelBuilder.Entity<RepositoryBranch>()
            .HasIndex(branch => new { branch.RepositoryId, branch.BranchName })
            .IsUnique();

        modelBuilder.Entity<BranchLanguage>()
            .HasIndex(language => new { language.RepositoryBranchId, language.LanguageCode })
            .IsUnique();

        // DocCatalog Tree structure configuration
        modelBuilder.Entity<DocCatalog>()
            .HasOne(catalog => catalog.Parent)
            .WithMany(catalog => catalog.Children)
            .HasForeignKey(catalog => catalog.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        // DocCatalog Path unique index（Path is unique under the same branch language）
        modelBuilder.Entity<DocCatalog>()
            .HasIndex(catalog => new { catalog.BranchLanguageId, catalog.Path })
            .IsUnique();

        // DocCatalog With/And DocFile Associate
        modelBuilder.Entity<DocCatalog>()
            .HasOne(catalog => catalog.DocFile)
            .WithMany()
            .HasForeignKey(catalog => catalog.DocFileId)
            .OnDelete(DeleteBehavior.SetNull);

        // UserBookmark Unique index（The same user can only favorite the same repository once）
        modelBuilder.Entity<UserBookmark>()
            .HasIndex(b => new { b.UserId, b.RepositoryId })
            .IsUnique();

        // UserSubscription Unique index（The same user can only subscribe to the same repository once）
        modelBuilder.Entity<UserSubscription>()
            .HasIndex(s => new { s.UserId, s.RepositoryId })
            .IsUnique();

        // RepositoryProcessingLog Index（By RepositoryIDAnd creation time query）
        modelBuilder.Entity<RepositoryProcessingLog>()
            .HasIndex(log => new { log.RepositoryId, log.CreatedAt });

        // TokenUsage Index（Query statistics by record time）
        modelBuilder.Entity<TokenUsage>()
            .HasIndex(t => t.RecordedAt);

        // SystemSetting Unique key index
        modelBuilder.Entity<SystemSetting>()
            .HasIndex(s => s.Key)
            .IsUnique();

        // McpConfig Unique index on name
        modelBuilder.Entity<McpConfig>()
            .HasIndex(m => m.Name)
            .IsUnique();

        // SkillConfig Unique index on name
        modelBuilder.Entity<SkillConfig>()
            .HasIndex(s => s.Name)
            .IsUnique();

        // ModelConfig Unique index on name
        modelBuilder.Entity<ModelConfig>()
            .HasIndex(m => m.Name)
            .IsUnique();

        // ChatSession Unique index for user and platform combination
        modelBuilder.Entity<ChatSession>()
            .HasIndex(s => new { s.UserId, s.Platform })
            .IsUnique();

        // ChatSession Status index（Used to query active sessions）
        modelBuilder.Entity<ChatSession>()
            .HasIndex(s => s.State);

        // ChatMessageHistory With/And ChatSession Associate
        modelBuilder.Entity<ChatMessageHistory>()
            .HasOne(m => m.Session)
            .WithMany(s => s.Messages)
            .HasForeignKey(m => m.SessionId)
            .OnDelete(DeleteBehavior.Cascade);

        // ChatMessageHistory SessionIDAnd timestamp index（Used to query messages by time）
        modelBuilder.Entity<ChatMessageHistory>()
            .HasIndex(m => new { m.SessionId, m.MessageTimestamp });

        // ChatShareSnapshot ShareId Unique index
        modelBuilder.Entity<ChatShareSnapshot>()
            .HasIndex(s => s.ShareId)
            .IsUnique();

        // ChatShareSnapshot Expiration time index
        modelBuilder.Entity<ChatShareSnapshot>()
            .HasIndex(s => s.ExpiresAt);

        // ChatProviderConfig Platform unique index
        modelBuilder.Entity<ChatProviderConfig>()
            .HasIndex(c => c.Platform)
            .IsUnique();

        // ChatMessageQueue Status and scheduled time index（Used forDequeueProcess / Handle）
        modelBuilder.Entity<ChatMessageQueue>()
            .HasIndex(q => new { q.Status, q.ScheduledAt });

        // ChatMessageQueue Platform and target user index（Used to query queues by user）
        modelBuilder.Entity<ChatMessageQueue>()
            .HasIndex(q => new { q.Platform, q.TargetUserId });

        // UserDepartment Unique index（The same user can only have one record in the same department）
        modelBuilder.Entity<UserDepartment>()
            .HasIndex(ud => new { ud.UserId, ud.DepartmentId })
            .IsUnique();

        // UserActivity Index（By UserIDAnd time query）
        modelBuilder.Entity<UserActivity>()
            .HasIndex(a => new { a.UserId, a.CreatedAt });

        // UserActivity Index（By RepositoryIDQuery / Search）
        modelBuilder.Entity<UserActivity>()
            .HasIndex(a => a.RepositoryId);

        // UserPreferenceCache UserIDUnique index
        modelBuilder.Entity<UserPreferenceCache>()
            .HasIndex(p => p.UserId)
            .IsUnique();

        // UserDislike Unique index（The same user can only mark the same repository as not interested once）
        modelBuilder.Entity<UserDislike>()
            .HasIndex(d => new { d.UserId, d.RepositoryId })
            .IsUnique();

        // ChatApp AppIdUnique index
        modelBuilder.Entity<ChatApp>()
            .HasIndex(a => a.AppId)
            .IsUnique();

        // ChatApp UserIDIndex（Used to query user's application list）
        modelBuilder.Entity<ChatApp>()
            .HasIndex(a => a.UserId);

        // AppStatistics AppIdAnd combined unique index on date
        modelBuilder.Entity<AppStatistics>()
            .HasIndex(s => new { s.AppId, s.Date })
            .IsUnique();

        // ChatLog AppIdIndex（Used to query question records by application）
        modelBuilder.Entity<ChatLog>()
            .HasIndex(l => l.AppId);

        // ChatLog Create time index（Used to query by time range）
        modelBuilder.Entity<ChatLog>()
            .HasIndex(l => l.CreatedAt);

        // TranslationTask Status index（Used to query pending tasks）
        modelBuilder.Entity<TranslationTask>()
            .HasIndex(t => t.Status);

        // TranslationTask Unique combined index for repository branch and target language（Avoid duplicate tasks）
        modelBuilder.Entity<TranslationTask>()
            .HasIndex(t => new { t.RepositoryBranchId, t.TargetLanguageCode })
            .IsUnique();

        // IncrementalUpdateTask Status index（Used to query pending tasks）
        modelBuilder.Entity<IncrementalUpdateTask>()
            .HasIndex(t => t.Status);

        // IncrementalUpdateTask Combined index for repository branch and status（Prevent duplicate pending items/Task in progress）
        modelBuilder.Entity<IncrementalUpdateTask>()
            .HasIndex(t => new { t.RepositoryId, t.BranchId, t.Status });

        // IncrementalUpdateTask Priority and creation time index（Used for priority-sorted processing）
        modelBuilder.Entity<IncrementalUpdateTask>()
            .HasIndex(t => new { t.Priority, t.CreatedAt });

        // McpProvider Table configuration
        modelBuilder.Entity<McpProvider>(builder =>
        {
            builder.Property(m => m.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(m => m.Description)
                .HasMaxLength(500);

            builder.Property(m => m.ServerUrl)
                .IsRequired()
                .HasMaxLength(500);

            builder.Property(m => m.TransportType)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(m => m.ApiKeyObtainUrl)
                .HasMaxLength(500);

            builder.Property(m => m.SystemApiKey)
                .HasMaxLength(500);

            builder.Property(m => m.RequestTypes)
                .HasMaxLength(2000);

            builder.Property(m => m.AllowedTools)
                .HasMaxLength(2000);

            builder.Property(m => m.IconUrl)
                .HasMaxLength(500);

            // Unique index on name
            builder.HasIndex(m => m.Name)
                .IsUnique();

            // Sort Index
            builder.HasIndex(m => m.SortOrder);

            // Index on enabled status
            builder.HasIndex(m => m.IsActive);
        });

        // McpUsageLog Table configuration
        modelBuilder.Entity<McpUsageLog>(builder =>
        {
            builder.Property(l => l.UserId)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(l => l.McpProviderId)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(l => l.ToolName)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(l => l.RequestSummary)
                .HasMaxLength(1000);

            builder.Property(l => l.ErrorMessage)
                .HasMaxLength(2000);

            builder.Property(l => l.IpAddress)
                .HasMaxLength(45);

            // UserIDAnd creation time index
            builder.HasIndex(l => new { l.UserId, l.CreatedAt });

            // ProviderIDAnd creation time index
            builder.HasIndex(l => new { l.McpProviderId, l.CreatedAt });

            // Tool name index
            builder.HasIndex(l => l.ToolName);

            // Status index（Based on HTTP Status code check successful）
            builder.HasIndex(l => l.ResponseStatus);

            // Create time index
            builder.HasIndex(l => l.CreatedAt);
        });

        // McpDailyStatistics Table configuration
        modelBuilder.Entity<McpDailyStatistics>(builder =>
        {
            builder.Property(s => s.McpProviderId)
                .IsRequired()
                .HasMaxLength(100);

            // ProviderIDAnd unique index on date
            builder.HasIndex(s => new { s.McpProviderId, s.Date })
                .IsUnique();

            // Date index
            builder.HasIndex(s => s.Date);
        });

        // GitHubAppInstallation unique index on InstallationId
        modelBuilder.Entity<GitHubAppInstallation>()
            .HasIndex(g => g.InstallationId)
            .IsUnique();

        // GitHubAppInstallation optional FK to Department
        modelBuilder.Entity<GitHubAppInstallation>()
            .HasOne<Department>()
            .WithMany()
            .HasForeignKey(g => g.DepartmentId)
            .OnDelete(DeleteBehavior.SetNull);

        // ApiKey indexes
        modelBuilder.Entity<ApiKey>(entity =>
        {
            entity.HasIndex(e => e.KeyPrefix).IsUnique();
            entity.HasIndex(e => e.UserId);
        });
    }
}
