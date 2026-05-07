"use client";

import React, { useEffect, useState } from "react";
import { useSearchParams, usePathname } from "next/navigation";
import Link from "next/link";
import type { RepoTreeNode, RepoBranchesResponse } from "@/types/repository";
import { BranchLanguageSelector } from "./branch-language-selector";
import { fetchRepoTree, fetchRepoBranches } from "@/lib/repository-api";
import { Network, Download, ArrowLeft, MessageCircle, MessageCircleOff, GitCompare } from "lucide-react";
import { ChatAssistant, buildCatalogMenu } from "@/components/chat";
import { buildRepoBasePath, buildRepoDocPath, buildRepoMindMapPath } from "@/lib/repo-route";

const repoUiText = {
  zh: {
    wikiTitle: "Repository Wiki",
    mindMap: "Project architecture",
    exportDocs: "Export documents",
    exporting: "Exporting...",
  },
  en: {
    wikiTitle: "Repository Wiki",
    mindMap: "Project Architecture",
    exportDocs: "Export Docs",
    exporting: "Exporting...",
  },
} as const;

interface RepoShellProps {
  owner: string;
  repo: string;
  initialNodes: RepoTreeNode[];
  children: React.ReactNode;
  initialBranches?: RepoBranchesResponse;
  initialBranch?: string;
  initialLanguage?: string;
  uiLocale?: "zh" | "en";
}

function SidebarTree({
  nodes,
  owner,
  repo,
  queryString,
  currentPath,
  depth = 0,
}: {
  nodes: RepoTreeNode[];
  owner: string;
  repo: string;
  queryString: string;
  currentPath: string;
  depth?: number;
}) {
  return (
    <ul className={depth === 0 ? "space-y-1" : "mt-1 space-y-1 border-l border-border/60 pl-3"}>
      {nodes.map((node) => {
        const href = queryString
          ? `${buildRepoDocPath(owner, repo, node.slug)}?${queryString}`
          : buildRepoDocPath(owner, repo, node.slug);
        const isActive = currentPath === node.slug;

        return (
          <li key={node.slug}>
            <Link
              href={href}
              className={[
                "block rounded-md px-3 py-2 text-sm transition-colors",
                isActive
                  ? "bg-primary text-primary-foreground"
                  : "text-foreground/80 hover:bg-muted hover:text-foreground",
              ].join(" ")}
            >
              {node.title}
            </Link>
            {node.children && node.children.length > 0 && (
              <SidebarTree
                nodes={node.children}
                owner={owner}
                repo={repo}
                queryString={queryString}
                currentPath={currentPath}
                depth={depth + 1}
              />
            )}
          </li>
        );
      })}
    </ul>
  );
}

