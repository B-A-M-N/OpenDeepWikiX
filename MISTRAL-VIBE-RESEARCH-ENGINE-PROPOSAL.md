# Mistral Vibe as a Multi-Repo Deep Research Engine

> **Proposed by:** OWL
> **Date:** 2026-05-01
> **Status:** Feasibility Assessment & Implementation Proposal
> **Mistral Vibe Version Analyzed:** 2.7.6 (Apache 2.0)
> **Source Location:** `/home/bamn/mistral-vibe`

---

## Table of Contents

1. [Executive Summary](#1-executive-summary)
2. [What Mistral Vibe Is](#2-what-mistral-vibe-is)
3. [Architecture Overview](#3-architecture-overview)
   - 3.1 [Solution Layout](#31-solution-layout)
   - 3.2 [Agent Loop](#32-agent-loop)
   - 3.3 [Tool System](#33-tool-system)
   - 3.4 [LLM Backend Layer](#34-llm-backend-layer)
   - 3.5 [MCP (Model Context Protocol)](#35-mcp-model-context-protocol)
   - 3.6 [Skills System](#36-skills-system)
   - 3.7 [Subagent / Task Delegation](#37-subagent--task-delegation)
   - 3.8 [Middleware Pipeline](#38-middleware-pipeline)
   - 3.9 [Configuration](#39-configuration)
   - 3.10 [Programmatic Mode](#310-programmatic-mode)
4. [The Gap: What Exists vs. What We Need](#4-the-gap-what-exists-vs-what-we-need)
   - 4.1 [Current State: Per-Repo Deep Research](#41-current-state-per-repo-deep-research)
   - 4.2 [Current State: Cross-Repo Tools](#42-current-state-cross-repo-tools)
   - 4.3 [The Gap](#43-the-gap)
   - 4.4 [What True Multi-Repo Deep Research Requires](#44-what-true-multi-repo-deep-research-requires)
5. [Feasibility Assessment](#5-feasibility-assessment)
   - 5.1 [What Vibe Already Provides (Building Blocks)](#51-what-vibe-already-provides-building-blocks)
   - 5.2 [Where Vibe Falls Short (Gaps)](#52-where-vibe-falls-short-gaps)
   - 5.3 [Feasibility Verdict](#53-feasibility-verdict)
6. [Implementation Approaches](#6-implementation-approaches)
   - 6.1 [Approach A: Tool-Only Integration (Lowest Effort)](#61-approach-a-tool-only-integration-lowest-effort)
   - 6.2 [Approach B: Custom Tool Inside Vibe (Medium Effort)](#62-approach-b-custom-tool-inside-vibe-medium-effort)
   - 6.3 [Approach C: Embed the AgentLoop Directly (Most Control, Recommended)](#63-approach-c-embed-the-agentloop-directly-most-control-recommended)
7. [Recommended Implementation Plan](#7-recommended-implementation-plan)
   - 7.1 [Phase 1 — Foundation (1–2 days)](#71-phase-1--foundation-12-days)
   - 7.2 [Phase 2 — Multi-Repo Orchestration (2–3 days)](#72-phase-2--multi-repo-orchestration-23-days)
   - 7.3 [Phase 3 — Citation & Output Formatting (1–2 days)](#73-phase-3--citation--output-formatting-12-days)
   - 7.4 [Phase 4 — Integration with OpenDeepWiki (2–3 days)](#74-phase-4--integration-with-opendeepwiki-23-days)
   - 7.5 [Estimated Total](#75-estimated-total)
8. [Risks & Mitigations](#8-risks--mitigations)
9. [Open Questions for Stakeholders](#9-open-questions-for-stakeholders)

---

## 1. Executive Summary

Mistral Vibe is an open-source CLI coding agent (Apache 2.0, Python 3.12+, v2.7.6) developed by Mistral AI. It provides a conversational agent loop with tool execution, subagent delegation, MCP server support, and — critically — a **programmatic mode** that allows it to be driven as a Python library from external code.

**Feasibility Rating: 7/10.** Vibe's core agent loop, the `Task` subagent system, concurrent tool execution, and `run_programmatic()` API give us ~70% of the infrastructure needed for deep multi-repo research. The remaining 30% — working directory management across repos, meta-synthesis orchestration, and structured citation output — requires a thin Python orchestration layer and custom system prompts.

**Recommended approach:** Embed Vibe's `AgentLoop` and `run_programmatic()` directly in a Python orchestrator that handles per-repo research in parallel, collects structured results, and runs a meta-synthesis pass. Wrap the final product as an MCP server that OpenDeepWiki's C# backend can consume.

**Estimated implementation time:** 6–10 days for a working prototype.

---

## 2. What Mistral Vibe Is

Mistral Vibe (`github.com/mistralai/mistral-vibe`) is a terminal-based coding assistant — similar in class to Claude Code, Codex CLI, or continuedev/continue. It provides:

- An **interactive TUI chat** for conversational code exploration and modification
- A **programmatic mode** (`run_programmatic()`) for non-interactive scripting
- A **tool system** for file reading/writing, shell commands, grep, web fetching, and delegation to subagents
- **MCP client support** for connecting to external tool servers (stdio, HTTP, streamable-http)
- **Skills system** following the Agent Skills specification for extensible behaviors
- A **multi-provider LLM backend** supporting Mistral (native), Anthropic (native), Generic OpenAI-compatible APIs, and Google Vertex AI (Anthropic models)

Key project metadata:

| Field | Value |
|---|---|
| **License** | Apache 2.0 |
| **Version** | 2.7.6 |
| **Python** | 3.12+ |
| **Package Manager** | uv |
| **Source** | `/home/bamn/mistral-vibe` |
| **Entry Points** | `vibe` (CLI), `vibe-acp` (ACP server) |
| **Dependencies** | pydantic, httpx, rich, textual, mcp, mistralai, gitpython, tree-sitter, opentelemetry |
| **Core Package** | `vibe/` (~5,000 LOC) |

---

## 3. Architecture Overview

### 3.1 Solution Layout

```
mistral-vibe/
├── vibe/                          # Core Python package
│   ├── acp/                       # Agent Client Protocol server
│   │   ├── acp_agent_loop.py      # ACP-specific agent loop adapter
│   │   ├── entrypoint.py          # vibe-acp entry point
│   │   └── tools/                 # ACP-specific tools (session_update, bash, read_file, etc.)
│   ├── cli/                       # CLI/TUI entry point
│   │   └── entrypoint.py          # vibe entry point
│   └── core/                      # Main engine
│       ├── agent_loop.py          # AgentLoop — the central turn-based agent (1,462 LOC)
│       ├── programmatic.py        # Non-interactive API: run_programmatic()
│       ├── system_prompt.py       # System prompt builder (skills, tools, git status, AGENTS.md)
│       ├── middleware.py          # Auto-compact, context warnings, turn/price limits
│       ├── types.py               # Core types: LLMMessage, ToolCall, Events
│       ├── config/                # VibeConfig — TOML-based configuration (914 LOC)
│       ├── agents/                # Agent profiles (default, plan, explore, auto-approve, etc.)
│       ├── skills/                # Skill discovery and management
│       ├── tools/
│       │   ├── base.py            # BaseTool[Args, Result, Config, State] abstract class
│       │   ├── manager.py         # ToolManager — discovery, registration, permissions
│       │   ├── builtins/          # 13 built-in tools
│       │   │   ├── bash.py        # Shell command execution
│       │   │   ├── read_file.py   # File reading
│       │   │   ├── write_file.py  # File writing
│       │   │   ├── grep.py        # Code search (ripgrep)
│       │   │   ├── search_replace.py  # Find-and-replace in files
│       │   │   ├── task.py        # Subagent delegation (KEY FILE)
│       │   │   ├── todo.py         # Task list management
│       │   │   ├── ask_user_question.py  # Interactive user prompts
│       │   │   ├── skill.py        # Skill loading tool
│       │   │   ├── webfetch.py     # URL fetching with HTML-to-markdown
│       │   │   ├── websearch.py    # Web search
│       │   │   └── exit_plan_mode.py  # Agent switching
│       │   └── mcp/              # MCP client (stdio + HTTP transports)
│       └── llm/
│           ├── backend/
│           │   ├── base.py       # APIAdapter protocol, PreparedRequest
│           │   ├── mistral.py    # Mistral native SDK backend
│           │   ├── anthropic.py  # Anthropic native backend
│           │   ├── generic.py    # OpenAI-compatible backend
│           │   ├── vertex.py     # Google Vertex AI (Anthropic models)
│           │   └── factory.py    # BACKEND_FACTORY registry
│           ├── format.py         # Tool call formatting/parsing
│           └── types.py           # LLMChunk, LLMMessage, LLMUsage
├── pyproject.toml                 # Dependencies, build config, linting rules
└── tests/                         # pytest suite
```

### 3.2 Agent Loop

The `AgentLoop` class (`vibe/core/agent_loop.py`, 1,462 LOC) is the heart of Vibe. It implements a turn-based async generator loop:

```
User Message
    → System Prompt (tools, skills, git status, AGENTS.md)
    → LLM Call (streaming or non-streaming)
    → Parse tool calls from LLM response
    → Approve tool executions (permission system)
    → Execute tool calls concurrently (asyncio.Queue)
    → Feed tool results back to LLM
    → Repeat until LLM returns no tool calls
```

Key properties:
- **Stateful conversation**: All messages stored in `MessageList` with observer pattern
- **Event-driven**: Async events (`AssistantEvent`, `ToolCallEvent`, `ToolResultEvent`, etc.) for streaming
- **Middleware pipeline**: Auto-compact, context warnings, turn/price limits, read-only agent guards
- **Session management**: Checkpoints, rewind, compaction, session logging

### 3.3 Tool System

Tools are defined as Python classes inheriting from `BaseTool[Args, Result, Config, State]`:

```python
class MyTool(BaseTool[MyArgs, MyResult, MyToolConfig, BaseToolState]):
    description: ClassVar[str] = "Does something useful"

    async def run(self, args: MyArgs, ctx: InvokeContext) -> AsyncGenerator[ToolStreamEvent | MyResult]:
        # Tool implementation
        yield MyResult(...)
```

Features:
- **Pydantic args/results**: Automatic schema generation for LLM tool use
- **Permission system**: ALWAYS, NEVER, ASK per-tool with per-URL-pattern and per-session rules
- **InvokeContext**: Provides tool_call_id, approval_callback, agent_manager, user_input_callback, session_dir, etc.
- **Discovery**: Tools discovered from file system paths (default dir, project dirs, user dirs)
- **Custom tools**: Drop a `.py` file with a `BaseTool` subclass in a tool path directory

### 3.4 LLM Backend Layer

Vibe uses an adapter pattern for LLM providers:

| Backend | Class | Protocol |
|---|---|---|
| **Mistral** | `MistralBackend` | Native `mistralai` SDK |
| **Anthropic** | `AnthropicAdapter` | Native Anthropic API |
| **Generic** | `OpenAIAdapter` | OpenAI-compatible (works with Ollama, etc.) |
| **Vertex** | Vertex + AnthropicAdapter | Google Vertex AI (Anthropic models) |

New backends can be added by implementing the `APIAdapter` protocol. The `BACKEND_FACTORY` dictionary maps `Backend` enum values to backend classes.

Models, providers, and pricing are configured in `config.toml`:

```toml
[[providers]]
name = "my-provider"
api_base = "https://api.example.com/v1"
api_key_env_var = "MY_API_KEY"
backend = "generic"

[[models]]
name = "my-model"
provider = "my-provider"
temperature = 0.2
```

### 3.5 MCP (Model Context Protocol)

Vibe has full MCP client support:

- **Transports**: stdio, HTTP, streamable-http
- **Tool discovery**: Automatic — MCP server tools become `RemoteTool` proxy classes
- **Tool naming**: `{server_name}_{tool_name}`
- **Caching**: `MCPRegistry` caches discovered tools by server config hash, survives agent switches
- **Sampling**: MCP sampling handler for LLM requests from MCP servers

Configuration in `config.toml`:

```toml
[[mcp_servers]]
name = "my-server"
transport = "stdio"
command = "npx"
args = ["-y", "my-mcp-server"]
```

### 3.6 Skills System

Skills follow the [Agent Skills specification](https://agentskills.io/specification):

- **Format**: Markdown files with YAML frontmatter containing `name`, `description`, `user-invocable`, `allowed-tools`
- **Discovery**: Project-local (`.vibe/skills/`, `.agents/skills/`), global (`~/.vibe/skills/`), custom paths
- **Slash commands**: Skills with `user-invocable: true` add custom slash commands to the TUI
- **Management**: Enable/disable via patterns (glob or regex) in config

### 3.7 Subagent / Task Delegation

The `Task` tool (`vibe/core/tools/builtins/task.py`, 180 LOC) is critical for multi-repo research. It:

1. Accepts a `task` string and an `agent` name (default: "explore")
2. Validates the agent is a `SUBAGENT` type (security constraint)
3. Creates a child `AgentLoop` instance with the specified agent profile
4. Runs the child agent with `subagent_loop.act(args.task)`
5. Streams `ToolStreamEvent` for each tool result back to the parent
6. Collects the accumulated response from `AssistantEvent`s
7. Returns a `TaskResult(response, turns_used, completed)`

Key insight: The subagent runs **in-memory** within the same process — no subprocess spawning, no IPC overhead.

### 3.8 Middleware Pipeline

The `MiddlewarePipeline` provides hooks that run before each LLM turn:

- **AutoCompactMiddleware**: Summarizes conversation history when context exceeds threshold
- **ContextWarningMiddleware**: Warns when context usage exceeds a ratio
- **PriceLimitMiddleware**: Stops if cost exceeds `max_price`
- **TurnLimitMiddleware**: Stops if turns exceed `max_turns`
- **ReadOnlyAgentMiddleware**: Enforces read-only behavior for "plan" and "chat" agents
- **Custom middleware**: Loadable from Python module paths in config

The compaction system is particularly important for multi-repo research — it keeps conversations manageable when dealing with large codebases.

### 3.9 Configuration

`VibeConfig` (`vibe/core/config/_settings.py`, 914 LOC) uses Pydantic v2 with TOML sources:

```toml
# ~/.vibe/config.toml or ./.vibe/config.toml
active_model = "my-model"
auto_approve = false
context_warnings = true
max_turns = 50
max_price = 5.0

[models.my-model]
name = "claude-sonnet-4-6"
provider = "anthropic"

[[mcp_servers]]
name = "repo-tools"
transport = "stdio"
command = "python"
args = ["-m", "mcp_repo_tools"]

[tools.bash]
permission = "always"

[[tools]]
disabled = ["exit_plan_mode"]
```

### 3.10 Programmatic Mode

`run_programmatic()` (`vibe/core/programmatic.py`) is the non-interactive API:

```python
from vibe.core.programmatic import run_programmatic
from vibe.core.config import VibeConfig

config = VibeConfig.load()
result = run_programmatic(
    config,
    prompt="Analyze the authentication flow in this codebase",
    max_turns=30,
    max_price=5.0,
    agent_name="auto-approve",
)
```

Features:
- **Output formats**: TEXT, JSON, STREAMING
- **Previous messages**: Can load conversation history for continuation
- **Defaults to `auto-approve`** agent (non-interactive, so all tools auto-approved)
- **Synchronous wrapper** around async agent loop via `asyncio.run()` — but the loop itself is fully async internally

---

## 4. The Gap: What Exists vs. What We Need

### 4.1 Current State: Per-Repo Deep Research

OpenDeepWiki's existing `SearchDoc` in `McpRepositoryTools` provides single-repo deep research:

1. Searches documentation in a single repo via SQL LIKE across doc content + titles
2. Passes matching snippets + GitTools (file read, directory listing, grep) to an AgentFactory-created LLM
3. The LLM synthesizes a structured answer with citations referencing specific doc paths
4. **This works well** — the agent is grounded in the repo's actual code/docs

### 4.2 Current State: Cross-Repo Tools

`McpCrossRepoTools` (recently built) provides cross-repo retrieval:

1. `SearchAcrossRepos` — SQL LIKE search across all repos, returns grouped snippets
2. `CompareRepos` — diffs doc catalog structure between two repos
3. `FindSharedPatterns` — finds common doc paths/titles across repos
4. `GetOrganizationSummary` — inventory of all repos, doc counts, statuses

### 4.3 The Gap

The cross-repo tools are **retrieval-only** — they return raw snippets, not synthesized answers. They do not:

1. **Pass context to an LLM for synthesis** — unlike `SearchDoc` which calls `BuildSearchSummaryAsync` to generate an AI-cited answer
2. **Perform true multi-repo deep research** — where the agent reads actual source code from multiple repos, cross-references them, and produces a grounded report
3. **Support citation across repos** — with per-source attribution like "according to `repo1/path/foo.md` lines 12–15 and `repo2/path/bar.md` lines 30–35"
4. **Allow the user to specify which repos to research** — `SearchAcrossRepos` just grabs the top N repos by view count

### 4.4 What True Multi-Repo Deep Research Requires

A tool like:

```
DeepResearchAcrossRepos(
    repos: ["org/service-a", "org/service-b", "org/shared-lib"],
    question: "How do these services handle authentication? Compare their approaches and identify inconsistencies.",
    depth: "deep" | "overview"
)
```

That would:

1. For each specified repo, run the existing deep search (doc search + GitTool-augmented LLM synthesis) **in parallel**
2. Collect per-repo reports with repo-scoped citations
3. Feed all reports + the original question into a meta-agent that:
   - Cross-references findings across repos
   - Identifies agreements, contradictions, and gaps
   - Produces a unified answer with citations grounded in each source repo
4. Return a structured response with:
   - Unified answer
   - Per-repo findings appendix
   - Citation links back to specific files/lines in each repo

---

## 5. Feasibility Assessment

### 5.1 What Vibe Already Provides (Building Blocks)

| Capability | Vibe Component | Relevance |
|---|---|---|
| **Subagent delegation** | `Task` tool | Spawns child `AgentLoop` instances for parallel per-repo research |
| **Concurrent tool execution** | `_run_tools_concurrently()` | Parallelizes tool calls within a single turn using asyncio |
| **Agent profiles** | `AgentProfile` system | Custom profiles with different prompts, models, tool permissions |
| **MCP support** | `MCPRegistry`, `RemoteTool` | Connect to existing OpenDeepWiki MCP tools (GitTools, doc search) |
| **Programmatic mode** | `run_programmatic()` | Clean Python API for orchestration from external code |
| **System prompt customization** | `system_prompt_id` + `~/.vibe/prompts/` | Define meta-researcher instructions |
| **Skills system** | `SkillManager` + SKILL.md | Package domain-specific research instructions |
| **Auto-compaction** | `AutoCompactMiddleware` | Handles long conversations from large-codebase research |
| **Multi-provider LLM** | Backend adapter pattern | Use any model (Mistral, Anthropic, OpenAI-compatible, etc.) |
| **Programmatic API** | `run_programmatic()` | Drive from C# via subprocess or Python embedding |
| **Session continuation** | `--continue` / `--resume` | Resume long-running research sessions |

### 5.2 Where Vibe Falls Short (Gaps)

| Gap | Severity | Description |
|---|---|---|
| **No native multi-repo workspace concept** | Medium | Vibe operates on a single `cwd`. Each subagent inherits the same working directory unless explicitly changed. |
| **No built-in meta-synthesis** | Medium | `Task` collects results but has no "synthesize across subagent outputs" capability. Must be done via prompt engineering or custom orchestration. |
| **Subagents share default tools** | Low | Per-repo GitTools (different repo paths) would require custom tool logic that accepts `repo_path` parameters. |
| **No built-in citation mechanism** | Medium | No "cite your sources" format. Must be instructed via system prompt and output format. |
| **No REST API / daemon mode** | Medium | Vibe is CLI-only. Must invoke via subprocess or Python embedding. |
| **Captures stdout in programmatic mode** | Low | Tool output goes to stdout; structured output via `--output json`. |
| **Synchronous `run_programmatic()` outer shell** | Low | Uses `asyncio.run()` internally, so parallel per-repo calls need `asyncio.to_thread()` or restructuring. |

### 5.3 Feasibility Verdict

**Rating: 7/10 feasibility.** The core agent loop, subagent spawning, concurrent execution, and programmatic mode give us ~70% of what's needed. The remaining 30% — working directory management across repos, meta-synthesis orchestration, and structured citation output — requires a thin Python orchestration layer and custom system prompts.

**This is absolutely buildable.** Not theoretical — the components exist and the gaps are bridgeable with days of work, not months.

---

## 6. Implementation Approaches

### 6.1 Approach A: Tool-Only Integration (Lowest Effort)

Write a custom MCP server (`mcp-deep-research`) that exposes a single tool:

```
DeepResearchAcrossRepos(repos: list[str], question: str, depth: str) -> ResearchReport
```

The tool implementation:
1. For each repo, spawns a Vibe `AgentLoop` (or calls `run_programmatic()`) with the working directory set to that repo
2. Collects per-repo structured responses
3. Feeds all responses into a final synthesis call
4. Returns unified answer with citations

**Pros:**
- Minimal changes to Vibe — purely an external tool
- Any MCP client can call it
- Can be written in any language

**Cons:**
- External orchestration layer adds process overhead
- Must manage working directories outside Vibe's model

### 6.2 Approach B: Custom Tool Inside Vibe (Medium Effort)

Write a custom Vibe tool (`deep_research.py`) that:
1. Accepts `repos`, `question`, `depth` parameters
2. Encodes instructions in its description that prompt the LLM to use `Task` for each repo
3. The LLM orchestrates its own multi-repo research via the `Task` tool
4. Collects all subagent results in conversation history
5. Performs in-context synthesis

Register by dropping the `.py` file in Vibe's tool paths.

**Pros:**
- Uses Vibe's existing subagent infrastructure directly
- No external processes
- LLM handles orchestration (flexible)

**Cons:**
- Tool-to-task orchestration is indirect (relies on LLM following instructions)
- Less deterministic control over parallel execution
- Fixed to a single Vibe instance's toolset

### 6.3 Approach C: Embed the AgentLoop Directly (Most Control, Recommended)

Import Vibe's Python classes directly in an orchestration script:

```python
from vibe.core.programmatic import run_programmatic
from vibe.core.config import VibeConfig
import asyncio
import concurrent.futures

async def deep_research_across_repos(repos: list[str], question: str, config: VibeConfig):
    # Phase 1: Per-repo research (parallel via thread pool)
    loop = asyncio.get_event_loop()
    with concurrent.futures.ThreadPoolExecutor(max_workers=len(repos)) as pool:
        per_repo_tasks = [
            loop.run_in_executor(
                pool,
                lambda repo=repo: run_programmatic(
                    config,
                    prompt=f"Research: {question}\nFocus on this repo at: {repo}",
                    max_turns=30,
                    agent_name="auto-approve",
                )
            )
            for repo in repos
        ]
        results = await asyncio.gather(*per_repo_tasks)

    # Phase 2: Meta-synthesis
    combined = "\n\n".join(
        f"### Repo: {r}\n{result}" for r, result in zip(repos, results)
    )
    synthesis_prompt = (
        f"Original question: {question}\n\n"
        f"Per-repo research findings:\n{combined}\n\n"
        "Synthesize a unified answer with citations. "
        "Identify agreements, contradictions, and gaps."
    )
    return run_programmatic(config, prompt=synthesis_prompt, max_turns=10)
```

**Pros:**
- Full control over parallelism, working directories, result collection
- Uses Vibe's battle-tested agent loop directly
- Easy to add structured output formatting
- Can post-validate citations

**Cons:**
- Tighter coupling to Vibe's internal APIs (mitigated by Apache 2.0 license — can fork/pin)
- `run_programmatic()` is sync-wrapped (needs thread pool for parallelism)

---

## 7. Recommended Implementation Plan

### 7.1 Phase 1 — Foundation (1–2 days)

**Goal:** Get single-repo deep research working via Vibe's programmatic mode.

1. Configure Vibe with your LLM provider:
   - Set up Generic or Anthropic backend in `.vibe/config.toml`
   - Configure models, API keys, and pricing

2. Create a custom system prompt (`~/.vibe/prompts/deep-researcher.md`) that instructs the agent to:
   - Explore code and documentation systematically using `read_file`, `grep`, and `bash`
   - Use a systematic search strategy: directory listing → targeted grep → file reading
   - Produce structured findings with `file:line` citations
   - Format output as a structured report
   - When given multiple reports, compare patterns across sources

3. Test single-repo research quality:
   ```bash
   cd /path/to/repo
   vibe --prompt "How does authentication work in this codebase?" \
        --output json --max-turns 30 --agent auto-approve
   ```

4. Validate that the output contains grounded citations back to real files

### 7.2 Phase 2 — Multi-Repo Orchestration (2–3 days)

**Goal:** Build the Python orchestrator that runs per-repo research in parallel and synthesizes results.

1. Write the orchestrator script with three stages:
   - **Stage 1**: `run_programmatic()` per repo in parallel (thread pool)
   - **Stage 2**: Aggregate results into a structured format
   - **Stage 3**: Meta-synthesis `run_programmatic()` call

2. Handle working directory switching:
   - Vibe's `--workdir` flag accepts a path per invocation
   - Each per-repo call uses `--workdir /path/to/repo`

3. Handle context limits:
   - Configure auto-compaction for large repos
   - Use appropriate `max_turns` per depth level (e.g., `overview` = 15 turns, `deep` = 40 turns)

4. Write unit tests with mock LLM responses

### 7.3 Phase 3 — Citation & Output Formatting (1–2 days)

**Goal:** Structured, validated output with proper citations.

1. Define the output JSON schema:
   ```json
   {
     "answer": "Unified natural language answer...",
     "per_repo_findings": [
       {
         "repo": "org/service-a",
         "finding": "...",
         "citations": [
           {"file": "src/auth/middleware.py", "lines": "45-67", "snippet": "..."}
         ]
       }
     ],
     "agreements": ["All three repos use JWT tokens..."],
     "contradictions": ["Service A uses RS256 while Service B uses HS256..."],
     "gaps": ["Service C has no documented authentication flow..."]
   }
   ```

2. Encode the output format in the system prompt as a response template

3. Write a post-processing validator:
   - Checks that cited files exist
   - Validates line numbers are within file bounds
   - Flags potential hallucinations

### 7.4 Phase 4 — Integration with OpenDeepWiki (2–3 days)

**Goal:** Make the orchestrator callable from OpenDeepWiki's C# backend.

**Option A — MCP Server Wrapper (Recommended):**
1. Wrap the Python orchestrator as an MCP stdio server
2. Expose `DeepResearchAcrossRepos` as an MCP tool
3. Connect it to OpenDeepWiki's existing MCP infrastructure in `McpRepositoryTools` or as a new `McpDeepResearchTools`
4. The C# `AgentFactory` can then use it exactly like existing tools

**Option B — Subprocess Invocation:**
1. Shell-invoke the orchestrator from C# with JSON input/output via stdin/stdout
2. Simpler but less elegant — no streaming, harder error handling

**Option C — Python.NET or GraalVM:**
1. Embed Python in the .NET process
2. Higher performance but significant complexity overhead

### 7.5 Estimated Total

| Phase | Duration |
|---|---|
| Phase 1 — Foundation | 1–2 days |
| Phase 2 — Multi-Repo Orchestration | 2–3 days |
| Phase 3 — Citation & Formatting | 1–2 days |
| Phase 4 — OpenDeepWiki Integration | 2–3 days |
| **Total** | **6–10 days** |

---

## 8. Risks & Mitigations

| Risk | Severity | Impact | Mitigation |
|---|---|---|---|
| **Token/cost explosion** — N repos × multiple turns × multiple models | High | Budget overruns, slow response times | Use `depth` parameter to cap turns. Use cheaper models for per-repo research; reserve expensive model for synthesis only. Set `max_price` limits per research session. |
| **Context overflow** — Multi-repo synthesis exceeds model context window | Medium | Incomplete or truncated synthesis | Rely on Vibe's AutoCompactMiddleware. Use models with 100K+ context windows. Break synthesis into stages (e.g., synthesize 2 repos at a time). |
| **Citation hallucination** — LLM invents file paths or line numbers | Medium | Loss of trust in research results | Post-validate citations: check files exist, line numbers are valid. Cross-reference with grep results. Flag unverifiable citations. |
| **Vibe API instability** — Updates could break orchestrator integration | Low | Maintenance burden | Fork/pin to a specific Vibe version. Prefer extension (custom tools, system prompts) over modifying core code. |
| **Subagent isolation** — Subagents could affect each other's file state | Low | Contaminated research results | Vibe's `Task` tool creates child `AgentLoop` instances in-memory — no shared file state. Readonly subagent profiles available. |
| **Concurrent execution limits** — ThreadPool + multiple LLM calls could hit rate limits | Medium | Slow performance, API errors | Implement retry logic with backoff. Use Vibe's built-in rate limit detection (`BackendError` with `TOO_MANY_REQUESTS`). Limit max parallelism. |
| **Provider lock-in** — Default backend requires Mistral API key | Low | Vendor dependency | Configure the Generic backend to point to any OpenAI-compatible API (Ollama, etc.). All LLM calls go through the adapter pattern. |

---

## 9. Open Questions for Stakeholders

1. **Model selection**: Which LLM should power the research? (Mistral Large, Claude Sonnet, GPT-4o, or a local model via Ollama?) This affects cost, speed, and quality.

2. **Depth levels**: What should `overview` vs. `deep` actually mean in terms of turn counts, scope, and expected output length?

3. **Repo selection**: Should the user always specify repos explicitly, or should there be auto-selection logic (e.g., "all repos in this organization", "repos matching this topic")?

4. **Citation granularity**: File-level, function-level, or line-level citations? Line-level is most useful but most hallucination-prone.

5. **Synchronous vs. asynchronous**: Should deep research return immediately (streaming results as they arrive) or block until complete? For the OpenDeepWiki API, this affects endpoint design.

6. **Real-time vs. cached**: Should results be cached per repo+question pair, or always fresh? Caching saves cost but risks stale findings.

7. **Approach preference**: Should we go with Approach C (Python embedding) or would Approach A (MCP server from scratch) be preferred for cleaner separation?

---

## Appendix A: Key Source Files Reference

| File | LOC | Purpose |
|---|---|---|
| `vibe/core/agent_loop.py` | 1,462 | Central agent loop: turns, tool execution, subagent spawning |
| `vibe/acp/acp_agent_loop.py` | — | ACP adapter for the agent loop |
| `vibe/core/programmatic.py` | 97 | Non-interactive API (`run_programmatic`) |
| `vibe/core/tools/builtins/task.py` | 180 | Subagent delegation tool |
| `vibe/core/tools/builtins/bash.py` | — | Shell command execution |
| `vibe/core/tools/builtins/read_file.py` | — | File reading |
| `vibe/core/tools/builtins/grep.py` | — | Code search (ripgrep) |
| `vibe/core/tools/manager.py` | 350 | Tool discovery, registration, permissions |
| `vibe/core/tools/base.py` | — | `BaseTool` abstract class |
| `vibe/core/tools/mcp/registry.py` | 174 | MCP server discovery and caching |
| `vibe/core/agents/models.py` | 199 | Agent profiles (default, plan, explore, auto-approve) |
| `vibe/core/system_prompt.py` | 311 | System prompt builder (skills, tools, git status, AGENTS.md) |
| `vibe/core/config/_settings.py` | 914 | Configuration (Pydantic v2, TOML-based) |
| `vibe/core/middleware.py` | — | Auto-compact, context warnings, turn/price limits |
| `vibe/core/llm/backend/factory.py` | 7 | LLM backend registry |
| `vibe/core/llm/backend/mistral.py` | — | Mistral native SDK backend |
| `vibe/core/llm/backend/anthropic.py` | — | Anthropic native backend |
| `vibe/core/llm/backend/generic.py` | — | OpenAI-compatible backend |
| `pyproject.toml` | 197 | Dependencies, build config |

## Appendix B: Vibe's Built-in Tools

| Tool | Purpose | Useful for Multi-Repo Research? |
|---|---|---|
| `bash` | Execute shell commands | Yes — git log, git grep, find, etc. |
| `read_file` | Read file contents | Yes — read source files |
| `grep` | Search code (ripgrep) | Yes — find patterns across codebase |
| `write_file` | Create/modify files | No (read-only research) |
| `search_replace` | Find-and-replace in files | No (read-only research) |
| `task` | Delegate to subagent | **Yes — core mechanism** |
| `todo` | Track task list | Helpful for complex research |
| `ask_user_question` | Interactive prompts | Useful in interactive mode |
| `webfetch` | Fetch URL, HTML→markdown | No (local repo research) |
| `websearch` | Web search | Potentially for external context |
| `skill` | Load skill instructions | Yes — load research methodology |
| `exit_plan_mode` | Switch from plan to edit | No |

## Appendix C: Agent Profiles

| Profile | Type | Behavior | Suitable For |
|---|---|---|---|
| `default` | AGENT | Requires approval for all tools | Interactive use |
| `plan` | AGENT | Read-only, no file modifications | Exploration, planning |
| `chat` | AGENT | Read-only conversational, limited tools | Q&A without file access |
| `accept-edits` | AGENT | Auto-approves file edits only | Code modification |
| `auto-approve` | AGENT | Auto-approves all tools | **Programmatic/batch use** |
| `explore` | SUBAGENT | Read-only, grep + read_file only | **Per-repo research subagent** |
| `lean` | AGENT | Specialized for Lean 4 | Not applicable |

The `explore` subagent profile is particularly relevant — it's a read-only subagent with only `grep` and `read_file` tools, designed for codebase exploration. This is the ideal profile for per-repo research subagents.
