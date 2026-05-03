using System.Text;

namespace OpenDeepWiki.Entities;

/// <summary>
/// Repository source type
/// </summary>
public enum RepositorySourceType
{
    Git = 0,
    Archive = 1,
    LocalDirectory = 2
}

/// <summary>
/// Local directory import mode
/// </summary>
public enum LocalDirectoryImportMode
{
    Copy = 0,
    Link = 1
}

/// <summary>
/// Parsed repository source information
/// </summary>
/// <param name="SourceType">Source Type</param>
/// <param name="Location">True source location</param>
public readonly record struct RepositorySourceInfo(RepositorySourceType SourceType, string Location);

/// <summary>
/// Repository source encoding and parsing tool
/// </summary>
public static class RepositorySource
{
    private const string ArchivePrefix = "archive::";
    private const string LocalDirectoryPrefix = "local::";

    public static string EncodeArchivePath(string archivePath)
    {
        return ArchivePrefix + EncodeLocation(archivePath);
    }

    public static string EncodeLocalDirectoryPath(string localPath)
    {
        return LocalDirectoryPrefix + EncodeLocation(localPath);
    }

    public static RepositorySourceInfo Parse(string storedSource)
    {
        if (string.IsNullOrWhiteSpace(storedSource))
        {
            return new RepositorySourceInfo(RepositorySourceType.Git, string.Empty);
        }

        if (storedSource.StartsWith(ArchivePrefix, StringComparison.Ordinal))
        {
            return new RepositorySourceInfo(
                RepositorySourceType.Archive,
                DecodeLocation(storedSource[ArchivePrefix.Length..]));
        }

        if (storedSource.StartsWith(LocalDirectoryPrefix, StringComparison.Ordinal))
        {
            return new RepositorySourceInfo(
                RepositorySourceType.LocalDirectory,
                DecodeLocation(storedSource[LocalDirectoryPrefix.Length..]));
        }

        var gitUrl = NormalizeSshUrl(storedSource);

        if (Uri.TryCreate(gitUrl, UriKind.Absolute, out var uri))
        {
            var host = uri.Host.ToLowerInvariant();
            if (host is "github.com" or "gitee.com" or "gitlab.com")
            {
                gitUrl = NormalizeGitUrl(gitUrl);
            }
        }

        return new RepositorySourceInfo(RepositorySourceType.Git, gitUrl);
    }

    private static string NormalizeGitUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return url;

        var host = uri.Host.ToLowerInvariant();
        if (host != "github.com" && host != "gitee.com" && host != "gitlab.com")
            return url;

        var path = uri.AbsolutePath.Trim('/');
        var segments = path.Split('/');

        if (segments.Length >= 2 && (segments[segments.Length - 2] == "tree" || segments[segments.Length - 2] == "blob"))
        {
            var org = segments[0];
            var repo = segments[1];
            return $"https://{host}/{org}/{repo}";
        }

        return url;
    }

    /// <summary>
    /// Convert SSH-style Git URLs to HTTPS URLs so public repos can be cloned without SSH keys.
    /// e.g. git@github.com:owner/repo.git → https://github.com/owner/repo
    /// </summary>
    private static string NormalizeSshUrl(string url)
    {
        // Match SSH pattern: git@host:owner/repo[.git]
        var match = System.Text.RegularExpressions.Regex.Match(
            url, @"^git@([^:]+):([^/]+/[^/]+?)(\.git)?$");
        if (match.Success)
        {
            var host = match.Groups[1].Value;
            var path = match.Groups[2].Value;
            return $"https://{host}/{path}";
        }
        return url;
    }

    public static bool IsGit(string storedSource)
    {
        return Parse(storedSource).SourceType == RepositorySourceType.Git;
    }

    private static string EncodeLocation(string location)
    {
        var bytes = Encoding.UTF8.GetBytes(location);
        return Convert.ToBase64String(bytes);
    }

    private static string DecodeLocation(string encodedLocation)
    {
        var bytes = Convert.FromBase64String(encodedLocation);
        return Encoding.UTF8.GetString(bytes);
    }
}
