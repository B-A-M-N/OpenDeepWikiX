"use client";

import { useState, useCallback } from "react";
import { useTranslations } from "next-intl";
import { Search, GitCompare, AlertCircle, CheckCircle2, Loader2 } from "lucide-react";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { ScrollArea } from "@/components/ui/scroll-area";

interface BlastRadiusClientProps {
  owner: string;
  repo: string;
  branch?: string;
  lang?: string;
}

interface BlastResult {
  changedFile: string;
  maxDepth: number;
  affectedCount: number;
  affectedFiles: Array<{
    file: string;
    depth: number;
    line?: number;
    snippet?: string;
    reason?: string;
  }>;
}

interface ReferenceResult {
  target: string;
  matchCount: number;
  results: Array<{
    file: string;
    line?: number;
    content?: string;
    matchedTerm?: string;
  }>;
}

export function BlastRadiusClient({ owner, repo, branch, lang }: BlastRadiusClientProps) {
  const t = useTranslations("blastRadius");
  const [filePath, setFilePath] = useState("");
  const [maxDepth, setMaxDepth] = useState("3");
  const [maxResults, setMaxResults] = useState("100");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [result, setResult] = useState<BlastResult | null>(null);

  const buildApiUrl = (path: string) => {
    const params = new URLSearchParams();
    if (branch) params.set("branch", branch);
    if (lang) params.set("lang", lang);
    const qs = params.toString();
    return `/api/mcp/${owner}/${repo}/${path}${qs ? `?${qs}` : ""}`;
  };

  const handleBlastRadius = useCallback(async () => {
    if (!filePath.trim()) return;
    setLoading(true);
    setError(null);
    setResult(null);

    try {
      const url = buildApiUrl(
        `blast-radius?filePath=${encodeURIComponent(filePath.trim())}&maxDepth=${maxDepth || "-1"}&maxResults=${maxResults || "100"}`
      );
      const res = await fetch(url);
      const data = await res.json();
      if (data.error) {
        setError(data.message || "Unknown error");
      } else {
        setResult(data);
      }
    } catch (e) {
      setError(e instanceof Error ? e.message : "Request failed");
    } finally {
      setLoading(false);
    }
  }, [owner, repo, branch, lang, filePath, maxDepth, maxResults]);

  const handleFindReferences = useCallback(async () => {
    if (!filePath.trim()) return;
    setLoading(true);
    setError(null);
    setResult(null);

    try {
      const url = buildApiUrl(
        `find-references?target=${encodeURIComponent(filePath.trim())}&maxResults=${maxResults || "50"}`
      );
      const res = await fetch(url);
      const data = await res.json();
      if (data.error) {
        setError(data.message || "Unknown error");
      } else {
        // Transform to blast result format for display
        setResult({
          changedFile: data.target,
          maxDepth: 1,
          affectedCount: data.matchCount || 0,
          affectedFiles: (data.results || []).map((r: any) => ({
            file: r.file,
            depth: 1,
            line: r.line,
            snippet: r.content,
            reason: `References ${data.target}`,
          })),
        });
      }
    } catch (e) {
      setError(e instanceof Error ? e.message : "Request failed");
    } finally {
      setLoading(false);
    }
  }, [owner, repo, branch, lang, filePath, maxResults]);

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold flex items-center gap-2">
          <GitCompare className="h-6 w-6 text-orange-500" />
          Blast Radius & References
        </h1>
        <p className="text-sm text-muted-foreground mt-1">
          Enter a file path to see what would be affected by changes, or find all references to it.
        </p>
      </div>

      {/* Input form */}
      <Card>
        <CardHeader>
          <CardTitle className="text-base">Analyze File</CardTitle>
        </CardHeader>
        <CardContent className="space-y-4">
          <div className="flex gap-2">
            <Input
              placeholder="e.g. src/MyClass.cs or MyComponent"
              value={filePath}
              onChange={(e) => setFilePath(e.target.value)}
              onKeyDown={(e) => e.key === "Enter" && handleBlastRadius()}
              className="flex-1"
            />
          </div>
          <div className="flex items-center gap-4 flex-wrap">
            <label className="text-sm text-muted-foreground">
              Depth:
              <Input
                type="number"
                value={maxDepth}
                onChange={(e) => setMaxDepth(e.target.value)}
                className="w-16 ml-1 inline"
                min="-1"
              />
              <span className="text-xs text-muted-foreground ml-1">(use -1 for unlimited)</span>
            </label>
            <label className="text-sm text-muted-foreground">
              Max results:
              <Input
                type="number"
                value={maxResults}
                onChange={(e) => setMaxResults(e.target.value)}
                className="w-20 ml-1 inline"
                min="1"
                max="500"
              />
            </label>
          </div>
          <div className="flex gap-2">
            <Button onClick={handleBlastRadius} disabled={loading || !filePath.trim()}>
              {loading ? (
                <Loader2 className="h-4 w-4 animate-spin mr-2" />
              ) : (
                <GitCompare className="h-4 w-4 mr-2" />
              )}
              Blast Radius
            </Button>
            <Button onClick={handleFindReferences} disabled={loading || !filePath.trim()} variant="outline">
              {loading ? (
                <Loader2 className="h-4 w-4 animate-spin mr-2" />
              ) : (
                <Search className="h-4 w-4 mr-2" />
              )}
              Find References
            </Button>
          </div>
        </CardContent>
      </Card>

      {/* Error */}
      {error && (
        <div className="flex items-center gap-2 p-4 rounded-lg bg-red-50 border border-red-200 text-red-700 dark:bg-red-950/30 dark:border-red-800 dark:text-red-400">
          <AlertCircle className="h-5 w-5 flex-shrink-0" />
          <span className="text-sm">{error}</span>
        </div>
      )}

      {/* Results */}
      {result && (
        <div className="space-y-4">
          <div className="flex items-center gap-3">
            <CheckCircle2 className="h-5 w-5 text-green-500" />
            <div>
              <h2 className="text-lg font-semibold">
                {result.changedFile}
              </h2>
              <p className="text-sm text-muted-foreground">
                {result.affectedCount} affected file(s) found
                {result.maxDepth >= 0 && ` (max depth: ${result.maxDepth})`}
              </p>
            </div>
          </div>

          {/* Group by depth */}
          {result.affectedFiles.length > 0 ? (
            <div className="space-y-3">
              {Array.from(new Set(result.affectedFiles.map(f => f.depth)))
                .sort((a, b) => a - b)
                .map(depth => {
                  const files = result.affectedFiles.filter(f => f.depth === depth);
                  return (
                    <div key={depth}>
                      <div className="flex items-center gap-2 mb-2">
                        <Badge variant="outline">Depth {depth}</Badge>
                        <span className="text-sm text-muted-foreground">{files.length} file(s)</span>
                      </div>
                      <div className="space-y-2 ml-2">
                        {files.map((file, idx) => (
                          <div
                            key={`${file.file}-${idx}`}
                            className="p-3 rounded-lg border border-border/70 bg-card hover:bg-muted/50 transition-colors"
                          >
                            <div className="flex items-start justify-between gap-2">
                              <code className="text-sm font-mono text-blue-600 dark:text-blue-400">
                                {file.file}
                              </code>
                              {file.line && (
                                <Badge variant="secondary" className="text-xs">
                                  Line {file.line}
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
            <div className="text-center py-8 text-muted-foreground">
              No affected files found.
            </div>
          )}
        </div>
      )}
    </div>
  );
}
