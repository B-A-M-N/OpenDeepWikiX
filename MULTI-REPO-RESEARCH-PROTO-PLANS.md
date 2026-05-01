# Multi-Repo Deep Research — Protocol Plans

## 1. Executive Summary

This document describes the protocol and implementation plan for **true multi-repo deep research** in OpenDeepWiki — going beyond the current thin retrieval-only cross-repo MCP tools to an agentic, question-driven, citation-grounded deep research system.

### Current Gap

The existing `McpCrossRepoTools` provide **raw retrieval** (SQL `LIKE` search, diff, pattern matching) but do NOT:
- Synthesize answers via LLM from retrieved snippets
- Ground responses in actual source code via GitTools
- Produce citations with per-repo source attribution
- Allow question-driven deep research across specified repos

The existing single-repo `SearchDoc` tool already does deep retrieval + LLM synthesis + citation grounding — but only for **one repo at a time**.

### Goal

Build an MCP tool that, given a question and a list of repos, performs **parallel deep research** in each repo, then **meta-synthesizes** across all repos, producing a unified answer with citations grounded in each source repository.

---

## 2. Architecture

### 2.1 High-Level Flow

```
User Question + Repo List
         │
         ▼
┌─────────────────────────────────────────────────────┐
│                  ORCHESTRATOR LAYER                  │
│                                                     │
│  1. Resolve repos (validate, fetch branches/langs)  │
│  2. Launch per-repo research IN PARALLEL            │
│  3. Collect per-repo reports                        │
│  4. Meta-synthesize across repos                    │
│  5. Return unified response with citations          │
└────────────┬──────────────────────┬─────────────────┘
             │                      │
     ┌───────▼───────┐      ┌──────▼────────┐
     │  Repo A Agent  │      │  Repo B Agent  │  ... N repos
     │                │      │                │
     │ 1. Doc search  │      │ 1. Doc search  │
     │ 2. Code grep   │      │ 2. Code grep   │
     │ 3. File reads  │      │ 3. File reads  │
     │ 4. LLM synth   │      │ 4. LLM synth   │
     │ 5. Per-repo    │      │ 5. Per-repo    │
     │    report      │      │    report      │
     └───────┬───────┘      └──────┬────────┘
             │                      │
             └──────────┬───────────┘
                        ▼
            ┌───────────────────────┐
            │    META-AGENT LAYER   │
            │                       │
            │ - Cross-repo compare  │
            │ - Identify agreements │
            │ - Spot contradictions │
            │ - Unified citations   │
            └───────────┬───────────┘
                        ▼
            ┌───────────────────────┐
            │   UNIFIED RESPONSE    │
            │                       │
            │ - Answer grounded in  │
            │   all source repos    │
            │ - Per-repo citations  │
            │ - Gap analysis        │
            └───────────────────────┘
```

### 2.2 Component Reuse

| Component | Current Usage | Multi-Repo Role |
|-----------|--------------|-----------------|
| `AgentFactory` | Creates LLM agents with tools | Creates per-repo agents + meta-agent |
| `GitTool` | File read/grep/list per repo | Same — instantiated per repo workspace |
| `BuildSearchSummaryAsync` | Single-repo LLM synthesis | Per-repo synthesis (reused as-is) |
| `ResolveMcpModelConfigAsync` | Resolves AI model config | Same for all agents |
| `Parallel.ForEachAsync` | Parallel branch/language processing | Parallel per-repo research |
| `DocCatalog`/`DocFile` entities | Doc storage | Doc search targets per repo |

### 2.3 Two New Tools

1. **`DeepResearchRepos`** — The multi-repo deep research tool (orchestrator + meta-agent)
2. **`GenerateRepoReport`** — Single-repo deep research report generator (generates structured markdown report for a specified repo, saves it back to the doc store)

---

## 3. Tool 1: `DeepResearchRepos`

### 3.1 Signature

```
DeepResearchRepos(
    repos: string[],           // ["org/service-a", "org/shared-lib"]
    question: string,          // "How do these services handle auth?"
    language?: string,         // "en" (default)
    maxResultsPerRepo?: int,   // 10 (default)
    depth?: "overview" | "deep"  // "deep" (default)
) → string (JSON)
```

