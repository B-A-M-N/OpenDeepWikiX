using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using OpenDeepWiki.Entities;

namespace OpenDeepWiki.Models;

/// <summary>
/// Repository submission request
/// </summary>
public class RepositorySubmitRequest
{
    /// <summary>
    /// Git URL
    /// </summary>
    [Required]
    [StringLength(500)]
    public string GitUrl { get; set; } = string.Empty;

    /// <summary>
    /// Repository name
    /// </summary>
    [Required]
    [StringLength(100)]
    public string RepoName { get; set; } = string.Empty;

    /// <summary>
    /// Repository organization
    /// </summary>
    [Required]
    [StringLength(100)]
    public string OrgName { get; set; } = string.Empty;

    /// <summary>
    /// Repository account
    /// </summary>
    [StringLength(200)]
    public string? AuthAccount { get; set; }

    /// <summary>
    /// Repository password (stored in plain text)
    /// </summary>
    [StringLength(500)]
    public string? AuthPassword { get; set; }

    /// <summary>
    /// Repository branch
    /// </summary>
    [Required]
    [StringLength(200)]
    public string BranchName { get; set; } = string.Empty;

    /// <summary>
    /// Repository current generation language
    /// </summary>
    [Required]
    [StringLength(50)]
    public string LanguageCode { get; set; } = string.Empty;

    /// <summary>
    /// Whether public
    /// </summary>
    public bool IsPublic { get; set; } = true;
}

/// <summary>
/// Archive repository submission request
/// </summary>
public class ArchiveRepositorySubmitRequest
{
    /// <summary>
    /// Repository organization
    /// </summary>
    [Required]
    [StringLength(100)]
    public string OrgName { get; set; } = string.Empty;

    /// <summary>
    /// Repository name
    /// </summary>
    [Required]
    [StringLength(100)]
    public string RepoName { get; set; } = string.Empty;

    /// <summary>
    /// Branch name
    /// </summary>
    [StringLength(200)]
    public string BranchName { get; set; } = "main";

    /// <summary>
    /// Document language
    /// </summary>
    [Required]
    [StringLength(50)]
    public string LanguageCode { get; set; } = string.Empty;

    /// <summary>
    /// Whether public
    /// </summary>
    public bool IsPublic { get; set; } = false;

    /// <summary>
    /// Uploaded ZIP archive
    /// </summary>
    [Required]
    public IFormFile? Archive { get; set; }
}

/// <summary>
/// Local directory repository submission request
/// </summary>
public class LocalDirectoryRepositorySubmitRequest
{
    /// <summary>
    /// Repository organization
    /// </summary>
    [Required]
    [StringLength(100)]
    public string OrgName { get; set; } = string.Empty;

    /// <summary>
    /// Repository name
    /// </summary>
    [Required]
    [StringLength(100)]
    public string RepoName { get; set; } = string.Empty;

    /// <summary>
    /// Server local directory
    /// </summary>
    [Required]
    [StringLength(500)]
    public string LocalPath { get; set; } = string.Empty;

    /// <summary>
    /// Branch name
    /// </summary>
    [StringLength(200)]
    public string BranchName { get; set; } = "main";

    /// <summary>
    /// Document language
    /// </summary>
    [Required]
    [StringLength(50)]
    public string LanguageCode { get; set; } = string.Empty;

    /// <summary>
    /// Whether public
    /// </summary>
    public bool IsPublic { get; set; } = false;
}
