"use client";

import { useState, useCallback, useEffect } from "react";
import { useTranslations } from "next-intl";
import { Search, GitCompare, AlertCircle, CheckCircle2, Loader2, GitFork } from "lucide-react";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { ScrollArea } from "@/components/ui/scroll-area";
import { fetchRepositoryList } from "@/lib/repository-api";

interface BlastRadiusClientProps {
  owner: string;
  repo: string;
  branch?: string;
  lang?: string;
}

interface AffectedFile {
  file: string;
  depth: number;
  line?: number;
  snippet?: string;
  reason?: string;
}

interface BlastResult {
  changedFile: string;
  maxDepth: number;
  affectedCount: number;
  affectedFiles: AffectedFile[];
}

interface DependencyEntry {
  type: string;
  name: string;
  lineNumber?: number;
  rawLine?: string;
}

interface DepsResult {
  filePath: string;
  dependencyCount: number;
  dependencies: DependencyEntry[];
}

type ActiveResult =
  | { kind: "blast"; data: BlastResult }
  | { kind: "refs"; data: BlastResult }
  | { kind: "deps"; data: DepsResult };

function buildAdminUrl(repoId: string, path: string) {
  return `/api/v1/admin/repositories/${encodeURIComponent(repoId)}/${path}`;
}

