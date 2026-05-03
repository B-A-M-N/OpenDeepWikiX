/**
 * User application API Client
 * 
 * Implement applicationCRUD、Statistical query、Log queryAPICall
 * Requirements: 12.6, 15.6, 16.3
 */

import { api } from './api-client'

// ==================== App-related types ====================

/**
 * Create application request
 */
export interface CreateChatAppDto {
  name: string
  description?: string
  iconUrl?: string
  enableDomainValidation: boolean
  allowedDomains?: string[]
  providerType: string
  apiKey?: string
  baseUrl?: string
  availableModels?: string[]
  defaultModel?: string
  rateLimitPerMinute?: number
}

/**
 * Update application request
 */
export interface UpdateChatAppDto {
  name?: string
  description?: string
  iconUrl?: string
  enableDomainValidation?: boolean
  allowedDomains?: string[]
  providerType?: string
  apiKey?: string
  baseUrl?: string
  availableModels?: string[]
  defaultModel?: string
  rateLimitPerMinute?: number
  isActive?: boolean
}

/**
 * App Response
 */
export interface ChatAppDto {
  id: string
  userId: string
  name: string
  description?: string
  iconUrl?: string
  appId: string
  appSecret?: string
  enableDomainValidation: boolean
  allowedDomains: string[]
  providerType: string
  apiKey?: string
  baseUrl?: string
  availableModels: string[]
  defaultModel?: string
  rateLimitPerMinute?: number
  isActive: boolean
  createdAt: string
  updatedAt?: string
}

// ==================== Statistics related types ====================

/**
 * Daily statistics
 */
export interface AppStatisticsDto {
  appId: string
  date: string
  requestCount: number
  inputTokens: number
  outputTokens: number
}

/**
 * Aggregate statistical data
 */
export interface AggregatedStatisticsDto {
  appId: string
  startDate: string
  endDate: string
  totalRequests: number
  totalInputTokens: number
  totalOutputTokens: number
  dailyStatistics: AppStatisticsDto[]
}

// ==================== Question record related types ====================

/**
 * Question Record
 */
export interface ChatLogDto {
  id: string
  appId: string
  userIdentifier?: string
  question: string
  answerSummary?: string
  inputTokens: number
  outputTokens: number
  modelUsed?: string
  sourceDomain?: string
  createdAt: string
}

/**
 * Paginated question record response
 */
export interface PaginatedChatLogsDto {
  items: ChatLogDto[]
  totalCount: number
  page: number
  pageSize: number
  totalPages: number
}

/**
 * Question record query parameters
 */
export interface ChatLogQueryParams {
  startDate?: string
  endDate?: string
  keyword?: string
  page?: number
  pageSize?: number
}

// ==================== App CRUD API ====================

/**
 * Get application list for current user
 */
export async function getUserApps(): Promise<ChatAppDto[]> {
  return api.get<ChatAppDto[]>('/api/v1/apps')
}

/**
 * Create new application
 */
export async function createApp(dto: CreateChatAppDto): Promise<ChatAppDto> {
  return api.post<ChatAppDto>('/api/v1/apps', dto)
}

/**
 * Get application details
 */
export async function getAppById(id: string): Promise<ChatAppDto> {
  return api.get<ChatAppDto>(`/api/v1/apps/${id}`)
}

/**
 * Update application
 */
export async function updateApp(id: string, dto: UpdateChatAppDto): Promise<ChatAppDto> {
  return api.put<ChatAppDto>(`/api/v1/apps/${id}`, dto)
}

/**
 * Delete application
 */
export async function deleteApp(id: string): Promise<void> {
  return api.delete<void>(`/api/v1/apps/${id}`)
}

/**
 * Regenerate application key
 */
export async function regenerateAppSecret(id: string): Promise<{ appSecret: string }> {
  return api.post<{ appSecret: string }>(`/api/v1/apps/${id}/regenerate-secret`)
}

// ==================== Statistics API ====================

/**
 * Get application statistical data
 */
export async function getAppStatistics(
  id: string,
  startDate?: string,
  endDate?: string
): Promise<AggregatedStatisticsDto> {
  const params = new URLSearchParams()
  if (startDate) params.append('startDate', startDate)
  if (endDate) params.append('endDate', endDate)
  
  const queryString = params.toString()
  const url = `/api/v1/apps/${id}/statistics${queryString ? `?${queryString}` : ''}`
  
  return api.get<AggregatedStatisticsDto>(url)
}

// ==================== Question Record API ====================

/**
 * Get application question history
 */
export async function getAppLogs(
  id: string,
  params?: ChatLogQueryParams
): Promise<PaginatedChatLogsDto> {
  const searchParams = new URLSearchParams()
  
  if (params?.startDate) searchParams.append('startDate', params.startDate)
  if (params?.endDate) searchParams.append('endDate', params.endDate)
  if (params?.keyword) searchParams.append('keyword', params.keyword)
  if (params?.page) searchParams.append('page', params.page.toString())
  if (params?.pageSize) searchParams.append('pageSize', params.pageSize.toString())
  
  const queryString = searchParams.toString()
  const url = `/api/v1/apps/${id}/logs${queryString ? `?${queryString}` : ''}`
  
  return api.get<PaginatedChatLogsDto>(url)
}

// ==================== Helper functions ====================

/**
 * Model provider type
 */
export const PROVIDER_TYPES = [
  { value: 'OpenAI', label: 'OpenAI' },
  { value: 'OpenAIResponses', label: 'OpenAI Responses' },
  { value: 'Anthropic', label: 'Anthropic' },
] as const

export type ProviderType = typeof PROVIDER_TYPES[number]['value']

/**
 * Format date as ISO String（Date part only）
 */
export function formatDateForApi(date: Date): string {
  return date.toISOString().split('T')[0]
}

/**
 * Get default date range（Recent30Day）
 */
export function getDefaultDateRange(): { startDate: string; endDate: string } {
  const endDate = new Date()
  const startDate = new Date()
  startDate.setDate(startDate.getDate() - 30)
  
  return {
    startDate: formatDateForApi(startDate),
    endDate: formatDateForApi(endDate),
  }
}
