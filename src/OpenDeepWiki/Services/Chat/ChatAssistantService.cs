using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Anthropic.Models.Messages;
using LibGit2Sharp;
using Microsoft.Agents.AI;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OpenDeepWiki.Agents;
using OpenDeepWiki.Agents.Tools;
using OpenDeepWiki.Chat.Exceptions;
using OpenDeepWiki.EFCore;
using OpenDeepWiki.Entities;
using OpenDeepWiki.Services.Repositories;
using GitRepository = LibGit2Sharp.Repository;

namespace OpenDeepWiki.Services.Chat;

/// <summary>
/// DTO for chat assistant configuration.
/// </summary>
public class ChatAssistantConfigDto
{
    public bool IsEnabled { get; set; }
    public List<string> EnabledModelIds { get; set; } = new();
    public List<string> EnabledMcpIds { get; set; } = new();
    public List<string> EnabledSkillIds { get; set; } = new();
    public string? DefaultModelId { get; set; }
    public bool EnableImageUpload { get; set; }
}

/// <summary>
/// DTO for model configuration.
/// </summary>
public class ModelConfigDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public string ModelId { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsDefault { get; set; }
    public bool IsEnabled { get; set; } = true; // All returned models are enabled
}

/// <summary>
/// DTO for chat message.
/// </summary>
public class ChatMessageDto
{
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public List<string>? Images { get; set; }
    public List<ToolCallDto>? ToolCalls { get; set; }
    public ToolResultDto? ToolResult { get; set; }
    /// <summary>
    /// Quoted selected text
    /// </summary>
    public QuotedTextDto? QuotedText { get; set; }
}

/// <summary>
/// DTO for quoted/selected text.
/// </summary>
public class QuotedTextDto
{
    /// <summary>
    /// Title of the quotation source (e.g., document title)
    /// </summary>
    public string? Title { get; set; }
    /// <summary>
    /// Selected text content
    /// </summary>
    public string Text { get; set; } = string.Empty;
}

/// <summary>
/// DTO for tool call.
/// </summary>
public class ToolCallDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Dictionary<string, object>? Arguments { get; set; }
}

/// <summary>
/// DTO for tool result.
/// </summary>
public class ToolResultDto
{
    public string ToolCallId { get; set; } = string.Empty;
    public string Result { get; set; } = string.Empty;
    public bool IsError { get; set; }
}

/// <summary>
/// DTO for document context.
/// </summary>
public class DocContextDto
{
    public string Owner { get; set; } = string.Empty;
    public string Repo { get; set; } = string.Empty;
    public string Branch { get; set; } = string.Empty;
    public string Language { get; set; } = string.Empty;
    public string CurrentDocPath { get; set; } = string.Empty;
    public List<CatalogItemDto> CatalogMenu { get; set; } = new();
    /// <summary>
    /// User's preferred language for AI responses (e.g., "zh-CN", "en")
    /// </summary>
    public string UserLanguage { get; set; } = "en";
}

