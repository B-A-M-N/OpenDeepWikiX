using System.ComponentModel;
using System.Text;
using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using OpenDeepWiki.Agents;
using OpenDeepWiki.Agents.Tools;
using OpenDeepWiki.EFCore;
using OpenDeepWiki.Entities;
using OpenDeepWiki.Services.Repositories;

namespace OpenDeepWiki.MCP;

/// <summary>
/// MCP tools that expose repository documentation to AI clients (Claude, Cursor, etc.).
/// Repository scope is resolved from /api/mcp/{owner}/{repo} via ConfigureSessionOptions.
/// </summary>
[McpServerToolType]
public partial class McpRepositoryTools
{
    [McpServerTool, Description("Search documentation within the current GitHub repository and return summarized insights.")]
    public static async Task<string> SearchDoc(
        IContext context,
        AgentFactory agentFactory,
        McpServer mcpServer,
        IOptions<RepositoryAnalyzerOptions> repoOptions,
        [Description("Search query or question to answer.")] string query,
        [Description("Maximum number of documents to return (default: 5, max: 20)")] int maxResults = 5,
        [Description("Language code (default: en)")] string language = "en",
        CancellationToken cancellationToken = default)
    {
        var repositoryScopeError = ValidateAndResolveRepositoryScope(mcpServer, out var resolvedOwner, out var resolvedName);
        if (repositoryScopeError != null)
            return JsonSerializer.Serialize(new { error = true, message = repositoryScopeError });

        if (string.IsNullOrWhiteSpace(query))
            return JsonSerializer.Serialize(new { error = true, message = "Search query is required" });

        if (maxResults <= 0) maxResults = 5;
        if (maxResults > 20) maxResults = 20;

        var normalizedQuery = query.Trim();
        if (normalizedQuery.Length == 0)
            return JsonSerializer.Serialize(new { error = true, message = "Search query is required" });

        query = normalizedQuery;

        var repository = await context.Repositories
            .FirstOrDefaultAsync(r => r.OrgName == resolvedOwner && r.RepoName == resolvedName && !r.IsDeleted, cancellationToken);

        if (repository == null)
            return JsonSerializer.Serialize(new { error = true, message = $"Repository {resolvedOwner}/{resolvedName} not found" });

        var branch = await context.RepositoryBranches
            .FirstOrDefaultAsync(b => b.RepositoryId == repository.Id && !b.IsDeleted, cancellationToken);

        if (branch == null)
            return JsonSerializer.Serialize(new { error = true, message = "No branch found for this repository" });

        var branchLanguage = await context.BranchLanguages
            .FirstOrDefaultAsync(bl => bl.RepositoryBranchId == branch.Id &&
                                       bl.LanguageCode == language && !bl.IsDeleted, cancellationToken);

        if (branchLanguage == null)
            return JsonSerializer.Serialize(new { error = true, message = $"No documentation in language '{language}'" });

        var tools = new List<AITool>();
        var repoPath = BuildRepositoryPath(repoOptions.Value, resolvedOwner!, resolvedName!);
        if (Directory.Exists(repoPath))
        {
            try
            {
                var gitTool = new GitTool(repoPath);
                tools.AddRange(gitTool.GetTools());
            }
            catch
            {
                // Ignore GitTool init failures; doc search still works without code tools.
            }
        }

        // Use EF.Functions.Like for SQLite-compatible case-insensitive search
        var escapedQuery = query.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        var pattern = $"%{escapedQuery}%";

        var matchingDocs = await context.DocCatalogs
            .Where(c => c.BranchLanguageId == branchLanguage.Id &&
                        !c.IsDeleted && !string.IsNullOrEmpty(c.DocFileId))
            .Join(context.DocFiles.Where(d => !d.IsDeleted),
                  c => c.DocFileId, d => d.Id,
                  (c, d) => new { Catalog = c, DocFile = d })
            .Where(x => EF.Functions.Like(x.DocFile.Content, pattern)
                     || EF.Functions.Like(x.Catalog.Title, pattern))
            .Select(x => new
            {
                x.Catalog.Title,
                x.Catalog.Path,
                x.DocFile.Content
            })
            .Take(maxResults)
            .ToListAsync(cancellationToken);

        var matches = matchingDocs.Select(doc =>
        {
            var lines = doc.Content.Split('\n');
            var matchLine = -1;
            for (var i = 0; i < lines.Length; i++)
            {
                if (lines[i].Contains(query, StringComparison.OrdinalIgnoreCase))
                {
                    matchLine = i + 1;
                    break;
                }
            }

            var snippetStart = Math.Max(0, (matchLine > 0 ? matchLine - 1 : 0) - 2);
            var snippet = string.Join("\n", lines.Skip(snippetStart).Take(5));

            return new DocSearchMatch
            {
                Title = doc.Title,
                Path = doc.Path,
                MatchLine = matchLine,
                Snippet = snippet.Length > 500 ? snippet[..500] + "..." : snippet
            };
        }).ToList();

        var summary = await BuildSearchSummaryAsync(
            context,
            agentFactory,
            resolvedOwner!,
            resolvedName!,
            query,
            matches,
            tools,
            cancellationToken);

        var results = matches.Select(m => new
        {
            title = m.Title,
            path = m.Path,
            matchLine = m.MatchLine,
            snippet = m.Snippet
        });

        return JsonSerializer.Serialize(new
        {
            repository = $"{resolvedOwner}/{resolvedName}",
            branch = branch.BranchName,
            language,
            query,
            matchCount = matches.Count,
            results,
            summary
        });
    }

