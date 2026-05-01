# Checkpoint — 2026-04-30

## Objective
Performance optimizations for OpenDeepWiki document processing pipeline + multi-repo cross-reporting.

## Completed

### 1. Parallelize branches in ProcessRepositoryAsync ✅
- File: `src/OpenDeepWiki/Services/Repositories/RepositoryProcessingWorker.cs`
- Changed `foreach (var branch in branches)` to `Parallel.ForEachAsync`
- Each branch gets its own DI scope for DbContext thread safety
- Configurable via `WIKI_BRANCH_PARALLEL_COUNT` env var (default: 3)

### 2. Parallelize languages within ProcessBranchAsync ✅
- Same file, changed language loop to `Parallel.ForEachAsync`
- Each language gets its own `IWikiGenerator` from DI scope
- Configurable via `WIKI_LANGUAGE_PARALLEL_COUNT` env var (default: 2)

### 3. Pipeline catalog+documents method ✅
- Added `GenerateCatalogThenDocumentsAsync` to `IWikiGenerator` and `WikiGenerator`
- Replaces separate calls in worker

### 4. Prompt caching for content-generator ✅
- Removed `{{catalog_path}}` and `{{catalog_title}}` from template
- System prompt now static across docs in same repo+language
- Added missing `{{git_url}}`, `{{branch}}`, `{{file_base_url}}` template vars

### 5. Config options in WikiGeneratorOptions ✅
- `RepositoryParallelCount` (default 3)
- `LanguageParallelCount` (default 2)

### 6. Multi-repo cross-reporting MCP tools ✅
- Created `McpCrossRepoTools.cs` with 4 cross-repo analysis tools:
  - `SearchAcrossRepos` — Search documentation across all indexed repositories
  - `CompareRepos` — Compare structure/docs between two repos
  - `FindSharedPatterns` — Find common patterns across multiple repos
  - `GetOrganizationSummary` — Get org-level repo inventory with doc coverage
- Registered in `Program.cs` via `.WithTools<McpCrossRepoTools>()`

### 7. Fixed pre-existing build errors ✅
- Fixed `McpBlastRadiusTools.cs`: added missing `using System.Text.Json`, `using System.ComponentModel`, removed duplicate `[McpServerToolType]`, added missing private helper classes (`ReferenceMatch`, `DependencyInfo`, `BlastRadiusEntry`)
- Fixed `McpRepositoryTools.cs`: added `partial` keyword
- Fixed `BlastRadiusService.cs`: added `using OpenDeepWiki.Services.Repositories`
- Fixed `DynamicConfigManager.cs`: added `using Microsoft.EntityFrameworkCore`, fixed entity property names to match actual `McpProvider` entity
- Fixed `RepositoryService.cs`: added `CancellationToken` parameter to `RegenerateAsync`
- Fixed test DbContexts: added missing `DbSet<ApiKey> ApiKeys`

## File Changes Summary
| File | Change |
|------|--------|
| `MCP/McpCrossRepoTools.cs` | NEW — cross-repo analysis MCP tools |
| `MCP/McpRepositoryTools.cs` | Added `partial` keyword |
| `MCP/McpBlastRadiusTools.cs` | Fixed missing usings, classes, duplicate attribute |
| `Services/Admin/BlastRadiusService.cs` | NEW — blast radius domain service |
| `Services/Admin/IBlastRadiusService.cs` | NEW — blast radius interface + DTOs |
| `Services/Admin/DynamicConfigManager.cs` | Fixed entity property references |
| `Services/Repositories/RepositoryService.cs` | Fixed CancellationToken parameter |
| `Services/Repositories/RepositoryProcessingWorker.cs` | Branch + language parallelism |
| `Services/Wiki/WikiGeneratorOptions.cs` | New parallel count options |
| `Services/Wiki/WikiGenerator.cs` | Combined pipeline method + prompt cache fix |
| `Services/Wiki/ObservableCatalogStorage.cs` | NEW |
| `Services/Wiki/IWikiGenerator.cs` | New method |
| `Program.cs` | Registered McpCrossRepoTools |
| `prompts/content-generator.md` | Cache-friendly template |
| `tests/.../TestDbContext.cs` | Added ApiKeys DbSet |
| `tests/.../TestConfigDbContext.cs` | Added ApiKeys DbSet |

## Next Steps
- All tasks from checkpoint completed. Build passes.
- Consider: adding unit tests for McpCrossRepoTools
- Consider: adding integration tests for parallel processing