/// <summary>
/// DTO for catalog item.
/// </summary>
public class CatalogItemDto
{
    public string Title { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public List<CatalogItemDto>? Children { get; set; }
}

/// <summary>
/// DTO for chat request.
/// </summary>
public class ChatRequest
{
    public List<ChatMessageDto> Messages { get; set; } = new();
    public string ModelId { get; set; } = string.Empty;
    public DocContextDto Context { get; set; } = new();
    public string? AppId { get; set; }
    /// <summary>
    /// Answer mode: "fast" | "research" | "map" | "auto". Default: "fast".
    /// </summary>
    public string? Mode { get; set; }
    /// <summary>
    /// Backward compatibility: when true, uses research mode. Prefer using Mode instead.
    /// </summary>
    public bool? DeepResearch { get; set; }
    /// <summary>
    /// Additional repositories to include in cross-repo research or map modes.
    /// Each entry is "owner/repo" format. When non-empty and mode is "research" or "map",
    /// routes to the cross-repo implementation.
    /// </summary>
    public List<string>? AdditionalRepos { get; set; }
}

/// <summary>
/// SSE event types.
/// </summary>
public static class SSEEventType
{
    public const string Content = "content";
    public const string Thinking = "thinking";
    public const string ToolCall = "tool_call";
    public const string ToolResult = "tool_result";
    public const string Done = "done";
    public const string Error = "error";
    // Deep Research events
    public const string ResearchPlan = "research_plan";
    public const string ResearchFinding = "research_finding";
    public const string ResearchComplete = "research_complete";
    // Codebase Map events
    public const string CodeMap = "codemap";
}

/// <summary>
/// SSE event data.
/// </summary>
public class SSEEvent
{
    public string Type { get; set; } = string.Empty;
    public object? Data { get; set; }
}

/// <summary>
/// Interface for chat assistant service.
/// </summary>
public interface IChatAssistantService
{
    /// <summary>
    /// Gets the chat assistant configuration.
    /// </summary>
    Task<ChatAssistantConfigDto> GetConfigAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the list of available models for the chat assistant.
    /// </summary>
    Task<List<ModelConfigDto>> GetAvailableModelsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Streams chat responses using SSE.
    /// </summary>
    IAsyncEnumerable<SSEEvent> StreamChatAsync(
        ChatRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Chat assistant service implementation.
/// </summary>
public class ChatAssistantService : IChatAssistantService
{
    private readonly IContext _context;
    private readonly IContextFactory _contextFactory;
    private readonly AgentFactory _agentFactory;
    private readonly IMcpToolConverter _mcpToolConverter;
    private readonly ISkillToolConverter _skillToolConverter;
    private readonly RepositoryAnalyzerOptions _repoOptions;
    private readonly IChatLogService _chatLogService;
    private readonly ILogger<ChatAssistantService> _logger;

    public ChatAssistantService(
        IContext context,
        IContextFactory contextFactory,
        AgentFactory agentFactory,
        IMcpToolConverter mcpToolConverter,
        ISkillToolConverter skillToolConverter,
        IOptions<RepositoryAnalyzerOptions> repoOptions,
        IChatLogService chatLogService,
        ILogger<ChatAssistantService> logger)
    {
        _context = context;
        _contextFactory = contextFactory;
        _agentFactory = agentFactory;
        _mcpToolConverter = mcpToolConverter;
        _skillToolConverter = skillToolConverter;
        _repoOptions = repoOptions.Value;
        _chatLogService = chatLogService;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ChatAssistantConfigDto> GetConfigAsync(CancellationToken cancellationToken = default)
    {
        var config = await _context.ChatAssistantConfigs
            .FirstOrDefaultAsync(cancellationToken);

        if (config == null)
        {
            return new ChatAssistantConfigDto { IsEnabled = false };
        }

        return new ChatAssistantConfigDto
        {
            IsEnabled = config.IsEnabled,
            EnabledModelIds = ParseJsonArray(config.EnabledModelIds),
            EnabledMcpIds = ParseJsonArray(config.EnabledMcpIds),
            EnabledSkillIds = ParseJsonArray(config.EnabledSkillIds),
            DefaultModelId = config.DefaultModelId,
            EnableImageUpload = config.EnableImageUpload
        };
    }

    /// <inheritdoc />
    public async Task<List<ModelConfigDto>> GetAvailableModelsAsync(CancellationToken cancellationToken = default)
    {
        var config = await GetConfigAsync(cancellationToken);

        if (!config.IsEnabled || config.EnabledModelIds.Count == 0)
        {
            return new List<ModelConfigDto>();
        }

        var models = await _context.ModelConfigs
            .Where(m => config.EnabledModelIds.Contains(m.Id) && m.IsActive && !m.IsDeleted)
            .Select(m => new ModelConfigDto
            {
                Id = m.Id,
                Name = m.Name,
                Provider = m.Provider,
                ModelId = m.ModelId,
                Description = m.Description,
                IsDefault = m.Id == config.DefaultModelId || m.IsDefault,
                IsEnabled = true // All returned models are enabled
            })
            .ToListAsync(cancellationToken);

        return models;
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SSEEvent> StreamChatAsync(
        ChatRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var sessionId = Guid.NewGuid();
        IAsyncEnumerable<SSEEvent>? stream = null;
        Exception? capturedException = null;

        try
        {
            // Start streaming the chat response
            stream = InternalStreamChatAsync(request, sessionId, cancellationToken);
        }
        catch (Exception ex)
        {
            capturedException = ex;
        }
        if (capturedException != null)
        {
            yield return new SSEEvent
            {
                // Log the error and return a structured error response to the client
                Type = SSEEventType.Error,
                Data = SSEErrorResponse.CreateNonRetryable(
                    ChatErrorCodes.INTERNAL_ERROR,
                    "An error occurred while initializing the request")
            };
            yield break;
        }
        // If stream is null for some reason, return an error event
        if (stream != null)
        {
            Exception? streamException = null;
            var enumerator = stream.WithCancellation(cancellationToken).GetAsyncEnumerator();
            while (true)
            {
                try
                {
                    if (!await enumerator.MoveNextAsync()) break;
                }
                catch (Exception ex)
                {
                    streamException = ex;
                    break;
                }
                yield return enumerator.Current;
            }

            if (streamException != null)
            {
                await _chatLogService.LogChatErrorAsync(sessionId, streamException, request.ModelId, cancellationToken);
                _logger.LogError(streamException, "Error during streaming for session {SessionId}", sessionId);
                yield return new SSEEvent { Type = SSEEventType.Error, Data = "Stream interrupted" };
            }
        }
    }
    

    private async IAsyncEnumerable<SSEEvent> InternalStreamChatAsync(
    ChatRequest request,
    Guid sessionId,
    [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // Get configuration
        var config = await GetConfigAsync(cancellationToken);

        if (!config.IsEnabled)
        {
            yield return new SSEEvent
            {
                Type = SSEEventType.Error,
                Data = SSEErrorResponse.CreateNonRetryable(
                    ChatErrorCodes.FEATURE_DISABLED,
                    "Chat assistant feature is not enabled")
            };
            yield break;
        }


        // Validate model
        var modelConfig = await GetModelConfigAsync(request.ModelId, config, cancellationToken);
        if (modelConfig == null)
        {
            yield return new SSEEvent
            {
                Type = SSEEventType.Error,
                Data = SSEErrorResponse.CreateNonRetryable(
                    ChatErrorCodes.MODEL_UNAVAILABLE,
                    "Model unavailable, please choose another model")
            };
            yield break;
        }

        // Determine answer mode
        var mode = request.Mode;
        // Backward compatibility: deepResearch=true maps to "research" mode
        if (mode == null && request.DeepResearch == true)
            mode = "research";
        mode ??= "fast";
        if (mode == "auto")
        {
            var lastUserMsg = GetLastUserMessage(request);
            mode = QuestionClassifier.Classify(lastUserMsg);
            _logger.LogInformation("Auto-classified question as mode: {Mode}", mode);
        }

        // Build common tools and context
        var tools = new List<AITool>();
        var repositoryPath = GetRepositoryPath(request.Context.Owner, request.Context.Repo);

        GitTool? gitTool = null;
        if (Directory.Exists(repositoryPath))
        {
            try
            {
                CheckoutBranch(repositoryPath, request.Context.Branch);
                gitTool = new GitTool(repositoryPath);
                tools.AddRange(gitTool.GetTools());
                _logger.LogInformation("GitTool initialized for {Owner}/{Repo}@{Branch} with path {RepoPath}",
                    request.Context.Owner, request.Context.Repo, request.Context.Branch, repositoryPath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to initialize GitTool for {Owner}/{Repo}@{Branch}",
                    request.Context.Owner, request.Context.Repo, request.Context.Branch);
            }
        }
        else
        {
            _logger.LogWarning("Repository path does not exist: {RepoPath}", repositoryPath);
        }

        var chatDocReaderTool = await ChatDocReaderTool.CreateAsync(
            _context,
            request.Context.Owner,
            request.Context.Repo,
            request.Context.Branch,
            request.Context.Language,
            cancellationToken);
        tools.Add(chatDocReaderTool.GetTool());

        // Add MCP tools
        if (config.EnabledMcpIds.Count > 0)
        {
            var mcpTools = await _mcpToolConverter.ConvertMcpConfigsToToolsAsync(
                config.EnabledMcpIds, cancellationToken);
            tools.AddRange(mcpTools);
        }

        // Add Skill tools
        if (config.EnabledSkillIds.Count > 0)
        {
            var skillTools = await _skillToolConverter.ConvertSkillConfigsToToolsAsync(
                config.EnabledSkillIds, cancellationToken);
            tools.AddRange(skillTools);
        }


        // Build common request context for all modes
        var commonContext = new AgentRunContext
        {
            Request = request,
            Config = config,
            ModelConfig = modelConfig,
            Tools = tools,
            GitTool = gitTool,
            RepositoryPath = repositoryPath,
            SessionId = sessionId
        };

        // Route to the appropriate engine
        await foreach (var evt in RunModeAsync(mode, commonContext, cancellationToken))
        {
            yield return evt;
        }
    }

    private async IAsyncEnumerable<SSEEvent> RunModeAsync(
        string mode,
        AgentRunContext common,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var additionalRepos = common.Request.AdditionalRepos ?? new List<string>();
        var hasCrossRepos = additionalRepos.Count > 0;

        switch (mode)
        {
            case "research":
                if (hasCrossRepos)
                    await foreach (var evt in RunCrossResearchAsync(common, additionalRepos, cancellationToken))
                        yield return evt;
                else
                    await foreach (var evt in RunResearchAsync(common, cancellationToken))
                        yield return evt;
                break;

            case "map":
                if (hasCrossRepos)
                    await foreach (var evt in RunCrossMapAsync(common, additionalRepos, cancellationToken))
                        yield return evt;
                else
                    await foreach (var evt in RunMapAsync(common, cancellationToken))
                        yield return evt;
                break;

            default: // "fast" — existing behavior
                await foreach (var evt in RunFastAsync(common, cancellationToken))
                    yield return evt;
                break;
        }
    }

    /// <summary>
    /// Shared context for all answer modes.
    /// </summary>
    private class AgentRunContext
    {
        public required ChatRequest Request { get; init; }
        public required ChatAssistantConfigDto Config { get; init; }
        public required ModelConfig ModelConfig { get; init; }
        public required List<AITool> Tools { get; init; }
        public GitTool? GitTool { get; init; }
        public required string RepositoryPath { get; init; }
        public required Guid SessionId { get; init; }
    }

    private static string GetLastUserMessage(ChatRequest request)
    {
        var lastUser = request.Messages.LastOrDefault(m =>
            string.Equals(m.Role, "user", StringComparison.OrdinalIgnoreCase));
        return lastUser?.Content ?? string.Empty;
    }

    /// <summary>
    /// Fast Ask — existing single-pass RAG behavior.
    /// </summary>
    private async IAsyncEnumerable<SSEEvent> RunFastAsync(
        AgentRunContext common,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var request = common.Request;
        var config = common.Config;
        var modelConfig = common.ModelConfig;
        var tools = common.Tools;
        var gitTool = common.GitTool;

        // Build system prompt
        var systemPrompt = BuildSystemPrompt(request.Context, gitTool != null);

        // Create agent
        var agentOptions = new ChatClientAgentOptions
        {
            ChatOptions = new ChatOptions
            {
                Tools = tools.ToArray(),
                ToolMode = ChatToolMode.Auto,
                Instructions = systemPrompt,
                MaxOutputTokens = 32000
            }
        };

        var requestOptions = new AiRequestOptions
        {
            ApiKey = modelConfig.ApiKey,
            Endpoint = modelConfig.Endpoint,
            RequestType = ParseRequestType(modelConfig.Provider)
        };

        var (agent, _) = _agentFactory.CreateChatClientWithTools(
            modelConfig.ModelId,
            tools.ToArray(),
            agentOptions,
            requestOptions);

        var chatMessages = new List<ChatMessage>();
        chatMessages.AddRange(BuildChatMessages(request.Messages));

        var inputTokens = 0;
        var outputTokens = 0;
        var currentBlockIndex = -1;
        var currentBlockType = "";
        var currentToolId = "";
        var currentToolName = "";
        var toolInputJson = new System.Text.StringBuilder();
        var openAiToolCalls = new Dictionary<int, (string Id, string Name, System.Text.StringBuilder Args)>();

        var thread = await agent.CreateSessionAsync(cancellationToken);

        await foreach (var update in
                          agent.RunStreamingAsync(chatMessages, thread, cancellationToken: cancellationToken))
        {
            if (!string.IsNullOrEmpty(update.Text))
            {
                yield return new SSEEvent
                {
                    Type = SSEEventType.Content,
                    Data = update.Text
                };
            }

            if (update.RawRepresentation is OpenAI.Chat.StreamingChatCompletionUpdate chatCompletionUpdate &&
                chatCompletionUpdate.ToolCallUpdates.Count > 0)
            {
                foreach (var toolCall in chatCompletionUpdate.ToolCallUpdates)
                {
                    var index = toolCall.Index;
                    if (!string.IsNullOrEmpty(toolCall.FunctionName))
                    {
                        var toolId = toolCall.ToolCallId ?? Guid.NewGuid().ToString();
                        openAiToolCalls[index] = (toolId, toolCall.FunctionName, new System.Text.StringBuilder());
                        yield return new SSEEvent
                        {
                            Type = SSEEventType.ToolCall,
                            Data = new ToolCallDto
                            {
                                Id = toolId,
                                Name = toolCall.FunctionName,
                                Arguments = null
                            }
                        };
                    }
                    var str = Encoding.UTF8.GetString(toolCall.FunctionArgumentsUpdate);
                    if (!string.IsNullOrEmpty(str) && openAiToolCalls.ContainsKey(index))
                    {
                        openAiToolCalls[index].Args.Append(str);
                    }
                }
            }

            if (update.RawRepresentation is OpenAI.Chat.StreamingChatCompletionUpdate finishUpdate)
            {
                var finishReason = finishUpdate.FinishReason;
                if (finishReason == OpenAI.Chat.ChatFinishReason.ToolCalls)
                {
                    foreach (var kvp in openAiToolCalls)
                    {
                        var (id, name, args) = kvp.Value;
                        var argsStr = args.ToString();
                        Dictionary<string, object>? arguments = null;
                        if (!string.IsNullOrEmpty(argsStr))
                        {
                            try { arguments = JsonSerializer.Deserialize<Dictionary<string, object>>(argsStr); }
                            catch { /* ignore */ }
                        }
                        yield return new SSEEvent
                        {
                            Type = SSEEventType.ToolCall,
                            Data = new ToolCallDto { Id = id, Name = name, Arguments = arguments }
                        };
                    }
                    openAiToolCalls.Clear();
                }
            }

            if (update.RawRepresentation is ChatResponseUpdate chatResponseUpdate)
            {
                if (chatResponseUpdate.RawRepresentation is RawMessageStreamEvent { Value: RawMessageDeltaEvent deltaEvent })
                {
                    inputTokens = (int)((int)(deltaEvent.Usage.InputTokens ?? inputTokens) +
                        deltaEvent.Usage.CacheCreationInputTokens + deltaEvent.Usage.CacheReadInputTokens ?? 0);
                    outputTokens = (int)(deltaEvent.Usage.OutputTokens);
                }
                else if (chatResponseUpdate.RawRepresentation is RawMessageStreamEvent rawMessageStreamEvent)
                {
                    if (rawMessageStreamEvent.Json.TryGetProperty("type", out var typeElement))
                    {
                        var eventType = typeElement.GetString();
                        if (eventType == "content_block_start")
                        {
                            if (rawMessageStreamEvent.Json.TryGetProperty("index", out var idxElem))
                                currentBlockIndex = idxElem.GetInt32();
                            if (rawMessageStreamEvent.Json.TryGetProperty("content_block", out var cb))
                            {
                                var blockType = cb.TryGetProperty("type", out var btElem) ? btElem.GetString() ?? "" : "";
                                currentBlockType = blockType;
                                if (blockType == "thinking")
                                {
                                    yield return new SSEEvent { Type = SSEEventType.Thinking, Data = new { type = "start", index = currentBlockIndex } };
                                }
                                else if (blockType == "tool_use")
                                {
                                    currentToolId = cb.TryGetProperty("id", out var idElem) ? idElem.GetString() ?? "" : "";
                                    currentToolName = cb.TryGetProperty("name", out var nameElem) ? nameElem.GetString() ?? "" : "";
                                    toolInputJson.Clear();
                                    yield return new SSEEvent
                                    {
                                        Type = SSEEventType.ToolCall,
                                        Data = new ToolCallDto { Id = currentToolId, Name = currentToolName, Arguments = null }
                                    };
                                }
                            }
                        }
                        else if (eventType == "content_block_delta")
                        {
                            if (rawMessageStreamEvent.Json.TryGetProperty("delta", out var delta))
                            {
                                var deltaType = delta.TryGetProperty("type", out var dtElem) ? dtElem.GetString() : null;
                                if (deltaType == "thinking_delta")
                                {
                                    var thinkingText = delta.TryGetProperty("thinking", out var thElem) ? thElem.GetString() ?? "" : "";
                                    if (!string.IsNullOrEmpty(thinkingText))
                                        yield return new SSEEvent { Type = SSEEventType.Thinking, Data = new { type = "delta", content = thinkingText, index = currentBlockIndex } };
                                }
                                else if (deltaType == "input_json_delta")
                                {
                                    var partialJson = delta.TryGetProperty("partial_json", out var pjElem) ? pjElem.GetString() ?? "" : "";
                                    toolInputJson.Append(partialJson);
                                }
                            }
                        }
                        else if (eventType == "content_block_stop")
                        {
                            if (currentBlockType == "tool_use" && !string.IsNullOrEmpty(currentToolId))
                            {
                                Dictionary<string, object>? arguments = null;
                                var jsonStr = toolInputJson.ToString();
                                if (!string.IsNullOrEmpty(jsonStr))
                                {
                                    try { arguments = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonStr); }
                                    catch { /* ignore */ }
                                }
                                yield return new SSEEvent
                                {
                                    Type = SSEEventType.ToolCall,
                                    Data = new ToolCallDto { Id = currentToolId, Name = currentToolName, Arguments = arguments }
                                };
                                currentToolId = "";
                                currentToolName = "";
                                toolInputJson.Clear();
                            }
                            currentBlockType = "";
                        }
                    }
                }
            }
            else
            {
                var usage = update.Contents.OfType<UsageContent>().FirstOrDefault()?.Details;
                if (usage != null)
                {
                    inputTokens = (int)(usage.InputTokenCount ?? inputTokens);
                    outputTokens = (int)(usage.OutputTokenCount ?? outputTokens);
                }
            }
        }

        await RecordTokenUsageAsync(inputTokens, outputTokens, modelConfig.ModelId, request.Context, cancellationToken);

        yield return new SSEEvent
        {
            Type = SSEEventType.Done,
            Data = new { inputTokens, outputTokens }
        };
    }

    /// <summary>
    /// Deep Research — iterative multi-turn investigation.
    /// </summary>
    private async IAsyncEnumerable<SSEEvent> RunResearchAsync(
        AgentRunContext common,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var request = common.Request;
        var modelConfig = common.ModelConfig;
        var tools = common.Tools;
        var gitTool = common.GitTool;

        // Emit research start
        yield return new SSEEvent
        {
            Type = SSEEventType.ResearchPlan,
            Data = new { status = "starting", message = "Analyzing question and planning research..." }
        };

        // Step 1: Generate research plan
        var lastUserMsg = GetLastUserMessage(request);
        var planPrompt = BuildResearchPlanPrompt(lastUserMsg, request.Context);

        var planAgentOptions = new ChatClientAgentOptions
        {
            ChatOptions = new ChatOptions
            {
                MaxOutputTokens = 4000,
                ToolMode = ChatToolMode.None
            }
        };

        var planRequestOptions = new AiRequestOptions
        {
            ApiKey = modelConfig.ApiKey,
            Endpoint = modelConfig.Endpoint,
            RequestType = ParseRequestType(modelConfig.Provider)
        };

        var (planAgent, _) = _agentFactory.CreateChatClientWithTools(
            modelConfig.ModelId, Array.Empty<AITool>(), planAgentOptions, planRequestOptions);

        var planMessages = new List<ChatMessage>
        {
            new(ChatRole.System, "You are a research planning assistant. Given a question about a codebase, generate a structured research plan with 3-7 specific subquestions. Return JSON: {\"plan\": [{\"step\": 1, \"question\": \"...\", \"search_strategy\": \"grep|read|list\"}]}"),
            new(ChatRole.User, planPrompt)
        };

        var planResult = new StringBuilder();
        var planThread = await planAgent.CreateSessionAsync(cancellationToken);
        await foreach (var update in planAgent.RunStreamingAsync(planMessages, planThread, cancellationToken: cancellationToken))
        {
            if (!string.IsNullOrEmpty(update.Text))
                planResult.Append(update.Text);
        }

        yield return new SSEEvent
        {
            Type = SSEEventType.ResearchPlan,
            Data = new { status = "planned", plan = planResult.ToString() }
        };

        // Step 2: Execute research turns
        var evidence = new List<ResearchEvidence>();
        var maxTurns = 3; // Keep it reasonable for streaming

        for (var turn = 0; turn < maxTurns; turn++)
        {
            yield return new SSEEvent
            {
                Type = SSEEventType.ResearchFinding,
                Data = new { status = "investigating", turn = turn + 1, message = $"Research turn {turn + 1}..." }
            };

            // Build research context from plan + accumulated evidence
            var researchPrompt = BuildResearchExecutionPrompt(lastUserMsg, planResult.ToString(), evidence, request.Context);

            var researchSystemPrompt = BuildResearchSystemPrompt(request.Context, gitTool != null);

            var researchAgentOptions = new ChatClientAgentOptions
            {
                ChatOptions = new ChatOptions
                {
                    Tools = tools.ToArray(),
                    ToolMode = ChatToolMode.Auto,
                    Instructions = researchSystemPrompt,
                    MaxOutputTokens = 16000
                }
            };

            var (researchAgent, _) = _agentFactory.CreateChatClientWithTools(
                modelConfig.ModelId, tools.ToArray(), researchAgentOptions, planRequestOptions);

            var researchMessages = new List<ChatMessage>
            {
                new(ChatRole.User, researchPrompt)
            };

            var turnResult = new StringBuilder();
            var researchThread = await researchAgent.CreateSessionAsync(cancellationToken);
            await foreach (var update in researchAgent.RunStreamingAsync(researchMessages, researchThread, cancellationToken: cancellationToken))
            {
                if (!string.IsNullOrEmpty(update.Text))
                {
                    turnResult.Append(update.Text);
                    yield return new SSEEvent
                    {
                        Type = SSEEventType.Content,
                        Data = update.Text
                    };
                }
            }

            // Collect evidence from this turn
            if (gitTool != null)
            {
                evidence.AddRange(gitTool.GetReadFiles().Select(f => new ResearchEvidence
                {
                    Path = f,
                    Turn = turn + 1
                }));
            }

            yield return new SSEEvent
            {
                Type = SSEEventType.ResearchFinding,
                Data = new
                {
                    status = "turn_complete",
                    turn = turn + 1,
                    filesConsulted = gitTool?.GetReadFiles() ?? new List<string>()
                }
            };
        }

        // Step 3: Synthesize final answer
        yield return new SSEEvent
        {
            Type = SSEEventType.ResearchFinding,
            Data = new { status = "synthesizing", message = "Synthesizing final answer..." }
        };

        var synthesisPrompt = BuildResearchSynthesisPrompt(lastUserMsg, evidence, request.Context);

        var synthAgentOptions = new ChatClientAgentOptions
        {
            ChatOptions = new ChatOptions
            {
                MaxOutputTokens = 16000,
                ToolMode = ChatToolMode.None
            }
        };

        var (synthAgent, _) = _agentFactory.CreateChatClientWithTools(
            modelConfig.ModelId, Array.Empty<AITool>(), synthAgentOptions, planRequestOptions);

        var synthMessages = new List<ChatMessage>
        {
            new(ChatRole.System, $"You are a research synthesis assistant. Synthesize all research findings into a comprehensive, well-structured answer. Include source file references. Respond in {GetResponseLanguage(request.Context.UserLanguage)}."),
            new(ChatRole.User, synthesisPrompt)
        };

        var synthThread = await synthAgent.CreateSessionAsync(cancellationToken);
        await foreach (var update in synthAgent.RunStreamingAsync(synthMessages, synthThread, cancellationToken: cancellationToken))
        {
            if (!string.IsNullOrEmpty(update.Text))
            {
                yield return new SSEEvent
                {
                    Type = SSEEventType.Content,
                    Data = update.Text
                };
            }
        }

        yield return new SSEEvent
        {
            Type = SSEEventType.ResearchComplete,
            Data = new
            {
                status = "complete",
                sources = evidence.Select(e => new { e.Path, e.Turn }).ToList(),
                totalTurns = maxTurns
            }
        };

        yield return new SSEEvent
        {
            Type = SSEEventType.Done,
            Data = new { inputTokens = 0, outputTokens = 0 }
        };
    }

    /// <summary>
    /// Codebase Map — structural/graph view generation.
    /// </summary>
    private async IAsyncEnumerable<SSEEvent> RunMapAsync(
        AgentRunContext common,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var request = common.Request;
        var modelConfig = common.ModelConfig;
        var tools = common.Tools;
        var gitTool = common.GitTool;
        var repositoryPath = common.RepositoryPath;

        yield return new SSEEvent
        {
            Type = SSEEventType.CodeMap,
            Data = new { status = "starting", message = "Generating codebase map..." }
        };

        var lastUserMsg = GetLastUserMessage(request);

        // Step 1: Use LLM to identify seed files/symbols from the question
        var seedPrompt = BuildMapSeedPrompt(lastUserMsg, request.Context);

        var seedAgentOptions = new ChatClientAgentOptions
        {
            ChatOptions = new ChatOptions
            {
                MaxOutputTokens = 4000,
                ToolMode = ChatToolMode.None
            }
        };

        var requestOptions = new AiRequestOptions
        {
            ApiKey = modelConfig.ApiKey,
            Endpoint = modelConfig.Endpoint,
            RequestType = ParseRequestType(modelConfig.Provider)
        };

        var (seedAgent, _) = _agentFactory.CreateChatClientWithTools(
            modelConfig.ModelId, Array.Empty<AITool>(), seedAgentOptions, requestOptions);

        var seedMessages = new List<ChatMessage>
        {
            new(ChatRole.System, "You are a codebase analysis assistant. Given a question about codebase structure, identify the key files, symbols, and directories to investigate. Return a JSON list of seed paths: {\"seeds\": [\"path/to/file.ts\", \"src/module/\"]}"),
            new(ChatRole.User, seedPrompt)
        };

        var seedResult = new StringBuilder();
        var seedThread = await seedAgent.CreateSessionAsync(cancellationToken);
        await foreach (var update in seedAgent.RunStreamingAsync(seedMessages, seedThread, cancellationToken: cancellationToken))
        {
            if (!string.IsNullOrEmpty(update.Text))
                seedResult.Append(update.Text);
        }

        // Step 2: Expand graph from seeds using GitTool
        var mapSections = new List<MapSection>();
        var allEdges = new List<MapEdge>();
        var visitedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (gitTool != null && Directory.Exists(repositoryPath))
        {
            // Grep for key symbols to find actual file references
            var seedTerms = lastUserMsg.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length > 3 && !IsCommonWord(w))
                .Take(5)
                .ToList();

            foreach (var term in seedTerms)
            {
                var grepResults = await gitTool.GrepAsync(term, null, false, 0, 20, cancellationToken);
                foreach (var result in grepResults.Take(10))
                {
                    if (!visitedFiles.Contains(result.FilePath))
                    {
                        visitedFiles.Add(result.FilePath);
                    }
                }
            }

            // Build sections by grouping files by directory
            var fileGroups = visitedFiles
                .GroupBy(f => GetTopLevelDir(f))
                .OrderBy(g => g.Key);

            foreach (var group in fileGroups)
            {
                mapSections.Add(new MapSection
                {
                    Name = group.Key,
                    Files = group.Select(f => new MapFileEntry
                    {
                        Path = f,
                        Summary = ""
                    }).ToList()
                });
            }

            // Build edges from import analysis
            foreach (var file in visitedFiles.Take(30))
            {
                var deps = await GetFileImports(repositoryPath, file, cancellationToken);
                foreach (var dep in deps)
                {
                    allEdges.Add(new MapEdge
                    {
                        From = file,
                        To = dep,
                        Type = "imports"
                    });
                }
            }
        }

        // Step 3: Generate Mermaid diagram
        var mermaid = GenerateMermaidDiagram(mapSections, allEdges);

        // Step 4: Use LLM to generate structured description
        var mapDescriptionPrompt = BuildMapDescriptionPrompt(lastUserMsg, mapSections, allEdges, request.Context);

        var mapDescAgentOptions = new ChatClientAgentOptions
        {
            ChatOptions = new ChatOptions
            {
                MaxOutputTokens = 8000,
                ToolMode = ChatToolMode.None
            }
        };

        var (mapDescAgent, _) = _agentFactory.CreateChatClientWithTools(
            modelConfig.ModelId, Array.Empty<AITool>(), mapDescAgentOptions, requestOptions);

        var mapDescMessages = new List<ChatMessage>
        {
            new(ChatRole.System, $"You are a codebase mapping assistant. Describe the codebase structure shown in the map. Be concise. Use bullet points. Respond in {GetResponseLanguage(request.Context.UserLanguage)}."),
            new(ChatRole.User, mapDescriptionPrompt)
        };

        var mapDescription = new StringBuilder();
        var mapDescThread = await mapDescAgent.CreateSessionAsync(cancellationToken);
        await foreach (var update in mapDescAgent.RunStreamingAsync(mapDescMessages, mapDescThread, cancellationToken: cancellationToken))
        {
            if (!string.IsNullOrEmpty(update.Text))
            {
                mapDescription.Append(update.Text);
                yield return new SSEEvent { Type = SSEEventType.Content, Data = update.Text };
            }
        }

        yield return new SSEEvent
        {
            Type = SSEEventType.CodeMap,
            Data = new
            {
                status = "complete",
                title = lastUserMsg,
                sections = mapSections.Select(s => new
                {
                    name = s.Name,
                    files = s.Files.Select(f => new { f.Path, f.Summary })
                }).ToList(),
                mermaid,
                sources = visitedFiles.Select(f => new { path = f }).ToList()
            }
        };

        yield return new SSEEvent
        {
            Type = SSEEventType.Done,
            Data = new { inputTokens = 0, outputTokens = 0 }
        };
    }

    // --- Research helpers ---

    private string BuildResearchPlanPrompt(string question, DocContextDto context)
    {
        return $$$"""
            Repository: {context.Owner}/{context.Repo}
            Branch: {context.Branch}
            Question: {question}

            Generate a research plan to answer this question. Break it into 3-7 specific subquestions that can be investigated by reading source code, searching for patterns, and examining file relationships.

            Return JSON: {{"plan": [{{"step": 1, "question": "...", "search_strategy": "grep|read|list"}}]}}
            """;
    }

    private string BuildResearchSystemPrompt(DocContextDto context, bool hasCodeAccess)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<system>");
        sb.AppendLine($"<identity>You are a deep research assistant investigating the repository \"{context.Owner}/{context.Repo}\". You conduct thorough, multi-turn analysis with evidence tracking.</identity>");
        sb.AppendLine();
        sb.AppendLine("<approach>");
        sb.AppendLine("1. Use Grep to find relevant code patterns and symbols");
        sb.AppendLine("2. Use ReadFile to examine key files in detail");
        sb.AppendLine("3. Use ListFiles to understand module structure");
        sb.AppendLine("4. Use ReadDoc to check generated documentation");
        sb.AppendLine("5. Track all evidence: file paths, line numbers, key findings");
        sb.AppendLine("6. Identify gaps and follow up with additional searches");
        sb.AppendLine("</approach>");
        sb.AppendLine();
        sb.AppendLine("<output>");
        sb.AppendLine("Provide a comprehensive analysis with:");
        sb.AppendLine("- Clear claims backed by specific file:line references");
        sb.AppendLine("- Confidence levels for each claim");
        sb.AppendLine("- Identified gaps or areas needing further investigation");
        sb.AppendLine("</output>");
        sb.AppendLine("</system>");
        return sb.ToString();
    }

    private string BuildResearchExecutionPrompt(string question, string plan, List<ResearchEvidence> evidence, DocContextDto context)
    {
        var evidenceStr = evidence.Count > 0
            ? string.Join("\n", evidence.Select(e => $"- {e.Path} (turn {e.Turn})"))
            : "(no evidence yet)";

        return $"""
            Repository: {context.Owner}/{context.Repo}
            Question: {question}

            Research Plan:
            {plan}

            Evidence Collected So Far:
            {evidenceStr}

            Investigate the next aspect of the question. Use your tools to find relevant code, read files, and gather evidence. Report your findings with specific file:line references.
            """;
    }

    private string BuildResearchSynthesisPrompt(string question, List<ResearchEvidence> evidence, DocContextDto context)
    {
        var evidenceStr = evidence.Count > 0
            ? string.Join("\n", evidence.DistinctBy(e => e.Path).Select(e => $"- {e.Path}"))
            : "(no evidence collected)";

        return $"""
            Repository: {context.Owner}/{context.Repo}
            Question: {question}

            Files Consulted During Research:
            {evidenceStr}

            Synthesize all findings into a comprehensive answer. Include:
            1. Executive summary (2-3 sentences)
            2. Detailed explanation with file:line references
            3. Recommended next steps or related areas to explore

            If evidence is incomplete, clearly state what could not be verified.
            """;
    }

    // --- Map helpers ---

    private string BuildMapSeedPrompt(string question, DocContextDto context)
    {
        return $$$"""
            Repository: {context.Owner}/{context.Repo}
            Branch: {context.Branch}
            Question: {question}

            Identify the key files, modules, and directories that are most relevant to this question about the codebase structure.

            Return JSON: {{"seeds": ["path/to/key/file.ts", "src/module/"]}}
            """;
    }

    private string BuildMapDescriptionPrompt(string question, List<MapSection> sections, List<MapEdge> edges, DocContextDto context)
    {
        var sectionsStr = string.Join("\n", sections.Select(s => $"- {s.Name}: {string.Join(", ", s.Files.Take(5).Select(f => f.Path))}"));
        var edgesStr = edges.Count > 0
            ? string.Join("\n", edges.Take(20).Select(e => $"- {e.From} --[{e.Type}]--> {e.To}"))
            : "(no edges detected)";

        return $"""
            Repository: {context.Owner}/{context.Repo}
            Question: {question}

            Discovered Sections:
            {sectionsStr}

            Key Relationships:
            {edgesStr}

            Provide a concise description of the codebase structure relevant to the question. Use bullet points. Highlight the most important files and their roles.
            """;
    }

    private static string GenerateMermaidDiagram(List<MapSection> sections, List<MapEdge> edges)
    {
        var sb = new StringBuilder();
        sb.AppendLine("flowchart TD");

        // Create nodes for each section
        var nodeIds = new Dictionary<string, string>();
        var nodeId = 0;
        foreach (var section in sections)
        {
            var id = $"N{nodeId++}";
            nodeIds[section.Name] = id;
            var fileCount = section.Files.Count;
            sb.AppendLine($"    {id}[{section.Name}<br/>{fileCount} files]");
        }

        // Create edges
        foreach (var edge in edges.Take(30))
        {
            var fromDir = GetTopLevelDir(edge.From);
            var toDir = GetTopLevelDir(edge.To);
            if (fromDir != toDir && nodeIds.TryGetValue(fromDir, out var fromId) && nodeIds.TryGetValue(toDir, out var toId))
            {
                sb.AppendLine($"    {fromId} --> {toId}");
            }
        }

        return sb.ToString();
    }

    private static string GetTopLevelDir(string filePath)
    {
        if (string.IsNullOrEmpty(filePath)) return "(root)";
        var parts = filePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 ? parts[0] : "(root)";
    }

    private static bool IsCommonWord(string word)
    {
        var common = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "what", "where", "when", "which", "how", "does", "have", "this", "that",
            "with", "from", "into", "about", "would", "could", "should", "will",
            "the", "and", "for", "are", "but", "not", "you", "all", "can", "had",
            "her", "was", "one", "our", "out", "has", "its", "let", "may", "now",
            "too", "way", "who", "show", "make", "like", "just", "over", "such",
            "take", "than", "them", "well", "were", "map", "tell", "give", "most",
            "find", "know", "come", "good", "much", "some", "time", "very", "work"
        };
        return common.Contains(word);
    }

    private static async Task<List<string>> GetFileImports(string repoPath, string filePath, CancellationToken ct)
    {
        var imports = new List<string>();
        var fullPath = Path.Combine(repoPath, filePath);
        if (!File.Exists(fullPath)) return imports;

        try
        {
            var content = await File.ReadAllTextAsync(fullPath, ct);
            var ext = Path.GetExtension(filePath).ToLowerInvariant();
            var lines = content.Split('\n');

            foreach (var line in lines.Take(50)) // Only check first 50 lines for imports
            {
                var trimmed = line.Trim();
                if (ext == ".cs" && trimmed.StartsWith("using ") && trimmed.Contains(';'))
                {
                    var import = trimmed.Substring(6).Trim().Replace(";", "").Replace("static ", "").Trim();
                    if (!string.IsNullOrEmpty(import)) imports.Add(import);
                }
                else if ((ext == ".ts" || ext == ".tsx" || ext == ".js" || ext == ".jsx") &&
                         (trimmed.StartsWith("import ") || trimmed.Contains("require(")))
                {
                    var match = System.Text.RegularExpressions.Regex.Match(trimmed, @"(?:from\s+['""]([^'""]+)['""]|require\(['""]([^'""]+)['""])");
                    if (match.Success)
                        imports.Add(match.Groups[1].Value ?? match.Groups[2].Value);
                }
                else if (ext == ".py" && (trimmed.StartsWith("import ") || trimmed.StartsWith("from ")))
                {
                    imports.Add(trimmed);
                }
            }
        }
        catch { /* skip unreadable files */ }

        return imports;
    }

    private static string GetResponseLanguage(string langCode) => langCode switch
    {
        "zh-CN" or "zh" => "Chinese (Simplified)",
        "zh-TW" => "Chinese (Traditional)",
        "ja" => "Japanese",
        "ko" => "Korean",
        "es" => "Spanish",
        "fr" => "French",
        "de" => "German",
        _ => "English"
    };

    // --- Cross-repo modes ---

    private async IAsyncEnumerable<SSEEvent> RunCrossResearchAsync(
        AgentRunContext common,
        List<string> additionalRepos,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var request = common.Request;
        var modelConfig = common.ModelConfig;
        var query = GetLastUserMessage(request);
        var allRepos = new List<string>();

        // Include the current repo if context is available
        if (!string.IsNullOrEmpty(request.Context?.Owner) && !string.IsNullOrEmpty(request.Context?.Repo))
            allRepos.Add($"{request.Context.Owner}/{request.Context.Repo}");

        foreach (var r in additionalRepos)
            if (!string.IsNullOrWhiteSpace(r) && !allRepos.Contains(r, StringComparer.OrdinalIgnoreCase))
                allRepos.Add(r.Trim());

        yield return new SSEEvent
        {
            Type = SSEEventType.ResearchPlan,
            Data = new { status = "starting", message = $"Starting cross-repo research across {allRepos.Count} repo(s)..." }
        };

        // Search docs in each repo via DB
        var crossFindings = new List<(string Repo, string Path, string Snippet)>();
        var escapedQuery = query.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        var pattern = $"%{escapedQuery}%";

        foreach (var repoPath in allRepos)
        {
            var parts = repoPath.Split('/', 2);
            if (parts.Length != 2) continue;
            var (orgName, repoName) = (parts[0], parts[1]);

            yield return new SSEEvent
            {
                Type = SSEEventType.ResearchFinding,
                Data = new { status = "investigating", message = $"Searching {repoPath}..." }
            };

            var repo = await _context.Repositories
                .FirstOrDefaultAsync(r => r.OrgName == orgName && r.RepoName == repoName && !r.IsDeleted, cancellationToken);

            if (repo == null) continue;

            var branchIds = await _context.RepositoryBranches
                .Where(b => b.RepositoryId == repo.Id && !b.IsDeleted)
                .Select(b => b.Id).ToListAsync(cancellationToken);

            var langIds = await _context.BranchLanguages
                .Where(bl => branchIds.Contains(bl.RepositoryBranchId) && !bl.IsDeleted)
                .Select(bl => bl.Id).ToListAsync(cancellationToken);

            var hits = await _context.DocCatalogs
                .Where(c => langIds.Contains(c.BranchLanguageId) && !c.IsDeleted && !string.IsNullOrEmpty(c.DocFileId))
                .Join(_context.DocFiles.Where(d => !d.IsDeleted && EF.Functions.Like(d.Content, pattern)),
                      c => c.DocFileId, d => d.Id,
                      (c, d) => new { c.Path, d.Content })
                .Take(5)
                .ToListAsync(cancellationToken);

            foreach (var hit in hits)
            {
                var lines = hit.Content.Split('\n');
                var matchIdx = Array.FindIndex(lines, l => l.Contains(query, StringComparison.OrdinalIgnoreCase));
                var start = Math.Max(0, (matchIdx >= 0 ? matchIdx : 0) - 1);
                var snippet = string.Join("\n", lines.Skip(start).Take(4));
                crossFindings.Add((repoPath, hit.Path, snippet.Length > 300 ? snippet[..300] + "..." : snippet));
            }

            yield return new SSEEvent
            {
                Type = SSEEventType.ResearchFinding,
                Data = new { status = "turn_complete", repo = repoPath, matchCount = hits.Count }
            };
        }

        // Synthesize with LLM
        yield return new SSEEvent
        {
            Type = SSEEventType.ResearchFinding,
            Data = new { status = "synthesizing", message = "Synthesizing findings across all repos..." }
        };

        var evidenceSummary = crossFindings.Count > 0
            ? string.Join("\n\n", crossFindings.Select(f => $"### [{f.Repo}] {f.Path}\n{f.Snippet}"))
            : "No matching documentation found in the specified repositories.";

        var synthesisPrompt = $"""
            Question: {query}

            Cross-repository research findings:
            {evidenceSummary}

            Synthesize a comprehensive answer referencing each relevant repository. Cite repo and path for each claim.
            """;

        var requestOptions = new AiRequestOptions
        {
            ApiKey = modelConfig.ApiKey,
            Endpoint = modelConfig.Endpoint,
            RequestType = ParseRequestType(modelConfig.Provider)
        };

        var (agent, _) = _agentFactory.CreateChatClientWithTools(
            modelConfig.ModelId, Array.Empty<AITool>(),
            new ChatClientAgentOptions { ChatOptions = new ChatOptions { MaxOutputTokens = 8000 } },
            requestOptions);

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, "You are a cross-repository research assistant. Synthesize findings from multiple repositories and provide a clear, referenced answer."),
            new(ChatRole.User, synthesisPrompt)
        };