### 3.2 Protocol — Phase 1: Resolve & Validate

```
1. Parse each "owner/repo" string
2. Validate each repo exists in DB (non-deleted)
3. For each valid repo:
   a. Fetch primary branch → branch language for requested language
   b. Fetch workspace path on disk
   c. Verify workspace exists
4. Build list of resolvable repos (skip unreachable ones)
5. If 0 repos resolvable → return error
```

### 3.3 Protocol — Phase 2: Parallel Per-Repo Research

For **each resolvable repo**, in parallel:

```
PerRepoResearch(repo, question, language, maxResults):
    1. SEARCH: SQL LIKE query against DocCatalog + DocFile
       - Match against content AND title
       - Take top maxResults snippets
       - Track: title, path, content snippet, match line
    
    2. TOOL SETUP: Create GitTool for repo workspace
       - If workspace doesn't exist → empty tool set (doc-only mode)
    
    3. SYNTHESIS: Call existing BuildSearchSummaryAsync pattern
       - System prompt: "Multi-repo deep research expert. You MUST cite 
         specific file paths and line numbers from the source repository."
       - User prompt includes:
         * Repository: {owner}/{repo}
         * Question: {question}
         * Search results: [{title, path, snippet}]
         * Instructions: Use GitTool (ReadFile, Grep, ListFiles) to verify 
           and expand on search results. Ground ALL claims in actual code.
           Cite sources as: [repo/path/file.ext#Lstart-Lend]
       - Max tokens: 12000
       - Tool mode: Auto
    
    4. RETURN: PerRepoReport {
         repository: string,
         branch: string,
         matchCount: number,
         synthesis: string,     // LLM-generated answer for this repo
         sources: [{path, lines, snippet}],
         confidence: "high" | "medium" | "low"
           // based on match count + source richness
       }
```

**Key constraint**: Each per-repo agent gets its OWN GitTool scoped to that repo's workspace. No cross-repo file access within a single agent — that's the meta-agent's job.

### 3.4 Protocol — Phase 3: Meta-Synthesis

```
MetaSynthesis(question, perRepoReports[]):

    1. SYSTEM PROMPT:
       "You are a cross-repo architecture analyst. You have been given 
        independent research reports from N repositories. Your job is to 
        synthesize a unified answer that:
        
        - Directly answers the user's question
        - Is grounded equally in ALL provided repos
        - Uses citations referencing specific repos and files
        - Identifies where repos AGREE and DISAGREE
        - Highlights inconsistencies or gaps
        - Provides a balanced view (not biased toward one repo)
        
        Citation format: [owner/repo:path/file.ext#Lstart-Lend]"
    
    2. USER PROMPT:
       - Question
       - For each repo: repo name, synthesis, sources
       - Instructions:
         * If repos implement the same concept differently, compare them
         * If one repo is missing something another has, note the gap
         * If there are contradictions, highlight them
         * Weight all repos equally unless one has significantly more evidence
    
    3. RETURN: Unified answer with section structure (see 3.5)
```

### 3.5 Response Schema

```json
{
  "question": "string",
  "language": "string",
  "reposRequested": ["org/service-a", "org/shared-lib"],
  "reposResearched": ["org/service-a", "org/shared-lib"],
  "reposSkipped": ["org/missing-repo"],
  "unifiedAnswer": {
    "executiveSummary": "string",
    "comparativeAnalysis": "string",
    "agreements": ["string"],
    "contradictions": ["string"],
    "gaps": ["string"],
    "recommendedNextSteps": ["string"]
  },
  "citations": [
    {
      "repo": "org/service-a",
      "file": "src/auth/JwtHandler.cs",
      "lines": "45-67",
      "relevance": "JWT token generation logic"
    }
  ],
  "perRepoReports": [
    {
      "repository": "org/service-a",
      "confidence": "high",
      "matchCount": 8,
      "synthesis": "string",
      "sources": [{"path": "...", "snippet": "...", "lines": "..."}]
    }
  ],
  "metadata": {
    "totalMatchesAcrossRepos": 15,
    "researchDepth": "deep",
    "processingTimeMs": 45000
  }
}
```

---

## 4. Tool 2: `GenerateRepoReport`

### 4.1 Signature

