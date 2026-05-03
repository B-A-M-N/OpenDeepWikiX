export interface RepoTreeNode {
  title: string;
  slug: string;
  children: RepoTreeNode[];
}

export interface RepoTreeResponse {
  owner: string;
  repo: string;
  defaultSlug: string;
  nodes: RepoTreeNode[];
  status: number;
  statusName: RepositoryStatus;
  exists: boolean;
  currentBranch: string;
  currentLanguage: string;
}

export interface RepoBranchesResponse {
  branches: BranchItem[];
  languages: string[];
  defaultBranch: string;
  defaultLanguage: string;
}

export interface BranchItem {
  name: string;
  languages: string[];
}

// Git platform branches response (from GitHub/Gitee/GitLab API)
export interface GitBranchesResponse {
  branches: GitBranchItem[];
  defaultBranch: string | null;
  isSupported: boolean;
}

export interface GitBranchItem {
  name: string;
  isDefault: boolean;
}

export type RepositorySourceType = "Git" | "Archive" | "LocalDirectory";

export interface RepoDocResponse {
  exists: boolean;
  slug: string;
  content: string;
  sourceFiles: string[];
}

export interface RepoHeading {
  id: string;
  text: string;
  level: number;
}

// Repository submission and list types
export type RepositoryStatus = "Pending" | "Processing" | "Completed" | "Failed";

export interface RepositorySubmitRequest {
  gitUrl: string;
  repoName: string;
  orgName: string;
  authAccount?: string;
  authPassword?: string;
  branchName: string;
  languageCode: string;
  isPublic: boolean;
}

export interface ArchiveRepositorySubmitRequest {
  repoName: string;
  orgName: string;
  branchName: string;
  languageCode: string;
  isPublic: boolean;
  archive: File;
}

export interface LocalDirectoryRepositorySubmitRequest {
  repoName: string;
  orgName: string;
  localPath: string;
  branchName: string;
  languageCode: string;
  isPublic: boolean;
}

export interface RepositoryItemResponse {
  id: string;
  orgName: string;
  repoName: string;
  gitUrl: string;
  sourceType: RepositorySourceType;
  sourceTypeName: RepositorySourceType;
  sourceLocation: string;
  status: number;
  statusName: RepositoryStatus;
  isPublic: boolean;
  hasPassword: boolean;  // Add：Whether a password is set，Used to determine if it can be set to private
  createdAt: string;
  updatedAt?: string;
  starCount?: number;
  forkCount?: number;
  primaryLanguage?: string;
}

export interface RepositoryListResponse {
  items: RepositoryItemResponse[];
  total: number;
}

// Visibility update types for private repository management
export interface UpdateVisibilityRequest {
  repositoryId: string;
  isPublic: boolean;
}

export interface UpdateVisibilityResponse {
  id: string;
  isPublic: boolean;
  success: boolean;
  errorMessage?: string;
}

// Processing log types
export type ProcessingStep = "Workspace" | "Catalog" | "Content" | "Complete";

// Mind Map Status
export type MindMapStatus = "Pending" | "Processing" | "Completed" | "Failed";

// Mind map status mapping from number to string
export const MindMapStatusMap: Record<number, MindMapStatus> = {
  0: "Pending",
  1: "Processing",
  2: "Completed",
  3: "Failed",
};

// Mind Map Response
export interface MindMapResponse {
  owner: string;
  repo: string;
  branch: string;
  language: string;
  status: number;
  statusName: MindMapStatus;
  content: string | null;
}

// Mind map node（Parsed structure）
export interface MindMapNode {
  title: string;
  filePath?: string;
  level: number;
  children: MindMapNode[];
}

// Step number to string mapping
export const ProcessingStepMap: Record<number, ProcessingStep> = {
  0: "Workspace",
  1: "Catalog",
  2: "Content",
  3: "Complete",
};

export interface ProcessingLogItem {
  id: string;
  step: number;
  stepName: ProcessingStep;
  message: string;
  isAiOutput: boolean;
  toolName?: string;
  createdAt: string;
}

export interface ProcessingLogResponse {
  status: number;
  statusName: RepositoryStatus;
  currentStep: number;
  currentStepName: ProcessingStep;
  totalDocuments: number;
  completedDocuments: number;
  startedAt: string | null;
  logs: ProcessingLogItem[];
}

// GitHub repo check response
export interface GitRepoCheckResponse {
  exists: boolean;
  name: string | null;
  description: string | null;
  defaultBranch: string | null;
  starCount: number;
  forkCount: number;
  language: string | null;
  avatarUrl: string | null;
  isPrivate: boolean;
  gitUrl: string | null;
}