    [McpServerTool, Description("Get the repository directory structure. Useful for understanding module layout.")]
    public static async Task<string> GetRepoStructure(
        IContext context,
        McpServer mcpServer,
        IOptions<RepositoryAnalyzerOptions> repoOptions,
        [Description("Optional subdirectory relative to repo root, default is repository root.")] string? path = null,
        [Description("Maximum depth to traverse (default: 3)")] int maxDepth = 3,
        [Description("Maximum entries to return (default: 200)")] int maxEntries = 200,
        CancellationToken cancellationToken = default)
    {
        var repositoryScopeError = ValidateAndResolveRepositoryScope(mcpServer, out var resolvedOwner, out var resolvedName);
        if (repositoryScopeError != null)
            return JsonSerializer.Serialize(new { error = true, message = repositoryScopeError });

        if (maxDepth <= 0) maxDepth = 1;
        if (maxEntries <= 0) maxEntries = 200;

        var repository = await context.Repositories
            .FirstOrDefaultAsync(r => r.OrgName == resolvedOwner && r.RepoName == resolvedName && !r.IsDeleted, cancellationToken);

        if (repository == null)
            return JsonSerializer.Serialize(new { error = true, message = $"Repository {resolvedOwner}/{resolvedName} not found" });

        var repoPath = BuildRepositoryPath(repoOptions.Value, resolvedOwner!, resolvedName!);
        if (!Directory.Exists(repoPath))
            return JsonSerializer.Serialize(new { error = true, message = "Repository workspace not found on server" });

        var normalizedPath = NormalizeRelativePath(path);
        var targetPath = string.IsNullOrEmpty(normalizedPath)
            ? repoPath
            : Path.Combine(repoPath, normalizedPath);

        if (!targetPath.StartsWith(repoPath, StringComparison.OrdinalIgnoreCase))
            return JsonSerializer.Serialize(new { error = true, message = "Invalid path" });

        if (!Directory.Exists(targetPath))
            return JsonSerializer.Serialize(new { error = true, message = $"Path '{normalizedPath}' does not exist" });

        var entries = await Task.Run(() => BuildDirectoryTree(targetPath, maxDepth, maxEntries), cancellationToken);
        var truncated = entries.Count >= maxEntries;

        return JsonSerializer.Serialize(new
        {
            repository = $"{resolvedOwner}/{resolvedName}",
            root = string.IsNullOrEmpty(normalizedPath) ? "/" : normalizedPath,
            depth = maxDepth,
            entryCount = entries.Count,
            truncated,
            entries
        });
    }

