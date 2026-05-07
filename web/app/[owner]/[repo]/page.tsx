import { permanentRedirect } from "next/navigation";
import { fetchRepoTree } from "@/lib/repository-api";
import { DocNotFound } from "@/components/repo/doc-not-found";
import { buildRepoDocPath, decodeRouteSegment } from "@/lib/repo-route";

interface RepoIndexProps {
  params: Promise<{
    owner: string;
    repo: string;
  }>;
}

async function getTreeData(owner: string, repo: string) {
  try {
    return await fetchRepoTree(owner, repo);
  } catch {
    return null;
  }
}

export default async function RepoIndex({ params }: RepoIndexProps) {
  const { owner, repo } = await params;
  const decodedOwner = decodeRouteSegment(owner);
  const decodedRepo = decodeRouteSegment(repo);
  
  const tree = await getTreeData(decodedOwner, decodedRepo);
  
  // APIError，layoutWill process
  if (!tree) {
    return null;
  }
  
  // Repository does not exist，layoutWill process
  if (!tree.exists) {
    return null;
  }

  // Repository is in process、Waiting for processing or failure，layoutWill process display
  if (tree.statusName !== "Completed") {
    return null;
  }

  // Has default document，Redirect
  if (tree.defaultSlug) {
    permanentRedirect(buildRepoDocPath(decodedOwner, decodedRepo, tree.defaultSlug));
  }

  // No default doc but directory exists，Show hint
  if (tree.nodes.length > 0) {
    return (
      <div className="mx-auto max-w-4xl">
        <DocNotFound slug="" />
      </div>
    );
  }

  // Empty repository，layoutWill process
  return null;
}
