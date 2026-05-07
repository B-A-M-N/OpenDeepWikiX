/**
 * GitHub Trending API Client (frontend-only)
 * Uses GitHub Search API as a proxy for "trending" repos.
 */

export interface TrendingRepository {
  id: string;
  name: string;
  fullName: string;
  description: string | null;
  url: string;
  stars: number;
  forks: number;
  language: string | null;
  owner: string;
  repo: string;
}

export interface TrendingResponse {
  items: TrendingRepository[];
  totalCount: number;
}

const GITHUB_API = "https://api.github.com";

/**
 * Get trending repositories from GitHub Search API.
 * "Trending" = recently created/updated repos with high star velocity.
 */
export async function getTrendingRepos(
  language?: string,
  since?: string, // e.g. "weekly", "monthly", "daily"
  limit: number = 20
): Promise<TrendingResponse> {
  const params = new URLSearchParams();

  // Build search query
  const sinceDate = getSinceDate(since);
  let query = `stars:>100`;
  if (language) query += ` language:${language}`;
  if (sinceDate) query += ` created:>=${sinceDate}`;

  params.set("q", query);
  params.set("sort", "stars");
  params.set("order", "desc");
  params.set("per_page", Math.min(limit, 100).toString());

  const url = `${GITHUB_API}/search/repositories?${params.toString()}`;

  const response = await fetch(url, {
    headers: {
      "Accept": "application/vnd.github.v3+json",
      "User-Agent": "OpenDeepWikiX",
    },
    cache: "no-store",
  });

  if (!response.ok) {
    throw new Error(`GitHub API error: ${response.status} ${response.statusText}`);
  }

  const data = await response.json();

  const items: TrendingRepository[] = (data.items || []).map((item: any) => ({
    id: item.id.toString(),
    name: item.name,
    fullName: item.full_name,
    description: item.description,
    url: item.html_url,
    stars: item.stargazers_count,
    forks: item.forks_count,
    language: item.language,
    owner: item.owner.login,
    repo: item.name,
  }));

  return {
    items,
    totalCount: data.total_count || 0,
  };
}

/**
 * Get available languages for the dropdown.
 */
export async function getTrendingLanguages(): Promise<string[]> {
  // Common programming languages for trending
  return [
    "TypeScript",
    "Python",
    "JavaScript",
    "Rust",
    "Go",
    "Java",
    "C++",
    "C",
    "C#",
    "Ruby",
    "PHP",
    "Swift",
    "Kotlin",
    "Dart",
    "Shell",
    "Scala",
    "R",
  ];
}

/**
 * Search repositories on GitHub with a custom query.
 * Use this for the "Explore" tab to let users search freely.
 */
export async function searchRepositories(
  query: string,
  language?: string,
  sort: "stars" | "forks" | "updated" = "stars",
  limit: number = 20
): Promise<TrendingResponse> {
  const params = new URLSearchParams();

  let q = query.trim();
  if (!q) q = "stars:>1";
  if (language) q += ` language:${language}`;

  params.set("q", q);
  params.set("sort", sort);
  params.set("order", "desc");
  params.set("per_page", Math.min(limit, 100).toString());

  const url = `${GITHUB_API}/search/repositories?${params.toString()}`;

  const response = await fetch(url, {
    headers: {
      "Accept": "application/vnd.github.v3+json",
      "User-Agent": "OpenDeepWikiX",
    },
    cache: "no-store",
  });

  if (!response.ok) {
    throw new Error(`GitHub API error: ${response.status} ${response.statusText}`);
  }

  const data = await response.json();

  const items: TrendingRepository[] = (data.items || []).map((item: any) => ({
    id: item.id.toString(),
    name: item.name,
    fullName: item.full_name,
    description: item.description,
    url: item.html_url,
    stars: item.stargazers_count,
    forks: item.forks_count,
    language: item.language,
    owner: item.owner.login,
    repo: item.name,
  }));

  return {
    items,
    totalCount: data.total_count || 0,
  };
}

function getSinceDate(since?: string): string | null {
  const now = new Date();
  switch (since) {
    case "daily":
      now.setDate(now.getDate() - 1);
      break;
    case "weekly":
      now.setDate(now.getDate() - 7);
      break;
    case "monthly":
      now.setMonth(now.getMonth() - 1);
      break;
    default:
      // Default: last 30 days for "trending"
      now.setDate(now.getDate() - 30);
  }
  return now.toISOString().split("T")[0];
}
