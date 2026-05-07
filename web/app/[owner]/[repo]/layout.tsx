import React from "react";
import { fetchRepoTree, fetchRepoBranches, checkGitHubRepo } from "@/lib/repository-api";
import { RepoShell } from "@/components/repo/repo-shell";
import { RepositoryProcessingStatus } from "@/components/repo/repository-processing-status";
import { RepositoryNotFound } from "@/components/repo/repository-not-found";
import { decodeRouteSegment } from "@/lib/repo-route";
import { cookies } from "next/headers";
import RouteProviders from "@/app/route-providers";

// Disable cache
export const dynamic = "force-dynamic";

interface RepoLayoutProps {
  children: React.ReactNode;
  params: Promise<{
    owner: string;
    repo: string;
  }>;
}

async function getTreeData(owner: string, repo: string) {
  try {
    const tree = await fetchRepoTree(owner, repo);
    return tree;
  } catch {
    return null;
  }
}

async function getBranchesData(owner: string, repo: string) {
  try {
    const branches = await fetchRepoBranches(owner, repo);
    return branches;
  } catch {
    return null;
  }
}

async function getGitHubInfo(owner: string, repo: string) {
  try {
    return await checkGitHubRepo(owner, repo);
  } catch {
    return null;
  }
}

export default async function RepoLayout({ children, params }: RepoLayoutProps) {
  const { owner, repo } = await params;
  const decodedOwner = decodeRouteSegment(owner);
  const decodedRepo = decodeRouteSegment(repo);
  
  const tree = await getTreeData(decodedOwner, decodedRepo);

  let content: React.ReactNode;

  // APIRequest failed or repository does not exist，Check / InspectGitHub
  if (!tree || !tree.exists) {
    const gitHubInfo = await getGitHubInfo(decodedOwner, decodedRepo);
    content = <RepositoryNotFound owner={decodedOwner} repo={decodedRepo} gitHubInfo={gitHubInfo} />;
  }
  // Repository is processing or waiting for processing
  else if (tree.statusName === "Pending" || tree.statusName === "Processing" || tree.statusName === "Failed") {
    content = (
      <RepositoryProcessingStatus
        owner={decodedOwner}
        repo={decodedRepo}
        status={tree.statusName}
      />
    );
  }
  // Repository completed but no documents - show GitHub link
  else if (tree.nodes.length === 0) {
    const gitHubInfo = await getGitHubInfo(decodedOwner, decodedRepo);
    content = <RepositoryNotFound owner={decodedOwner} repo={decodedRepo} gitHubInfo={gitHubInfo} />;
  }
  else {
    // Get branch and language data
    const branches = await getBranchesData(decodedOwner, decodedRepo);
    const cookieStore = await cookies();
    const uiLocale = cookieStore.get("NEXT_LOCALE")?.value === "zh" ? "zh" : "en";

    return (
      <RepoShell
        owner={decodedOwner}
        repo={decodedRepo}
        initialNodes={tree.nodes}
        initialBranches={branches ?? undefined}
        initialBranch={tree.currentBranch}
        initialLanguage={tree.currentLanguage}
        uiLocale={uiLocale}
      >
        {children}
      </RepoShell>
    );
  }

  // For non-ready states, wrap content in RouteProviders
  return (
    <RouteProviders>
      {content}
    </RouteProviders>
  );
}
