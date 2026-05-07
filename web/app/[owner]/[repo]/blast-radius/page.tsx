import { fetchRepoTree } from "@/lib/repository-api";
import { RepoShell } from "@/components/repo/repo-shell";
import { decodeRouteSegment } from "@/lib/repo-route";
import { cookies } from "next/headers";
import RouteProviders from "@/app/route-providers";
import { BlastRadiusClient } from "@/components/repo/blast-radius-client";

export const dynamic = "force-dynamic";

interface BlastRadiusPageProps {
  params: Promise<{
    owner: string;
    repo: string;
  }>;
  searchParams: Promise<{
    branch?: string;
    lang?: string;
  }>;
}

export default async function BlastRadiusPage({ params, searchParams }: BlastRadiusPageProps) {
  const { owner, repo } = await params;
  const resolvedSearchParams = await searchParams;
  const decodedOwner = decodeRouteSegment(owner);
  const decodedRepo = decodeRouteSegment(repo);
  const branch = resolvedSearchParams?.branch;
  const lang = resolvedSearchParams?.lang;

  const tree = await fetchRepoTree(decodedOwner, decodedRepo, branch, lang);

  if (!tree || !tree.exists || tree.statusName !== "Completed") {
    return null;
  }

  const cookieStore = await cookies();
  const uiLocale = cookieStore.get("NEXT_LOCALE")?.value === "zh" ? "zh" : "en";

  return (
    <RouteProviders>
      <RepoShell
        owner={decodedOwner}
        repo={decodedRepo}
        initialNodes={tree.nodes}
        initialBranch={tree.currentBranch}
        initialLanguage={tree.currentLanguage}
        uiLocale={uiLocale}
      >
        <BlastRadiusClient owner={decodedOwner} repo={decodedRepo} branch={branch} lang={lang} />
      </RepoShell>
    </RouteProviders>
  );
}