export function RepoShell({ 
  owner, 
  repo, 
  initialNodes, 
  children,
  initialBranches,
  initialBranch,
  initialLanguage,
  uiLocale = "en",
}: RepoShellProps) {
  const searchParams = useSearchParams();
  const pathname = usePathname();
  const urlBranch = searchParams.get("branch");
  const urlLang = searchParams.get("lang");
  const repoBasePath = buildRepoBasePath(owner, repo);
  
  const [nodes, setNodes] = useState<RepoTreeNode[]>(initialNodes);
  const [branches, setBranches] = useState<RepoBranchesResponse | undefined>(initialBranches);
  const [currentBranch, setCurrentBranch] = useState(initialBranch || "");
  const [currentLanguage, setCurrentLanguage] = useState(initialLanguage || "");
  const [isLoading, setIsLoading] = useState(false);
  const [isExporting, setIsExporting] = useState(false);
  const [chatEnabled, setChatEnabled] = useState(true);
  const copy = repoUiText[uiLocale];

  // Initialization：From localStorage Read user preferences
  React.useEffect(() => {
    try {
      const stored = localStorage.getItem(`chat-enabled-${owner}-${repo}`);
      if (stored !== null) {
        setChatEnabled(stored === "true");
      }
    } catch {
      // localStorage Unavailable，Ignore
    }
  }, [owner, repo]);

  const toggleChat = React.useCallback(() => {
    setChatEnabled((prev) => {
      const next = !prev;
      try {
        localStorage.setItem(`chat-enabled-${owner}-${repo}`, String(next));
      } catch {
        // localStorage Unavailable，Ignore
      }
      return next;
    });
  }, [owner, repo]);

  // FrompathnameExtract current document path
  const currentDocPath = React.useMemo(() => {
    // pathnameFormat: /owner/repo/slug or /owner/repo/path/to/doc
    const encodedPrefix = `${repoBasePath}/`;
    if (pathname.startsWith(encodedPrefix)) {
      return pathname.slice(encodedPrefix.length);
    }

    const rawPrefix = `/${owner}/${repo}/`;
    if (pathname.startsWith(rawPrefix)) {
      return pathname.slice(rawPrefix.length);
    }
    return "";
  }, [pathname, owner, repo, repoBasePath]);

  // when URL When parameters change，Re-fetch data
  useEffect(() => {
    const branch = urlBranch || undefined;
    const lang = urlLang || undefined;
    
    // If no parameters specified，Use initial value
    if (!branch && !lang) {
      return;
    }

    // If parameters are the same as current state，No need to re-acquire
    if (branch === currentBranch && lang === currentLanguage) {
      return;
    }

    const fetchData = async () => {
      setIsLoading(true);
      try {
        const [treeData, branchesData] = await Promise.all([
          fetchRepoTree(owner, repo, branch, lang),
          fetchRepoBranches(owner, repo),
        ]);
        
        if (treeData.nodes.length > 0) {
          setNodes(treeData.nodes);
          setCurrentBranch(treeData.currentBranch || "");
          setCurrentLanguage(treeData.currentLanguage || "");
        }
        if (branchesData) {
          setBranches(branchesData);
        }
      } catch (error) {
        console.error("Failed to fetch tree data:", error);
      } finally {
        setIsLoading(false);
      }
    };

    fetchData();
  }, [urlBranch, urlLang, owner, repo, currentBranch, currentLanguage]);

  // Build query string - Prefer to use URL Parameter，Ensure links always stay current URL Parameter of
  const queryString = searchParams.toString();

  // Build mind map link
  const mindMapUrl = queryString 
    ? `${buildRepoMindMapPath(owner, repo)}?${queryString}`
    : buildRepoMindMapPath(owner, repo);

  // Export function processing
  const handleExport = async () => {
    if (isExporting) return;
    
    setIsExporting(true);
    try {
      const params = new URLSearchParams();
      if (currentBranch) params.set("branch", currentBranch);
      if (currentLanguage) params.set("lang", currentLanguage);
      
      const exportUrl = `/api/v1/repos/${encodeURIComponent(owner)}/${encodeURIComponent(repo)}/export${params.toString() ? `?${params.toString()}` : ""}`;
      
      const response = await fetch(exportUrl);
      if (!response.ok) {
        throw new Error(copy.exportDocs);
      }
      
      // Get file name
      const contentDisposition = response.headers.get("content-disposition");
      let fileName = `${owner}-${repo}-${currentBranch || "main"}-${currentLanguage || "zh"}.zip`;
      if (contentDisposition) {
        const fileNameMatch = contentDisposition.match(/filename[^;=\n]*=((['"]).*?\2|[^;\n]*)/);
        if (fileNameMatch?.[1]) {
          fileName = fileNameMatch[1].replace(/['"]/g, "");
        }
      }
      
      // Download file
      const blob = await response.blob();
      const url = window.URL.createObjectURL(blob);
      const a = document.createElement("a");
      a.href = url;
      a.download = fileName;
      document.body.appendChild(a);
      a.click();
      window.URL.revokeObjectURL(url);
      document.body.removeChild(a);
    } catch (error) {
      console.error("Export failed:", error);
      // Error prompts can be added here
    } finally {
      setIsExporting(false);
    }
  };

  const title = `${owner}/${repo}`;

  // Build the selector and action buttons at the top of the sidebar
  const sidebarBanner = (
    <div className="space-y-3">
      {branches && (
        <BranchLanguageSelector
          owner={owner}
          repo={repo}
          branches={branches}
          currentBranch={currentBranch}
          currentLanguage={currentLanguage}
        />
      )}
      <div className="space-y-2">
        <Link
          href={mindMapUrl}
          className="flex items-center gap-2 px-3 py-2 rounded-lg bg-blue-500/10 border border-blue-500/30 text-blue-700 dark:text-blue-300 hover:bg-blue-500/20 transition-colors"
        >
          <Network className="h-4 w-4" />
          <span className="font-medium text-sm">{copy.mindMap}</span>
        </Link>
        <button
          onClick={handleExport}
          disabled={isExporting}
          className="flex items-center gap-2 px-3 py-2 rounded-lg bg-green-500/10 border border-green-500/30 text-green-700 dark:text-green-300 hover:bg-green-500/20 transition-colors disabled:opacity-50 disabled:cursor-not-allowed w-full"
        >
          <Download className="h-4 w-4" />
            <span className="font-medium text-sm">
              {isExporting ? copy.exporting : copy.exportDocs}
            </span>
        </button>
        <button
          onClick={toggleChat}
          className={`flex items-center gap-2 px-3 py-2 rounded-lg border transition-colors w-full ${
            chatEnabled
              ? "bg-purple-500/10 border-purple-500/30 text-purple-700 dark:text-purple-300 hover:bg-purple-500/20"
              : "bg-gray-500/10 border-gray-500/30 text-gray-500 hover:bg-gray-500/20"
          }`}
        >
          {chatEnabled ? <MessageCircle className="h-4 w-4" /> : <MessageCircleOff className="h-4 w-4" />}
          <span className="font-medium text-sm">
            {chatEnabled ? "Chat On" : "Chat Off"}
          </span>
        </button>
	        <Link
	          href={`/${owner}/${repo}/blast-radius${queryString ? `?${queryString}` : ''}`}
	          className="flex items-center gap-2 px-3 py-2 rounded-lg bg-orange-500/10 border border-orange-500/30 text-orange-700 dark:text-orange-300 hover:bg-orange-500/20 transition-colors w-full"
	        >
	          <GitCompare className="h-4 w-4" />
	          <span className="font-medium text-sm">Blast Radius</span>
	        </Link>
      </div>
    </div>
  );

  return (
    <div className="min-h-screen bg-background">
      <div className="border-b border-border/70 bg-background/95 backdrop-blur">
        <div className="mx-auto flex max-w-7xl items-center gap-4 px-6 py-4">
          <Link
            href={buildRepoBasePath(owner, repo)}
            className="flex items-center gap-2 text-sm text-muted-foreground hover:text-foreground transition-colors"
          >
            <ArrowLeft className="h-4 w-4" />
            <span className="hidden sm:inline">{copy.wikiTitle}</span>
          </Link>
          <div>
            <div className="text-lg font-semibold">{title}</div>
          </div>
        </div>
      </div>

      <div className="mx-auto flex max-w-7xl flex-col gap-6 px-4 py-6 lg:flex-row lg:px-6">
        <aside className="w-full shrink-0 lg:sticky lg:top-6 lg:w-80 lg:self-start">
          <div className="rounded-xl border border-border/70 bg-card p-4 shadow-sm">
            {sidebarBanner}
            <div className="mt-4 border-t border-border/70 pt-4">
              <SidebarTree
                nodes={nodes}
                owner={owner}
                repo={repo}
                queryString={queryString}
                currentPath={currentDocPath}
              />
            </div>
          </div>
        </aside>

        <main className="min-w-0 flex-1">
          <div className="rounded-xl border border-border/70 bg-card p-4 shadow-sm sm:p-6">
            {isLoading ? (
              <div className="flex items-center justify-center py-20">
                <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-primary"></div>
              </div>
            ) : (
              children
            )}
          </div>
        </main>
      </div>

      {/* Document chat assistant floating ball */}
      <ChatAssistant
        context={{
          owner,
          repo,
          branch: currentBranch,
          language: currentLanguage,
          currentDocPath,
          catalogMenu: buildCatalogMenu(nodes),
        }}
        enabledOverride={chatEnabled}
      />
    </div>
  );
}