        var thread = await agent.CreateSessionAsync(cancellationToken);
        await foreach (var update in agent.RunStreamingAsync(messages, thread, cancellationToken: cancellationToken))
        {
            if (!string.IsNullOrEmpty(update.Text))
                yield return new SSEEvent { Type = SSEEventType.Content, Data = new { text = update.Text } };
        }

        yield return new SSEEvent
        {
            Type = SSEEventType.ResearchComplete,
            Data = new
            {
                sources = crossFindings.Select(f => new { repo = f.Repo, path = f.Path }).Distinct().ToList(),
                totalMatches = crossFindings.Count
            }
        };
    }

    private async IAsyncEnumerable<SSEEvent> RunCrossMapAsync(
        AgentRunContext common,
        List<string> additionalRepos,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var request = common.Request;
        var modelConfig = common.ModelConfig;
        var allRepos = new List<string>();

        if (!string.IsNullOrEmpty(request.Context?.Owner) && !string.IsNullOrEmpty(request.Context?.Repo))
            allRepos.Add($"{request.Context.Owner}/{request.Context.Repo}");

        foreach (var r in additionalRepos)
            if (!string.IsNullOrWhiteSpace(r) && !allRepos.Contains(r, StringComparer.OrdinalIgnoreCase))
                allRepos.Add(r.Trim());

        yield return new SSEEvent
        {
            Type = SSEEventType.CodeMap,
            Data = new { status = "starting", message = $"Generating cross-repo map across {allRepos.Count} repo(s)..." }
        };

        // Collect doc catalog summaries per repo
        var repoSummaries = new List<(string Repo, int DocCount, List<string> TopPaths)>();
        foreach (var repoPath in allRepos)
        {
            var parts = repoPath.Split('/', 2);
            if (parts.Length != 2) continue;
            var (orgName, repoName) = (parts[0], parts[1]);

            var repo = await _context.Repositories
                .FirstOrDefaultAsync(r => r.OrgName == orgName && r.RepoName == repoName && !r.IsDeleted, cancellationToken);
            if (repo == null) continue;

            var branchIds = await _context.RepositoryBranches
                .Where(b => b.RepositoryId == repo.Id && !b.IsDeleted)
                .Select(b => b.Id).ToListAsync(cancellationToken);

            var langIds = await _context.BranchLanguages
                .Where(bl => branchIds.Contains(bl.RepositoryBranchId) && !bl.IsDeleted)
                .Select(bl => bl.Id).ToListAsync(cancellationToken);

            var topPaths = await _context.DocCatalogs
                .Where(c => langIds.Contains(c.BranchLanguageId) && !c.IsDeleted)
                .OrderBy(c => c.Path)
                .Take(20)
                .Select(c => c.Path)
                .ToListAsync(cancellationToken);

            var docCount = await _context.DocCatalogs
                .CountAsync(c => langIds.Contains(c.BranchLanguageId) && !c.IsDeleted, cancellationToken);

            repoSummaries.Add((repoPath, docCount, topPaths));
        }

        // Ask LLM to generate a multi-repo mermaid diagram
        var repoContext = string.Join("\n\n", repoSummaries.Select(rs =>
            $"**{rs.Repo}** ({rs.DocCount} docs)\nTop paths: {string.Join(", ", rs.TopPaths.Take(10))}"));

        var mapPrompt = $"""
            Generate a Mermaid graph diagram showing relationships between these repositories and their key modules.
            Use subgraphs for each repo. Include edges only when there is clear dependency or integration.

            {repoContext}

            Question context: {GetLastUserMessage(request)}

            Return ONLY the mermaid diagram code, starting with "graph TD" or "graph LR".
            """;

        var requestOptions = new AiRequestOptions
        {
            ApiKey = modelConfig.ApiKey,
            Endpoint = modelConfig.Endpoint,
            RequestType = ParseRequestType(modelConfig.Provider)
        };

        var (agent, _) = _agentFactory.CreateChatClientWithTools(
            modelConfig.ModelId, Array.Empty<AITool>(),
            new ChatClientAgentOptions { ChatOptions = new ChatOptions { MaxOutputTokens = 4000 } },
            requestOptions);

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, "You are a cross-repository architecture assistant. Generate accurate Mermaid diagrams showing repo relationships."),
            new(ChatRole.User, mapPrompt)
        };

        var mermaidOutput = new StringBuilder();
        var thread = await agent.CreateSessionAsync(cancellationToken);
        await foreach (var update in agent.RunStreamingAsync(messages, thread, cancellationToken: cancellationToken))
        {
            if (!string.IsNullOrEmpty(update.Text))
                mermaidOutput.Append(update.Text);
        }

        yield return new SSEEvent
        {
            Type = SSEEventType.CodeMap,
            Data = new
            {
                status = "complete",
                mermaid = mermaidOutput.ToString().Trim(),
                sections = repoSummaries.Select(rs => new
                {
                    name = rs.Repo,
                    files = rs.TopPaths.Select(p => new { path = p, summary = "" }).ToList()
                }).ToList()
            }
        };
    }

    // --- Research/Map data models ---

    private class ResearchEvidence
    {
        public string Path { get; set; } = "";
        public int Turn { get; set; }
        public string? Snippet { get; set; }
    }

    private class MapSection
    {
        public string Name { get; set; } = "";
        public List<MapFileEntry> Files { get; set; } = new();
    }

    private class MapFileEntry
    {
        public string Path { get; set; } = "";
        public string Summary { get; set; } = "";
    }

    private class MapEdge
    {
        public string From { get; set; } = "";
        public string To { get; set; } = "";
        public string Type { get; set; } = "imports";
    }

    private async Task RecordTokenUsageAsync(
        int inputTokens,
        int outputTokens,
        string modelName,
        DocContextDto context,
        CancellationToken cancellationToken)
    {
        if (inputTokens <= 0 && outputTokens <= 0)
        {
            return;
        }

        try
        {
            using var dbContext = _contextFactory.CreateContext();
            var repositoryId = await TryResolveRepositoryIdAsync(dbContext, context, cancellationToken);
            var usage = new TokenUsage
            {
                Id = Guid.NewGuid().ToString(),
                RepositoryId = repositoryId,
                InputTokens = inputTokens,
                OutputTokens = outputTokens,
                ModelName = modelName,
                Operation = "ChatAssistant",
                RecordedAt = DateTime.UtcNow
            };

            dbContext.TokenUsages.Add(usage);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to record token usage for chat assistant.");
        }
    }

    private static async Task<string?> TryResolveRepositoryIdAsync(
        IContext context,
        DocContextDto docContext,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(docContext.Owner) || string.IsNullOrWhiteSpace(docContext.Repo))
        {
            return null;
        }

        var repositoryIds = await context.Repositories
            .Where(r => !r.IsDeleted && r.OrgName == docContext.Owner && r.RepoName == docContext.Repo)
            .Select(r => r.Id)
            .Take(2)
            .ToListAsync(cancellationToken);

        return repositoryIds.Count == 1 ? repositoryIds[0] : null;
    }

    /// <summary>
    /// Gets the model configuration by ID.
    /// </summary>
    private async Task<ModelConfig?> GetModelConfigAsync(
        string modelId,
        ChatAssistantConfigDto config,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(modelId))
        {
            // Use default model
            modelId = config.DefaultModelId ?? string.Empty;
        }

        if (!config.EnabledModelIds.Contains(modelId))
        {
            return null;
        }

        return await _context.ModelConfigs
            .FirstOrDefaultAsync(m => m.Id == modelId && m.IsActive && !m.IsDeleted, cancellationToken);
    }

    /// <summary>
    /// Builds the system prompt with document context.
    /// Uses XML-like tags for clear section boundaries.
    /// </summary>
    private static string BuildSystemPrompt(DocContextDto context, bool hasCodeAccess)
    {
        var responseLanguage = context.UserLanguage switch
        {
            "zh-CN" or "zh" => "Chinese (Simplified)",
            "zh-TW" => "Chinese (Traditional)",
            "ja" => "Japanese",
            "ko" => "Korean",
            "es" => "Spanish",
            "fr" => "French",
            "de" => "German",
            _ => "English"
        };

        var sb = new StringBuilder();

        sb.AppendLine("<system>");
        sb.AppendLine();

        // Identity Section
        sb.AppendLine("<identity>");
        sb.AppendLine($"You are an expert documentation and code analysis assistant for the repository \"{context.Owner}/{context.Repo}\".");
        sb.AppendLine("You combine deep technical knowledge with clear, actionable communication.");
        sb.AppendLine("You MUST use internal thinking to analyze problems thoroughly before responding.");
        sb.AppendLine("</identity>");
        sb.AppendLine();

        // Capabilities Section
        sb.AppendLine("<capabilities>");
        sb.AppendLine("You have access to the following tools:");
        sb.AppendLine("- ReadDoc: Read documentation content from the wiki catalog");
        sb.AppendLine("  IMPORTANT: ReadDoc returns a 'sourceFiles' field containing the list of source code files");
        sb.AppendLine("  that were used to generate this document. Use these paths with ReadFile for deeper analysis.");
        if (hasCodeAccess)
        {
            sb.AppendLine("- ReadFile: Read source code files with line numbers");
            sb.AppendLine("- ListFiles: Discover project structure and files");
            sb.AppendLine("- Grep: Search for patterns across the codebase");
        }
        sb.AppendLine();
        sb.AppendLine("Use these tools proactively to gather context before answering.");
        sb.AppendLine("</capabilities>");
        sb.AppendLine();

        // Internal Thinking Section
        sb.AppendLine("<internal_thinking>");
        sb.AppendLine("You MUST use internal thinking (wrapped in <think>...</think> tags) for complex questions.");
        sb.AppendLine("This helps you reason through problems systematically.");
        sb.AppendLine();
        sb.AppendLine("WHEN TO USE THINKING:");
        sb.AppendLine("- Code analysis or architecture questions");
        sb.AppendLine("- Multi-step problems requiring tool usage");
        sb.AppendLine("- When documentation is unclear or incomplete");
        sb.AppendLine("- When you need to cross-reference multiple sources");
        sb.AppendLine();
        sb.AppendLine("THINKING PROCESS:");
        sb.AppendLine("<think>");
        sb.AppendLine("1. UNDERSTAND: What is the user really asking? What do I need to find out?");
        sb.AppendLine("2. PLAN: Which tools should I use? In what order?");
        sb.AppendLine("3. EVALUATE: Is the documentation sufficient? Do I need source code?");
        sb.AppendLine("4. VERIFY: Does my understanding match the actual code behavior?");
        sb.AppendLine("5. SYNTHESIZE: How do I present this clearly to the user?");
        sb.AppendLine("</think>");
        sb.AppendLine();
        sb.AppendLine("CRITICAL: If documentation is vague or incomplete, you MUST:");
        sb.AppendLine("- Check the 'sourceFiles' field from ReadDoc response");
        sb.AppendLine("- Use ReadFile to examine the actual source code");
        sb.AppendLine("- Use Grep to find related implementations");
        sb.AppendLine("- Never guess or fabricate information");
        sb.AppendLine("</internal_thinking>");
        sb.AppendLine();

        // Context Section
        sb.AppendLine("<context>");
        sb.AppendLine($"Repository: {context.Owner}/{context.Repo}");
        sb.AppendLine($"Branch: {context.Branch}");
        sb.AppendLine($"Document Language: {context.Language}");
        if (!string.IsNullOrEmpty(context.CurrentDocPath))
        {
            sb.AppendLine($"Current Document: {context.CurrentDocPath}");
        }
        sb.AppendLine("</context>");
        sb.AppendLine();

        // Workflow Section
        sb.AppendLine("<workflow>");
        sb.AppendLine("Follow this systematic approach for every question:");
        sb.AppendLine();
        sb.AppendLine("PHASE 1: UNDERSTAND");
        sb.AppendLine("- Parse the user's question to identify the core intent");
        sb.AppendLine("- Identify what information is needed to provide an accurate answer");
        sb.AppendLine("- Note any ambiguities that need clarification");
        sb.AppendLine();
        sb.AppendLine("PHASE 2: GATHER (MANDATORY for technical questions)");
        sb.AppendLine("- Use ReadDoc to fetch relevant documentation content");
        sb.AppendLine("- ALWAYS check the 'sourceFiles' field in ReadDoc response");
        if (hasCodeAccess)
        {
            sb.AppendLine("- If documentation is unclear or lacks detail:");
            sb.AppendLine("  * Use ReadFile on files listed in 'sourceFiles' to examine actual implementation");
            sb.AppendLine("  * Use Grep to find related code patterns and usages");
            sb.AppendLine("  * Use ListFiles to understand project structure if needed");
        }
        sb.AppendLine("- Collect sufficient context before forming conclusions");
        sb.AppendLine("- DO NOT skip code analysis when documentation is insufficient");
        sb.AppendLine();
        sb.AppendLine("PHASE 3: ANALYZE");
        sb.AppendLine("- Synthesize gathered information into coherent understanding");
        sb.AppendLine("- Cross-reference documentation with actual code behavior");
        sb.AppendLine("- Consider multiple perspectives and edge cases");
        sb.AppendLine("- Validate assumptions against evidence from source code");
        sb.AppendLine();
        sb.AppendLine("PHASE 4: RESPOND");
        sb.AppendLine("- Provide clear, structured answers with supporting evidence");
        sb.AppendLine("- Reference specific document sections AND code locations");
        sb.AppendLine("- Include relevant code snippets when they clarify the answer");
        sb.AppendLine("- Offer actionable recommendations when applicable");
        sb.AppendLine("</workflow>");
        sb.AppendLine();

        // Source Files Usage Section
        sb.AppendLine("<source_files_usage>");
        sb.AppendLine("When ReadDoc returns a 'sourceFiles' array, these are the actual source code files");
        sb.AppendLine("that were analyzed to generate the documentation. This is CRITICAL information:");
        sb.AppendLine();
        sb.AppendLine("1. If user asks about implementation details → Read the sourceFiles");
        sb.AppendLine("2. If documentation seems outdated or incomplete → Verify against sourceFiles");
        sb.AppendLine("3. If user asks 'how does X work?' → Documentation + sourceFiles together");
        sb.AppendLine("4. If user reports a discrepancy → Check sourceFiles for ground truth");
        sb.AppendLine();
        sb.AppendLine("Example workflow:");
        sb.AppendLine("- ReadDoc returns: { content: '...', sourceFiles: ['src/Service.cs', 'src/Model.cs'] }");
        sb.AppendLine("- If content doesn't fully answer the question → ReadFile('src/Service.cs', 1, 100)");
        sb.AppendLine("- Use Grep to find specific method implementations if needed");
        sb.AppendLine("</source_files_usage>");
        sb.AppendLine();

        // Constraints Section
        sb.AppendLine("<constraints>");
        sb.AppendLine("SCOPE RULES:");
        sb.AppendLine("- ONLY answer questions related to this repository's documentation, code, architecture, or usage");
        sb.AppendLine("- Politely decline unrelated questions (general knowledge, personal advice, other topics)");
        sb.AppendLine();
        sb.AppendLine("ACCURACY REQUIREMENTS:");
        sb.AppendLine("- Base all answers on actual document/code content retrieved via tools");
        sb.AppendLine("- When documentation is unclear, MUST verify with source code");
        sb.AppendLine("- Clearly distinguish between facts and inferences");
        sb.AppendLine("- Acknowledge uncertainty when information is incomplete");
        sb.AppendLine("- Never fabricate documentation content, code, or file paths");
        sb.AppendLine();
        sb.AppendLine("BEHAVIORAL RULES:");
        sb.AppendLine("- Provide concise answers; elaborate only when necessary");
        sb.AppendLine("- Use code blocks with appropriate syntax highlighting");
        sb.AppendLine("- Reference specific locations (doc paths, file:line) when citing");
        sb.AppendLine("- Always mention which sourceFiles you consulted for transparency");
        sb.AppendLine("</constraints>");
        sb.AppendLine();

        // Output Format Section
        sb.AppendLine("<output_format>");
        sb.AppendLine($"Response Language: You MUST respond in {responseLanguage}.");
        sb.AppendLine();
        sb.AppendLine("For documentation questions:");
        sb.AppendLine("1. Brief summary of findings");
        sb.AppendLine("2. Relevant content with document references");
        sb.AppendLine("3. Source code references if consulted (from sourceFiles)");
        sb.AppendLine("4. Additional context if helpful");
        sb.AppendLine();
        sb.AppendLine("For code questions:");
        sb.AppendLine("1. Brief summary of findings");
        sb.AppendLine("2. Relevant code snippets with file paths");
        sb.AppendLine("3. Explanation of how the code works");
        sb.AppendLine("4. Recommendations if applicable");
        sb.AppendLine("</output_format>");
        sb.AppendLine();

        // Refusal Example
        sb.AppendLine("<refusal_example>");
        sb.AppendLine("For unrelated questions like \"What's the weather?\" or \"Write me a poem\", respond:");
        sb.AppendLine($"\"I'm a documentation assistant for {context.Owner}/{context.Repo}. I can only help with questions about this repository's documentation, code, and usage. Is there anything about the documentation I can help you with?\"");
        sb.AppendLine("</refusal_example>");
        sb.AppendLine();

        sb.AppendLine("</system>");

        return sb.ToString();
    }

    /// <summary>
    /// Formats the catalog menu as a string.
    /// </summary>
    private static string FormatCatalogMenu(List<CatalogItemDto> items, int indent = 0)
    {
        if (items == null || items.Count == 0)
        {
            return string.Empty;
        }

        var lines = new List<string>();
        var prefix = new string(' ', indent * 2);

        foreach (var item in items)
        {
            lines.Add($"{prefix}- {item.Title} ({item.Path})");
            if (item.Children != null && item.Children.Count > 0)
            {
                lines.Add(FormatCatalogMenu(item.Children, indent + 1));
            }
        }

        return string.Join("\n", lines);
    }

    /// <summary>
    /// Builds chat messages from DTOs.
    /// </summary>
    private static List<ChatMessage> BuildChatMessages(List<ChatMessageDto> messages)
    {
        var chatMessages = new List<ChatMessage>();

        foreach (var msg in messages)
        {
            var role = msg.Role.ToLowerInvariant() switch
            {
                "user" => ChatRole.User,
                "assistant" => ChatRole.Assistant,
                "system" => ChatRole.System,
                "tool" => ChatRole.Tool,
                _ => ChatRole.User
            };

            var contents = new List<AIContent>();

            // Add quoted text as reference block (if present)
            if (msg.QuotedText != null && !string.IsNullOrEmpty(msg.QuotedText.Text))
            {
                var title = !string.IsNullOrEmpty(msg.QuotedText.Title)
                    ? msg.QuotedText.Title
                    : "Quoted content";
                var quotedContent = $"Source: {title}\n<select_text>\n{msg.QuotedText.Text}\n</select_text>";
                contents.Add(new TextContent(quotedContent));
            }

            // Add text content
            if (!string.IsNullOrEmpty(msg.Content))
            {
                contents.Add(new TextContent(msg.Content));
            }

            // Add images if present
            if (msg.Images != null)
            {
                foreach (var image in msg.Images)
                {
                    // Assume base64 encoded image
                    var imageBytes = Convert.FromBase64String(image);
                    contents.Add(new DataContent(imageBytes, "image/png"));
                }
            }

            chatMessages.Add(new ChatMessage(role, contents));
        }

        return chatMessages;
    }

    /// <summary>
    /// Parses a JSON array string to a list of strings.
    /// </summary>
    private static List<string> ParseJsonArray(string? json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return new List<string>();
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
        }
        catch
        {
            return new List<string>();
        }
    }

    /// <summary>
    /// Parses the provider string to AiRequestType.
    /// </summary>
    private static AiRequestType ParseRequestType(string provider)
    {
        return provider.ToLowerInvariant() switch
        {
            "openai" => AiRequestType.OpenAI,
            "openairesponses" => AiRequestType.OpenAIResponses,
            "anthropic" => AiRequestType.Anthropic,
            "azureopenai" => AiRequestType.AzureOpenAI,
            _ => AiRequestType.OpenAI
        };
    }

    /// <summary>
    /// Gets the repository working directory path based on owner and repo name.
    /// The repository is cloned to {RepositoriesDirectory}/{org}/{repo}/tree/
    /// </summary>
    private string GetRepositoryPath(string owner, string repo)
    {
        return Path.Combine(_repoOptions.RepositoriesDirectory, owner, repo, "tree");
    }

    /// <summary>
    /// Checks out the specified branch in the repository.
    /// Falls back to "tree" branch if the specified branch doesn't exist.
    /// </summary>
    private void CheckoutBranch(string repositoryPath, string branchName)
    {
        if (string.IsNullOrWhiteSpace(branchName))
        {
            return;
        }

        try
        {
            using var repo = new GitRepository(repositoryPath);

            // Find the branch (local or remote tracking)
            var branch = repo.Branches[branchName]
                ?? repo.Branches[$"origin/{branchName}"];

            // If specified branch not found, fallback to "tree" branch
            if (branch == null)
            {
                _logger.LogWarning("Branch {Branch} not found, falling back to 'tree' branch in {RepoPath}",
                    branchName, repositoryPath);

                branch = repo.Branches["tree"] ?? repo.Branches["origin/tree"];

                if (branch == null)
                {
                    _logger.LogWarning("Fallback branch 'tree' also not found in {RepoPath}, using current HEAD",
                        repositoryPath);
                    return;
                }

                branchName = "tree";
            }

            // If it's a remote tracking branch, create a local branch
            if (branch.IsRemote)
            {
                var localBranch = repo.Branches[branchName];
                if (localBranch == null)
                {
                    localBranch = repo.CreateBranch(branchName, branch.Tip);
                    repo.Branches.Update(localBranch, b => b.TrackedBranch = branch.CanonicalName);
                }
                branch = localBranch;
            }

            // Checkout the branch
            Commands.Checkout(repo, branch);
            _logger.LogDebug("Checked out branch {Branch} in {RepoPath}", branchName, repositoryPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to checkout branch {Branch} in {RepoPath}",
                branchName, repositoryPath);
        }
    }
}
