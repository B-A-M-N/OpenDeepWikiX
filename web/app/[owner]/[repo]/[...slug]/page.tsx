import { fetchRepoDoc } from "@/lib/repository-api";
import { extractHeadings } from "@/lib/markdown";
import { MarkdownRenderer } from "@/components/repo/markdown-renderer";
import { DocNotFound } from "@/components/repo/doc-not-found";
import { SourceFiles } from "@/components/repo/source-files";
import { decodeRouteSegment } from "@/lib/repo-route";
import { cookies } from "next/headers";

interface RepoDocPageProps {
  params: Promise<{
    owner: string;
    repo: string;
    slug: string[];
  }>;
  searchParams: Promise<{
    branch?: string;
    lang?: string;
  }>;
}

async function getDocData(owner: string, repo: string, slug: string, branch?: string, lang?: string) {
  try {
    const doc = await fetchRepoDoc(owner, repo, slug, branch, lang);
    if (!doc.exists) {
      return null;
    }
    const headings = extractHeadings(doc.content, 3);
    return { doc, headings };
  } catch {
    return null;
  }
}

export default async function RepoDocPage({ params, searchParams }: RepoDocPageProps) {
  const { owner, repo, slug: slugParts } = await params;
  const decodedOwner = decodeRouteSegment(owner);
  const decodedRepo = decodeRouteSegment(repo);
  const resolvedSearchParams = await searchParams;
  const branch = resolvedSearchParams?.branch;
  const lang = resolvedSearchParams?.lang;
  const slug = slugParts.join("/");

  const data = await getDocData(decodedOwner, decodedRepo, slug, branch, lang);
  
  // Document does not exist，But keep the sidebar（BylayoutProvide）
  if (!data) {
    return (
      <div className="mx-auto max-w-4xl">
        <DocNotFound slug={slug} />
      </div>
    );
  }

  const { doc, headings } = data;
  const cookieStore = await cookies();
  const locale = cookieStore.get("NEXT_LOCALE")?.value === "zh" ? "zh" : "en";
  const repoCopy = locale === "en"
    ? { tableOfContents: "Table of Contents" }
    : { tableOfContents: "Directory / Catalog / Table of Contents" };

  return (
    <div className="mx-auto flex max-w-6xl flex-col gap-8 xl:flex-row">
      <article className="min-w-0 flex-1">
        <MarkdownRenderer content={doc.content} language={locale} />
        <SourceFiles 
          files={doc.sourceFiles || []} 
          branch={branch}
        />
      </article>
      {headings.length > 0 && (
        <aside className="xl:w-64 xl:shrink-0">
          <div className="rounded-xl border border-border/70 bg-muted/20 p-4 xl:sticky xl:top-6">
            <div className="mb-3 text-sm font-semibold">{repoCopy.tableOfContents}</div>
            <nav className="space-y-2">
              {headings.map((heading) => (
                <a
                  key={heading.id}
                  href={`#${heading.id}`}
                  className="block text-sm text-muted-foreground hover:text-foreground"
                  style={{ paddingLeft: `${(heading.level - 1) * 12}px` }}
                >
                  {heading.text}
                </a>
              ))}
            </nav>
          </div>
        </aside>
      )}
    </div>
  );
}