```
GenerateRepoReport(
    repo: string,              // "org/service-a"
    topic?: string,            // Optional focus topic (null = full repo overview)
    language?: string,         // "en" (default)
    saveToDocs?: boolean       // Save as doc catalog entry (default: true)
) → string (JSON)
```

### 4.2 Purpose

Generates a comprehensive deep research report on a single repo:

- If `topic` is null → generates an **architecture overview** report:
  - Module structure
  - Key abstractions and design patterns
  - Data flow
  - External dependencies
  - Configuration surface
  - API surface

- If `topic` is specified → generates a **topic deep-dive** report:
  - Focused analysis of that topic within the repo
  - Cross-references to related components
  - Code examples with citations
  - Mermaid diagrams for architecture/flow

- Optionally saves generated markdown back to the doc store as a new catalog entry under a "Research Reports" section

### 4.3 Protocol

```
1. Validate repo exists + workspace on disk
2. Doc search: broad query for key terms
3. Code exploration via GitTool:
   a. List top-level directory structure
   b. Read key config files (package.json, .csproj, etc.)
   c. Grep for main entry points, exports, public APIs
   d. Read representative implementation files
4. LLM synthesis:
   - System prompt: "Senior software architect. Generate comprehensive 
     technical documentation with architecture diagrams, code examples, 
     and design rationale."
   - Follow the 3-phase GATHER → THINK → WRITE process from content-generator.md
5. If saveToDocs:
   - Create/update doc catalog entry under "Research Reports/{topic}"
   - Write markdown content to DocFile
6. Return report metadata + content preview
```

---

## 5. Implementation Plan

### 5.1 File Structure

```
src/OpenDeepWiki/MCP/
├── McpRepositoryTools.c          # Existing (single-repo)
├── McpBlastRadiusTools.cs        # Existing (single-repo)
├── McpCrossRepoTools.cs          # Existing (cross-repo retrieval-only)
├── McpMultiRepoResearchTools.c   # NEW: DeepResearchRepos + GenerateRepoReport
└── MultiRepoResearch/
    ├── ResearchOrchestrator.cs   # NEW: Orchestrates parallel per-repo research
    ├── PerRepoResearcher.cs      # NEW: Single-repo research (wraps existing pattern)
    ├── MetaSynthesizer.cs        # NEW: Cross-repo LLM synthesis
    ├── RepoReportGenerator.cs    # NEW: Single-repo report generator
    └── Models/
        ├── PerRepoReport.cs      # NEW: Per-repo report DTO
        ├── ResearchCitation.cs   # NEW: Citation DTO
        └── ResearchResult.cs     # NEW: Unified response DTO
```

### 5.2 Dependencies

All already exist in the project:
- `AgentFactory` → `CreateChatClientWithTools()` for LLM agent creation
- `GitTool` → per-repo file operations
- `IContext` → DB access for doc search
- `IOptions<RepositoryAnalyzerOptions>` → workspace path resolution
- `IOptions<WikiGeneratorOptions>` → parallel count config
- EF Core `DbContext` → entity queries

### 5.3 Implementation Sequence

**Step 1**: Create model classes (`PerRepoReport`, `ResearchCitation`, `ResearchResult`)

**Step 2**: Extract existing `BuildSearchSummaryAsync` logic into a reusable `PerRepoResearcher` class that takes repo identity + question + tools + returns a `PerRepoReport`

**Step 3**: Create `MetaSynthesizer` that takes `PerRepoReport[]` + question + returns unified answer

**Step 4**: Create `ResearchOrchestrator` that:
- Resolves repos
- Runs `PerRepoResearcher` in parallel (using `Parallel.ForEachAsync` or `Task.WhenAll`)
- Calls `MetaSynthesizer`
- Assembles the response

**Step 5**: Add MCP tool methods to `McpMultiRepoResearchTools.cs`:
- `DeepResearchRepos` → calls orchestrator
- `GenerateRepoReport` → calls per-researcher + save

**Step 6**: Register tools in `Program.cs`

### 5.4 Token/Context Budget Estimation

For a query across 3 repos in "deep" mode:

| Phase | Agent Calls | Est. Tokens |
|-------|------------|-------------|
| Per-repo research × 3 | 3 × (1 search + 1-3 file reads + 1 grep + 1 synthesis) | ~30K-50K each |
| Meta-synthesis | 1 call with all per-repo reports as context | ~20K-40K |
| **Total** | | **~110K-190K** |