    [McpServerTool, Description("Read a file from the current repository. Returns file content with line numbers.")]
    public static async Task<string> ReadFile(
        IContext context,
        McpServer mcpServer,
        IOptions<RepositoryAnalyzerOptions> repoOptions,
        [Description("Relative file path from repository root")] string path,
        [Description("Line number to start reading from (1-based). Default: 1")] int offset = 1,
        [Description("Maximum number of lines to read. Default: 2000")] int limit = 2000,
        CancellationToken cancellationToken = default)
    {
        var repositoryScopeError = ValidateAndResolveRepositoryScope(mcpServer, out var resolvedOwner, out var resolvedName);
        if (repositoryScopeError != null)
            return JsonSerializer.Serialize(new { error = true, message = repositoryScopeError });

        if (string.IsNullOrWhiteSpace(path))
            return JsonSerializer.Serialize(new { error = true, message = "File path is required" });

        var repository = await context.Repositories
            .FirstOrDefaultAsync(r => r.OrgName == resolvedOwner && r.RepoName == resolvedName && !r.IsDeleted, cancellationToken);

        if (repository == null)
            return JsonSerializer.Serialize(new { error = true, message = $"Repository {resolvedOwner}/{resolvedName} not found" });

        var repoPath = BuildRepositoryPath(repoOptions.Value, resolvedOwner!, resolvedName!);
        if (!Directory.Exists(repoPath))
            return JsonSerializer.Serialize(new { error = true, message = "Repository workspace not found on server" });

        var gitTool = new GitTool(repoPath);
        var content = await gitTool.ReadAsync(path, offset, limit, cancellationToken);

        return JsonSerializer.Serialize(new
        {
            repository = $"{resolvedOwner}/{resolvedName}",
            path,
            content
        });
    }

    private static string? ValidateAndResolveRepositoryScope(
        McpServer mcpServer,
        out string? resolvedOwner,
        out string? resolvedName)
    {
        var scope = McpRepositoryScopeAccessor.GetScope(mcpServer);
        resolvedOwner = scope.Owner;
        resolvedName = scope.Repo;

        if (string.IsNullOrWhiteSpace(resolvedOwner) || string.IsNullOrWhiteSpace(resolvedName))
        {
            return "Repository scope is required. Call MCP via /api/mcp/{owner}/{repo}.";
        }

        return null;
    }