export function BlastRadiusClient({ owner, repo, branch, lang }: BlastRadiusClientProps) {
  const t = useTranslations("blastRadius");
  const [repoId, setRepoId] = useState<string | null>(null);
  const [repoIdError, setRepoIdError] = useState<string | null>(null);
  const [filePath, setFilePath] = useState("");
  const [maxDepth, setMaxDepth] = useState("3");
  const [maxResults, setMaxResults] = useState("100");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [result, setResult] = useState<ActiveResult | null>(null);

  // Look up repo ID on mount
  useEffect(() => {
    fetchRepositoryList({ keyword: `${owner}/${repo}`, pageSize: 1 })
      .then((res) => {
        if (res.items && res.items.length > 0) {
          setRepoId(res.items[0].id);
        } else {
          setRepoIdError(t("repoNotFound"));
        }
      })
      .catch(() => setRepoIdError(t("repoNotFound")));
  }, [owner, repo]);

  const handleBlastRadius = useCallback(async () => {
    if (!filePath.trim() || !repoId) return;
    setLoading(true);
    setError(null);
    setResult(null);

    try {
      const qs = new URLSearchParams({
        filePath: filePath.trim(),
        maxDepth: maxDepth || "-1",
        maxResults: maxResults || "100",
      });
      const res = await fetch(buildAdminUrl(repoId, `blast-radius/analyze?${qs}`));
      const body = await res.json();
      if (!body.success) {
        setError(body.message || "Unknown error");
      } else {
        const d = body.data;
        setResult({
          kind: "blast",
          data: {
            changedFile: d.changedFile || filePath.trim(),
            maxDepth: d.maxDepth ?? -1,
            affectedCount: d.affectedCount ?? 0,
            affectedFiles: (d.affectedFiles || []).map((f: any) => ({
              file: f.filePath,
              depth: f.depth,
              snippet: f.matchedContent,
              reason: f.reason,
            })),
          },
        });
      }
    } catch (e) {
      setError(e instanceof Error ? e.message : "Request failed");
    } finally {
      setLoading(false);
    }
  }, [repoId, filePath, maxDepth, maxResults]);

  const handleFindReferences = useCallback(async () => {
    if (!filePath.trim() || !repoId) return;
    setLoading(true);
    setError(null);
    setResult(null);

    try {
      const qs = new URLSearchParams({
        target: filePath.trim(),
        maxResults: maxResults || "50",
      });
      const res = await fetch(buildAdminUrl(repoId, `blast-radius/find-references?${qs}`));
      const body = await res.json();
      if (!body.success) {
        setError(body.message || "Unknown error");
      } else {
        const d = body.data;
        setResult({
          kind: "refs",
          data: {
            changedFile: d.target || filePath.trim(),
            maxDepth: 1,
            affectedCount: d.matchCount ?? 0,
            affectedFiles: (d.results || []).map((r: any) => ({
              file: r.filePath,
              depth: 1,
              line: r.lineNumber,
              snippet: r.content,
              reason: t("referencesTarget", { target: d.target || filePath.trim() }),
            })),
          },
        });
      }
    } catch (e) {
      setError(e instanceof Error ? e.message : "Request failed");
    } finally {
      setLoading(false);
    }
  }, [repoId, filePath, maxResults, t]);

  const handleGetDependencies = useCallback(async () => {
    if (!filePath.trim() || !repoId) return;
    setLoading(true);
    setError(null);
    setResult(null);

    try {
      const qs = new URLSearchParams({ filePath: filePath.trim() });
      const res = await fetch(buildAdminUrl(repoId, `blast-radius/file-dependencies?${qs}`));
      const body = await res.json();
      if (!body.success) {
        setError(body.message || "Unknown error");
      } else {
        const d = body.data;
        setResult({
          kind: "deps",
          data: {
            filePath: d.filePath || filePath.trim(),
            dependencyCount: d.dependencyCount ?? (d.dependencies?.length ?? 0),
            dependencies: d.dependencies || [],
          },
        });
      }
    } catch (e) {
      setError(e instanceof Error ? e.message : "Request failed");
    } finally {
      setLoading(false);
    }
  }, [repoId, filePath]);

  if (repoIdError) {
    return (
      <div className="flex items-center gap-2 p-4 rounded-lg bg-red-50 border border-red-200 text-red-700 dark:bg-red-950/30 dark:border-red-800 dark:text-red-400">
        <AlertCircle className="h-5 w-5 flex-shrink-0" />
        <span className="text-sm">{repoIdError}</span>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold flex items-center gap-2">
          <GitCompare className="h-6 w-6 text-orange-500" />
          {t("title")}
        </h1>
        <p className="text-sm text-muted-foreground mt-1">{t("subtitle")}</p>
      </div>

      {/* Input form */}
      <Card>
        <CardHeader>
          <CardTitle className="text-base">{t("analyzeFile")}</CardTitle>
        </CardHeader>
        <CardContent className="space-y-4">
          <Input
            placeholder={t("filePathPlaceholder")}
            value={filePath}
            onChange={(e) => setFilePath(e.target.value)}
            onKeyDown={(e) => e.key === "Enter" && handleBlastRadius()}
            disabled={!repoId}
          />
          <div className="flex items-center gap-4 flex-wrap">
            <label className="text-sm text-muted-foreground flex items-center gap-1">
              {t("depth")}:
              <Input
                type="number"
                value={maxDepth}
                onChange={(e) => setMaxDepth(e.target.value)}
                className="w-16 ml-1"
                min="-1"
                disabled={!repoId}
              />
              <span className="text-xs text-muted-foreground ml-1">{t("depthHint")}</span>
            </label>
            <label className="text-sm text-muted-foreground flex items-center gap-1">
              {t("maxResults")}:
              <Input
                type="number"
                value={maxResults}
                onChange={(e) => setMaxResults(e.target.value)}
                className="w-20 ml-1"
                min="1"
                max="500"
                disabled={!repoId}
              />
            </label>
          </div>
          <div className="flex gap-2 flex-wrap">
            <Button
              onClick={handleBlastRadius}
              disabled={loading || !filePath.trim() || !repoId}
            >
              {loading ? (
                <Loader2 className="h-4 w-4 animate-spin mr-2" />
              ) : (
                <GitCompare className="h-4 w-4 mr-2" />
              )}
              {loading ? t("analyzing") : t("blastRadius")}
            </Button>
            <Button
              onClick={handleFindReferences}
              disabled={loading || !filePath.trim() || !repoId}
              variant="outline"
            >
              {loading ? (
                <Loader2 className="h-4 w-4 animate-spin mr-2" />
              ) : (
                <Search className="h-4 w-4 mr-2" />
              )}
              {t("findReferences")}
            </Button>
            <Button
              onClick={handleGetDependencies}
              disabled={loading || !filePath.trim() || !repoId}
              variant="outline"
            >
              {loading ? (
                <Loader2 className="h-4 w-4 animate-spin mr-2" />
              ) : (
                <GitFork className="h-4 w-4 mr-2" />
              )}
              {t("getDependencies")}
            </Button>
          </div>
          {!repoId && !repoIdError && (
            <p className="text-xs text-muted-foreground">{t("loadingRepoId")}</p>
          )}
        </CardContent>
      </Card>

      {/* Error */}
      {error && (
        <div className="flex items-center gap-2 p-4 rounded-lg bg-red-50 border border-red-200 text-red-700 dark:bg-red-950/30 dark:border-red-800 dark:text-red-400">
          <AlertCircle className="h-5 w-5 flex-shrink-0" />
          <span className="text-sm">{error}</span>
        </div>
      )}

      {/* Blast radius / find-references results */}
      {result && result.kind !== "deps" && (
        <div className="space-y-4">
          <div className="flex items-center gap-3">
            <CheckCircle2 className="h-5 w-5 text-green-500" />
            <div>
              <h2 className="text-lg font-semibold">{result.data.changedFile}</h2>
              <p className="text-sm text-muted-foreground">
                {result.data.maxDepth >= 0
                  ? t("affectedCountWithDepth", {
                      count: result.data.affectedCount,
                      depth: result.data.maxDepth,
                    })
                  : t("affectedCount", { count: result.data.affectedCount })}
              </p>
            </div>
          </div>

          {result.data.affectedFiles.length > 0 ? (
            <div className="space-y-3">
              {Array.from(new Set(result.data.affectedFiles.map((f) => f.depth)))
                .sort((a, b) => a - b)
                .map((depth) => {
                  const files = result.data.affectedFiles.filter((f) => f.depth === depth);
                  return (
                    <div key={depth}>
                      <div className="flex items-center gap-2 mb-2">
                        <Badge variant="outline">{t("depthLabel", { depth })}</Badge>
                        <span className="text-sm text-muted-foreground">
                          {t("fileCount", { count: files.length })}
                        </span>
                      </div>
                      <div className="space-y-2 ml-2">
                        {files.map((file, idx) => (
                          <div
                            key={`${file.file}-${idx}`}
                            className="p-3 rounded-lg border border-border/70 bg-card hover:bg-muted/50 transition-colors"
                          >
                            <div className="flex items-start justify-between gap-2">
                              <code className="text-sm font-mono text-blue-600 dark:text-blue-400 break-all">
                                {file.file}
                              </code>
                              {file.line && (
                                <Badge variant="secondary" className="text-xs shrink-0">
                                  {t("lineLabel", { line: file.line })}
                                </Badge>
                              )}
                            </div>
                            {file.snippet && (
                              <pre className="mt-2 p-2 rounded bg-muted/50 text-xs font-mono overflow-x-auto whitespace-pre-wrap">
                                {file.snippet}
                              </pre>
                            )}
                            {file.reason && (
                              <p className="mt-1 text-xs text-muted-foreground">{file.reason}</p>
                            )}
                          </div>
                        ))}
                      </div>
                    </div>
                  );
                })}
            </div>
          ) : (
            <div className="text-center py-8 text-muted-foreground">{t("noResults")}</div>
          )}
        </div>
      )}

      {/* File dependencies results */}
      {result && result.kind === "deps" && (
        <div className="space-y-4">
          <div className="flex items-center gap-3">
            <CheckCircle2 className="h-5 w-5 text-green-500" />
            <div>
              <h2 className="text-lg font-semibold">{result.data.filePath}</h2>
              <p className="text-sm text-muted-foreground">
                {t("affectedCount", { count: result.data.dependencyCount })}
              </p>
            </div>
          </div>
          {result.data.dependencies.length > 0 ? (
            <div className="space-y-2">
              {result.data.dependencies.map((dep, idx) => (
                <div
                  key={idx}
                  className="p-3 rounded-lg border border-border/70 bg-card hover:bg-muted/50 transition-colors"
                >
                  <div className="flex items-center gap-2">
                    <Badge variant="outline" className="text-xs shrink-0">
                      {dep.type}
                    </Badge>
                    <code className="text-sm font-mono text-blue-600 dark:text-blue-400 break-all">
                      {dep.name}
                    </code>
                    {dep.lineNumber && (
                      <Badge variant="secondary" className="text-xs shrink-0 ml-auto">
                        {t("lineLabel", { line: dep.lineNumber })}
                      </Badge>
                    )}
                  </div>
                  {dep.rawLine && (
                    <pre className="mt-1 text-xs text-muted-foreground font-mono">
                      {dep.rawLine}
                    </pre>
                  )}
                </div>
              ))}
            </div>
          ) : (
            <div className="text-center py-8 text-muted-foreground">{t("noResults")}</div>
          )}
        </div>
      )}
    </div>
  );
}