This requires models with large context windows. The `ModelConfig` resolution should prefer models with ≥128K context for deep research.

### 5.5 Caching Strategy

- Per-repo doc search results are deterministic → cacheable
- Per-repo synthesis for identical questions → cacheable (keyed on repo+question hash)
- Meta-synthesis depends on combination of all repo results → cacheable on combined key
- Cache TTL: match the doc processing invalidation (when repo is reprocessed, cache clears)

---

## 6. Citations & Grounding

### 6.1 Citation Format

```
Single repo:  [src/auth/JwtHandler.cs#L45-L67]
Cross-repo:   [org/service-a:src/auth/JwtHandler.cs#L45-L67]
```

### 6.2 Source Attribution Rules

1. **Every factual claim** must trace to at least one citation
2. **Every code block** must have a `> Source:` attribution
3. **Synthesis paragraphs** inline-reference sources: "Service A uses JWT tokens (`JwtHandler.cs:45`) while Service B uses opaque tokens (`TokenService.cs:12`)"
4. **Gaps must be stated explicitly**: "No documentation found for authentication in `org/shared-lib`"

### 6.3 Confidence Scoring

| Level | Criteria |
|-------|----------|
| `high` | ≥5 doc matches + ≥3 code file reads + coherent synthesis |
| `medium` | 2-4 doc matches + 1-2 code file reads + partial synthesis |
| `low` | 0-1 doc matches + no code reads + synthesis based on limited evidence |
| `missing` | Repo has no matching docs or workspace unavailable |

---

## 7. Error Handling & Degradation

### 7.1 Graceful Degradation Chain

```
Full mode:         Doc search → Code tools → Per-repo synthesis → Meta-synthesis
Doc-only mode:     Doc search → Per-repo synthesis → Meta-synthesis  (no workspace)
Search-only mode:  Doc search → Meta-synthesis from snippets          (no LLM per-repo)
Minimal mode:      Doc search → Structured snippet list                (no LLM at all)
```

### 7.2 Per-Repo Failures

If a single repo's research fails:
- Include it in `reposSkipped[]` with error reason
- Continue with remaining repos
- Note in meta-synthesis: "Results for `org/service-a` were unavailable; analysis based on N of M requested repos"

### 7.3 Timeout Management

- Per-repo timeout: 120 seconds
- Total orchestration timeout: 300 seconds
- If meta-synthesis timeout: return per-repo reports with a note that synthesis was incomplete

---

## 8. Security Considerations

### 8.1 Input Validation

- Repo paths validated against DB (only indexed repos accessible)
- No arbitrary path injection — workspace paths computed from `RepositoryAnalyzerOptions`
- Query strings sanitized for SQL LIKE escapes (existing pattern)

### 8.2 Rate Limiting

- Deep research is expensive (multiple LLM calls) → should be rate-limited
- Recommend: max 10 deep research calls per hour per user via the existing `McpUsageLog` infrastructure
- Single-repo `GenerateRepoReport`: max 30 per hour

### 8.3 Data Exposure

- Research results should respect `Repository.IsPublic`
- Private repos only accessible to authenticated users with appropriate permissions
- The `McpUsageLog` already tracks tool calls per user

---

## 9. Open Questions

1. **Should meta-synthesis support follow-up questions?** I.e., conversational multi-turn deep research where the user can drill deeper into specific repos after seeing the initial synthesis.

2. **Should reports be persistent?** `GenerateRepoReport` can save to doc store — should `DeepResearchRepos` also save a combined report? This would enable "research history" and sharing.

3. **How to handle very large repos?** The per-repo GitTool already has `.gitignore` support and file enumeration limits. But for monorepos with 10K+ files, the initial file discovery could be slow. Consider scoped file discovery (only read files related to the question topic).

4. **Should we support repo-to-repo relationship discovery?** E.g., if the user doesn't specify repos, the tool could find related repos (shared org, shared dependencies) and include them automatically.

5. **Async/report-based mode for large research?** For 10+ repos, the research could take minutes. Consider a fire-and-forget mode where the tool returns a report ID and the client polls for completion.