    private static async Task<string?> BuildSearchSummaryAsync(
        IContext context,
        AgentFactory agentFactory,
        string owner,
        string repo,
        string query,
        IReadOnlyList<DocSearchMatch> matches,
        IReadOnlyList<AITool> tools,
        CancellationToken cancellationToken)
    {
        if (matches.Count == 0)
            return "No matching document content found。";

        var modelConfig = await ResolveMcpModelConfigAsync(context, cancellationToken);
        if (modelConfig == null)
            return null;

        var requestOptions = new AiRequestOptions
        {
            ApiKey = modelConfig.ApiKey,
            Endpoint = modelConfig.Endpoint,
            RequestType = ParseRequestType(modelConfig.Provider)
        };

        var agentOptions = new ChatClientAgentOptions
        {
            ChatOptions = new ChatOptions
            {
                MaxOutputTokens = 12000,
                ToolMode = ChatToolMode.Auto
            }
        };

        var (agent, _) = agentFactory.CreateChatClientWithTools(
            modelConfig.ModelId,
            tools.Count == 0 ? Array.Empty<AITool>() : tools.ToArray(),
            agentOptions,
            requestOptions);

        var promptBuilder = new StringBuilder();
        promptBuilder.AppendLine($"Repository: {owner}/{repo}");
        promptBuilder.AppendLine($"User Question: {query}");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("Search Results:");
        foreach (var match in matches)
        {
            promptBuilder.AppendLine($"- {match.Title} ({match.Path})");
            if (!string.IsNullOrWhiteSpace(match.Snippet))
            {
                promptBuilder.AppendLine($"  Snippet: {match.Snippet}");
            }
        }
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("=== INSTRUCTIONS ===");
        promptBuilder.AppendLine("You are an expert repository documentation assistant. Analyze the search results above and provide a comprehensive, well-structured answer to the user's question.");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("Your response MUST include the following sections:");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("1. **Executive Summary** (2-3 sentences)");
        promptBuilder.AppendLine("   - Provide a concise, direct answer to the user's question.");
        promptBuilder.AppendLine("   - Highlight the most critical information or conclusion.");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("2. **Detailed Explanation**");
        promptBuilder.AppendLine("   - Break down key concepts, configurations, or implementation steps in separate paragraphs.");
        promptBuilder.AppendLine("   - Reference specific document paths from the search results when applicable (e.g., 'As documented in [path]...').");
        promptBuilder.AppendLine("   - Include code examples, configuration snippets, or command-line instructions if relevant.");
        promptBuilder.AppendLine("   - Explain the rationale behind recommendations or design decisions.");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("3. **Recommended Next Steps**");
        promptBuilder.AppendLine("   - Suggest specific documents or sections the user should read for deeper understanding.");
        promptBuilder.AppendLine("   - Provide actionable follow-up tasks or verification steps.");
        promptBuilder.AppendLine("   - If information is incomplete, clearly state what's missing and suggest troubleshooting approaches.");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("=== GUIDELINES ===");
        promptBuilder.AppendLine("- Use clear, professional technical writing suitable for developers.");
        promptBuilder.AppendLine("- Maintain consistency with the project's terminology and conventions.");
        promptBuilder.AppendLine("- Be thorough but avoid unnecessary verbosity.");
        promptBuilder.AppendLine("- If the search results don't fully answer the question, acknowledge the gaps and explain what additional context would help.");
        promptBuilder.AppendLine("- When referencing code or configuration, use proper formatting (code blocks for multi-line, inline for single-line).");
        promptBuilder.AppendLine("- If multiple search results are relevant, synthesize information from all of them rather than treating them separately.");
        promptBuilder.AppendLine("- Consider the language context: if documentation is in a specific language, maintain consistency in terminology.");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("=== RESPONSE FORMAT ===");
        promptBuilder.AppendLine("Provide your answer in the following format:");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("## Executive Summary");
        promptBuilder.AppendLine("[Your concise summary here]");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("## Detailed Explanation");
        promptBuilder.AppendLine("[Your detailed explanation here]");
        promptBuilder.AppendLine();
        promptBuilder.AppendLine("## Recommended Next Steps");
        promptBuilder.AppendLine("[Your recommendations here]");

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, "You are an expert repository documentation assistant for developers. Your role is to provide clear, comprehensive, and actionable answers based on repository documentation search results. Prioritize accuracy, completeness, and practical guidance. Structure your responses professionally and cite relevant documentation paths when applicable."),
            new(ChatRole.User, promptBuilder.ToString())
        };

        var thread = await agent.CreateSessionAsync(cancellationToken);
        var summaryBuilder = new StringBuilder();
        await foreach (var update in agent.RunStreamingAsync(messages, thread, cancellationToken: cancellationToken))
        {
            if (!string.IsNullOrEmpty(update.Text))
            {
                summaryBuilder.Append(update.Text);
            }
        }

        return summaryBuilder.ToString().Trim();
    }

    private static async Task<ModelConfig?> ResolveMcpModelConfigAsync(
        IContext context,
        CancellationToken cancellationToken)
    {
        var providerModelId = await context.McpProviders
            .Where(p => p.IsActive && !p.IsDeleted && !string.IsNullOrEmpty(p.ModelConfigId))
            .OrderBy(p => p.SortOrder)
            .Select(p => p.ModelConfigId)
            .FirstOrDefaultAsync(cancellationToken);

        if (!string.IsNullOrEmpty(providerModelId))
        {
            var providerModel = await context.ModelConfigs
                .FirstOrDefaultAsync(m => m.Id == providerModelId && m.IsActive && !m.IsDeleted, cancellationToken);
            if (providerModel != null) return providerModel;
        }

        return await context.ModelConfigs
            .Where(m => m.IsActive && !m.IsDeleted)
            .OrderByDescending(m => m.IsDefault)
            .ThenByDescending(m => m.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static AiRequestType ParseRequestType(string? provider)
    {
        return provider?.ToLowerInvariant() switch
        {
            "openai" => AiRequestType.OpenAI,
            "openairesponses" => AiRequestType.OpenAIResponses,
            "anthropic" => AiRequestType.Anthropic,
            "azureopenai" => AiRequestType.AzureOpenAI,
            _ => AiRequestType.OpenAI
        };
    }

    private static string BuildRepositoryPath(RepositoryAnalyzerOptions options, string owner, string repo)
    {
        var safeOwner = SanitizePathComponent(owner);
        var safeRepo = SanitizePathComponent(repo);
        return Path.Combine(options.RepositoriesDirectory, safeOwner, safeRepo, "tree");
    }

    private static string SanitizePathComponent(string component)
    {
        var sanitized = component
            .Replace('/', '_')
            .Replace('\\', '_')
            .Replace("..", "_")
            .Trim();

        return string.IsNullOrWhiteSpace(sanitized) ? "_" : sanitized;
    }

    private static string NormalizeRelativePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return string.Empty;
        var normalized = path.Replace('\\', '/').Trim('/');
        var parts = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => p != "." && p != "..");
        return string.Join('/', parts);
    }

    private static List<string> BuildDirectoryTree(string rootPath, int maxDepth, int maxEntries)
    {
        var entries = new List<string>();
        TraverseDirectory(rootPath, 0, maxDepth, maxEntries, entries, string.Empty);
        return entries;
    }

    private static void TraverseDirectory(
        string currentPath,
        int depth,
        int maxDepth,
        int maxEntries,
        List<string> entries,
        string indent)
    {
        if (entries.Count >= maxEntries) return;

        var directories = Directory.EnumerateDirectories(currentPath)
            .Where(d => !IsHiddenEntry(d))
            .OrderBy(d => d, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var dir in directories)
        {
            if (entries.Count >= maxEntries) return;
            var name = Path.GetFileName(dir) + "/";
            entries.Add($"{indent}{name}");
            if (depth + 1 < maxDepth)
            {
                TraverseDirectory(dir, depth + 1, maxDepth, maxEntries, entries, indent + "  ");
            }
        }

        var files = Directory.EnumerateFiles(currentPath)
            .Where(f => !IsHiddenEntry(f))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var file in files)
        {
            if (entries.Count >= maxEntries) return;
            var name = Path.GetFileName(file);
            entries.Add($"{indent}{name}");
        }
    }

    private static bool IsHiddenEntry(string path)
    {
        var name = Path.GetFileName(path);
        return name.StartsWith(".", StringComparison.Ordinal) ||
               string.Equals(name, ".git", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Deep Research MCP tool — iterative multi-turn investigation.
    /// Runs the research loop to completion and returns JSON result.
    /// </summary>
    [McpServerTool, Description("Perform deep research on a question about the repository. Multi-turn iterative investigation with evidence ledger. Use for complex questions requiring thorough analysis. Returns comprehensive answer with source references.")]
    public static async Task<string> DeepResearch(
        IContext context,
        AgentFactory agentFactory,
        McpServer mcpServer,
        IOptions<RepositoryAnalyzerOptions> repoOptions,
        [Description("Research question to investigate in the repository")] string query,
        [Description("Maximum research turns (default: 3, max: 5)")] int maxTurns = 3,
        CancellationToken cancellationToken = default)
    {
        var scopeError = ValidateAndResolveRepositoryScope(mcpServer, out var resolvedOwner, out var resolvedName);
        if (scopeError != null)
            return JsonSerializer.Serialize(new { error = true, message = scopeError });

        if (string.IsNullOrWhiteSpace(query))
            return JsonSerializer.Serialize(new { error = true, message = "Research query is required" });

        if (maxTurns <= 0) maxTurns = 3;
        if (maxTurns > 5) maxTurns = 5;

        var repoPath = BuildRepositoryPath(repoOptions.Value, resolvedOwner!, resolvedName!);
        var tools = new List<AITool>();
        GitTool? gitTool = null;

        if (Directory.Exists(repoPath))
        {
            try
            {
                gitTool = new GitTool(repoPath);
                tools.AddRange(gitTool.GetTools());
            }
            catch { /* ignore */ }
        }

        // Build doc reader tool
        var chatDocReaderTool = await ChatDocReaderTool.CreateAsync(
            context, resolvedOwner!, resolvedName!, "tree", "en", cancellationToken);
        tools.Add(chatDocReaderTool.GetTool());

        // Step 1: Generate research plan
        var planPrompt = $$$"""
            Repository: {resolvedOwner}/{resolvedName}
            Question: {query}

            Generate a research plan with 3-5 specific subquestions. Return JSON: {{"plan": [{{"step": 1, "question": "...", "search_strategy": "grep|read|list"}}]}}
            """;

        var modelConfig = await ResolveMcpModelConfigAsync(context, cancellationToken);
        if (modelConfig == null)
            return JsonSerializer.Serialize(new { error = true, message = "No model configured for MCP" });

        var requestOptions = new AiRequestOptions
        {
            ApiKey = modelConfig.ApiKey,
            Endpoint = modelConfig.Endpoint,
            RequestType = ParseRequestType(modelConfig.Provider)
        };

        var planAgentOptions = new ChatClientAgentOptions
        {
            ChatOptions = new ChatOptions { MaxOutputTokens = 4000, ToolMode = ChatToolMode.None }
        };

        var (planAgent, _) = agentFactory.CreateChatClientWithTools(
            modelConfig.ModelId, Array.Empty<AITool>(), planAgentOptions, requestOptions);

        var planResult = new StringBuilder();
        var planThread = await planAgent.CreateSessionAsync(cancellationToken);
        await foreach (var update in planAgent.RunStreamingAsync(
            new List<ChatMessage>
            {
                new(ChatRole.System, "You are a research planning assistant. Generate a structured research plan as JSON."),
                new(ChatRole.User, planPrompt)
            }, planThread, cancellationToken: cancellationToken))
        {
            if (!string.IsNullOrEmpty(update.Text))
                planResult.Append(update.Text);
        }

        // Step 2: Execute research turns
        var evidence = new List<string>();
        var allFindings = new StringBuilder();

        for (var turn = 0; turn < maxTurns; turn++)
        {
            var researchPrompt = $"""
                Repository: {resolvedOwner}/{resolvedName}
                Question: {query}

                Research Plan:
                {planResult}

                Files Consulted So Far:
                {(evidence.Count > 0 ? string.Join("\n", evidence.Select(e => $"- {e}")) : "(none yet)")}

                Investigate the next aspect. Use Grep, ReadFile, and ReadDoc tools. Report findings with file:line references.
                """;

            var researchSystemPrompt = $"""
                <system>
                <identity>Deep research assistant for {resolvedOwner}/{resolvedName}. Conduct thorough analysis with evidence tracking.</identity>
                <approach>Use Grep to find patterns, ReadFile to examine code, ReadDoc for documentation. Track all evidence.</approach>
                <output>Provide findings with specific file:line references. Identify gaps.</output>
                </system>
                """;

            var researchAgentOptions = new ChatClientAgentOptions
            {
                ChatOptions = new ChatOptions
                {
                    Tools = tools.ToArray(),
                    ToolMode = ChatToolMode.Auto,
                    Instructions = researchSystemPrompt,
                    MaxOutputTokens = 12000
                }
            };

            var (researchAgent, _) = agentFactory.CreateChatClientWithTools(
                modelConfig.ModelId, tools.ToArray(), researchAgentOptions, requestOptions);

            var turnResult = new StringBuilder();
            var researchThread = await researchAgent.CreateSessionAsync(cancellationToken);
            await foreach (var update in researchAgent.RunStreamingAsync(
                new List<ChatMessage> { new(ChatRole.User, researchPrompt) },
                researchThread, cancellationToken: cancellationToken))
            {
                if (!string.IsNullOrEmpty(update.Text))
                    turnResult.Append(update.Text);
            }

            allFindings.AppendLine(turnResult.ToString());

            if (gitTool != null)
            {
                evidence.AddRange(gitTool.GetReadFiles());
                gitTool.ClearReadFiles();
            }
        }

        // Step 3: Synthesize
        var synthPrompt = $"""
            Repository: {resolvedOwner}/{resolvedName}
            Question: {query}

            Files Consulted:
            {string.Join("\n", evidence.Distinct().Select(e => $"- {e}"))}

            Research Findings:
            {allFindings}

            Synthesize a comprehensive answer with: 1) Executive summary 2) Detailed explanation with file:line refs 3) Recommended next steps
            """;

        var synthAgentOptions = new ChatClientAgentOptions
        {
            ChatOptions = new ChatOptions { MaxOutputTokens = 12000, ToolMode = ChatToolMode.None }
        };

        var (synthAgent, _) = agentFactory.CreateChatClientWithTools(
            modelConfig.ModelId, Array.Empty<AITool>(), synthAgentOptions, requestOptions);

        var synthResult = new StringBuilder();
        var synthThread = await synthAgent.CreateSessionAsync(cancellationToken);
        await foreach (var update in synthAgent.RunStreamingAsync(
            new List<ChatMessage>
            {
                new(ChatRole.System, "Synthesize all research findings into a comprehensive answer with source references."),
                new(ChatRole.User, synthPrompt)
            }, synthThread, cancellationToken: cancellationToken))
        {
            if (!string.IsNullOrEmpty(update.Text))
                synthResult.Append(update.Text);
        }

        return JsonSerializer.Serialize(new
        {
            repository = $"{resolvedOwner}/{resolvedName}",
            query,
            plan = planResult.ToString(),
            answer = synthResult.ToString(),
            sources = evidence.Distinct().ToList(),
            turns = maxTurns
        });
    }

    /// <summary>
    /// Codebase Map MCP tool — structural/graph view generation.
    /// </summary>
    [McpServerTool, Description("Generate a codebase map showing structure, data flow, and dependencies for a given area of the repository. Returns outline + Mermaid diagram + source links.")]
    public static async Task<string> GetCodeMap(
        IContext context,
        AgentFactory agentFactory,
        McpServer mcpServer,
        IOptions<RepositoryAnalyzerOptions> repoOptions,
        [Description("What to map (e.g., 'authentication flow', 'CLI command handling', 'data layer')")] string query,
        [Description("Maximum graph depth (default: 3)")] int maxDepth = 3,
        CancellationToken cancellationToken = default)
    {
        var scopeError = ValidateAndResolveRepositoryScope(mcpServer, out var resolvedOwner, out var resolvedName);
        if (scopeError != null)
            return JsonSerializer.Serialize(new { error = true, message = scopeError });

        if (string.IsNullOrWhiteSpace(query))
            return JsonSerializer.Serialize(new { error = true, message = "Map query is required" });

        if (maxDepth <= 0) maxDepth = 3;
        if (maxDepth > 5) maxDepth = 5;

        var repoPath = BuildRepositoryPath(repoOptions.Value, resolvedOwner!, resolvedName!);
        if (!Directory.Exists(repoPath))
            return JsonSerializer.Serialize(new { error = true, message = "Repository workspace not found" });

        // Step 1: Identify seed files via LLM
        var modelConfig = await ResolveMcpModelConfigAsync(context, cancellationToken);
        if (modelConfig == null)
            return JsonSerializer.Serialize(new { error = true, message = "No model configured for MCP" });

        var requestOptions = new AiRequestOptions
        {
            ApiKey = modelConfig.ApiKey,
            Endpoint = modelConfig.Endpoint,
            RequestType = ParseRequestType(modelConfig.Provider)
        };

        var seedPrompt = $$$"""
            Repository: {resolvedOwner}/{resolvedName}
            Question: {query}

            Identify key files and directories relevant to this question. Return JSON: {{"seeds": ["path/to/file.ts", "src/module/"]}}
            """;

        var seedAgentOptions = new ChatClientAgentOptions
        {
            ChatOptions = new ChatOptions { MaxOutputTokens = 2000, ToolMode = ChatToolMode.None }
        };

        var (seedAgent, _) = agentFactory.CreateChatClientWithTools(
            modelConfig.ModelId, Array.Empty<AITool>(), seedAgentOptions, requestOptions);

        var seedResult = new StringBuilder();
        var seedThread = await seedAgent.CreateSessionAsync(cancellationToken);
        await foreach (var update in seedAgent.RunStreamingAsync(
            new List<ChatMessage>
            {
                new(ChatRole.System, "Identify key files and directories. Return JSON with 'seeds' array."),
                new(ChatRole.User, seedPrompt)
            }, seedThread, cancellationToken: cancellationToken))
        {
            if (!string.IsNullOrEmpty(update.Text))
                seedResult.Append(update.Text);
        }

        // Step 2: Expand graph from seeds
        var visitedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var edges = new List<CodeMapEdge>();
        var sections = new List<CodeMapSection>();

        var gitTool = new GitTool(repoPath);

        // Grep for key terms from the query
        var queryTerms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length > 3)
            .Take(5)
            .ToList();

        foreach (var term in queryTerms)
        {
            var results = await gitTool.GrepAsync(term, null, false, 0, 15, cancellationToken);
            foreach (var r in results.Take(10))
                visitedFiles.Add(r.FilePath);
        }

        // Build sections by directory grouping
        var fileGroups = visitedFiles
            .GroupBy(f => GetMapTopLevelDir(f))
            .OrderBy(g => g.Key)
            .ToList();

        foreach (var group in fileGroups)
        {
            sections.Add(new CodeMapSection
            {
                Name = group.Key,
                Files = group.Select(f => new CodeMapFileEntry { Path = f }).ToList()
            });
        }

        // Build edges from imports
        foreach (var file in visitedFiles.Take(20))
        {
            var deps = await GetMapFileImports(repoPath, file, cancellationToken);
            foreach (var dep in deps.Where(d => visitedFiles.Contains(d)))
            {
                edges.Add(new CodeMapEdge { From = file, To = dep, Type = "imports" });
            }
        }

        // Step 3: Generate Mermaid
        var mermaid = GenerateMapMermaid(sections, edges);

        // Step 4: Generate description
        var descPrompt = $"""
            Repository: {resolvedOwner}/{resolvedName}
            Question: {query}

            Discovered sections:
            {string.Join("\n", sections.Select(s => $"- {s.Name}: {string.Join(", ", s.Files.Take(5).Select(f => f.Path))}"))}

            Key relationships:
            {string.Join("\n", edges.Take(15).Select(e => $"- {e.From} --> {e.To}"))}

            Describe this codebase structure concisely with bullet points.
            """;

        var descAgentOptions = new ChatClientAgentOptions
        {
            ChatOptions = new ChatOptions { MaxOutputTokens = 4000, ToolMode = ChatToolMode.None }
        };

        var (descAgent, _) = agentFactory.CreateChatClientWithTools(
            modelConfig.ModelId, Array.Empty<AITool>(), descAgentOptions, requestOptions);

        var descResult = new StringBuilder();
        var descThread = await descAgent.CreateSessionAsync(cancellationToken);
        await foreach (var update in descAgent.RunStreamingAsync(
            new List<ChatMessage>
            {
                new(ChatRole.System, "Describe the codebase structure concisely."),
                new(ChatRole.User, descPrompt)
            }, descThread, cancellationToken: cancellationToken))
        {
            if (!string.IsNullOrEmpty(update.Text))
                descResult.Append(update.Text);
        }

        return JsonSerializer.Serialize(new
        {
            repository = $"{resolvedOwner}/{resolvedName}",
            query,
            title = query,
            sections = sections.Select(s => new { name = s.Name, files = s.Files.Select(f => new { f.Path }) }).ToList(),
            mermaid,
            description = descResult.ToString(),
            sources = visitedFiles.Select(f => new { path = f }).ToList()
        });
    }

    // --- CodeMap MCP helpers ---

    private static string GenerateMapMermaid(List<CodeMapSection> sections, List<CodeMapEdge> edges)
    {
        var sb = new StringBuilder();
        sb.AppendLine("flowchart TD");
        var nodeIds = new Dictionary<string, string>();
        var nodeId = 0;
        foreach (var section in sections)
        {
            var id = $"N{nodeId++}";
            nodeIds[section.Name] = id;
            sb.AppendLine($"    {id}[{section.Name}<br/>{section.Files.Count} files]");
        }
        foreach (var edge in edges.Take(30))
        {
            var fromDir = GetMapTopLevelDir(edge.From);
            var toDir = GetMapTopLevelDir(edge.To);
            if (fromDir != toDir && nodeIds.TryGetValue(fromDir, out var fromId) && nodeIds.TryGetValue(toDir, out var toId))
                sb.AppendLine($"    {fromId} --> {toId}");
        }
        return sb.ToString();
    }

    private static string GetMapTopLevelDir(string filePath)
    {
        if (string.IsNullOrEmpty(filePath)) return "(root)";
        var parts = filePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 ? parts[0] : "(root)";
    }

    private static async Task<List<string>> GetMapFileImports(string repoPath, string filePath, CancellationToken ct)
    {
        var imports = new List<string>();
        var fullPath = Path.Combine(repoPath, filePath);
        if (!File.Exists(fullPath)) return imports;
        try
        {
            var content = await File.ReadAllTextAsync(fullPath, ct);
            var ext = Path.GetExtension(filePath).ToLowerInvariant();
            foreach (var line in content.Split('\n').Take(50))
            {
                var trimmed = line.Trim();
                if (ext == ".cs" && trimmed.StartsWith("using ") && trimmed.Contains(';'))
                    imports.Add(trimmed.Substring(6).Trim().Replace(";", "").Replace("static ", "").Trim());
                else if ((ext == ".ts" || ext == ".tsx" || ext == ".js" || ext == ".jsx") &&
                         (trimmed.StartsWith("import ") || trimmed.Contains("require(")))
                {
                    var match = System.Text.RegularExpressions.Regex.Match(trimmed, @"(?:from\s+['""]([^'""]+)['""]|require\(['""]([^'""]+)['""])");
                    if (match.Success) imports.Add(match.Groups[1].Value ?? match.Groups[2].Value);
                }
                else if (ext == ".py" && (trimmed.StartsWith("import ") || trimmed.StartsWith("from ")))
                    imports.Add(trimmed);
            }
        }
        catch { }
        return imports;
    }

    private sealed class DocSearchMatch
    {
        public string Title { get; init; } = string.Empty;
        public string Path { get; init; } = string.Empty;
        public int MatchLine { get; init; }
        public string Snippet { get; init; } = string.Empty;
    }

    private sealed class CodeMapSection
    {
        public string Name { get; set; } = "";
        public List<CodeMapFileEntry> Files { get; set; } = new();
    }

    private sealed class CodeMapFileEntry
    {
        public string Path { get; set; } = "";
    }

    private sealed class CodeMapEdge
    {
        public string From { get; set; } = "";
        public string To { get; set; } = "";
        public string Type { get; set; } = "imports";
    }
}
