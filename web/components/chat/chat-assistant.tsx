"use client"

import * as React from "react"
import { useTranslations } from "next-intl"
import { FloatingBall } from "./floating-ball"
import { ChatPanel } from "./chat-panel"
import { getChatConfig, DocContext, CatalogItem } from "@/lib/chat-api"

/**
 * Chat assistant attributes
 */
export interface ChatAssistantProps {
  /** Document Context */
  context: DocContext
  /** AppID（Embedding mode） */
  appId?: string
  /** Custom iconURL */
  iconUrl?: string
  /** User-level enablement override（localStorage Switch），undefined Use server-side configuration when... */
  enabledOverride?: boolean
}

/**
 * Chat assistant component
 * 
 * Integrate floating ball and chat panel，Management expand/Collapsed state
 * 
 * Requirements: 1.1, 1.2, 1.3, 1.4, 1.5, 5.1, 5.2
 */
export function ChatAssistant({
  context,
  appId,
  iconUrl,
  enabledOverride,
}: ChatAssistantProps) {
  const t = useTranslations("chat")
  const [isOpen, setIsOpen] = React.useState(false)
  const [isEnabled, setIsEnabled] = React.useState(false)
  const [isLoading, setIsLoading] = React.useState(true)

  // Load configuration and check if enabled
  React.useEffect(() => {
    const checkEnabled = async () => {
      try {
        const config = await getChatConfig()
        // enabledOverride Priority，Otherwise use server-side configuration
        setIsEnabled(enabledOverride ?? config.isEnabled)
      } catch (err) {
        console.warn(t("assistant.loadConfigFailed"), err)
        // Default to enabled when configuration interface is unavailable，Let users try chatting
        // If backend truly does not support_chat_，Model request returns explicit error
        setIsEnabled(enabledOverride ?? true)
      } finally {
        setIsLoading(false)
      }
    }

    checkEnabled()
  }, [enabledOverride])

  const handleToggle = React.useCallback(() => {
    setIsOpen(prev => !prev)
  }, [])

  const handleClose = React.useCallback(() => {
    setIsOpen(false)
  }, [])

  // Not displayed while loading
  if (isLoading) {
    return null
  }

  return (
    <>
      <FloatingBall
        enabled={isEnabled}
        iconUrl={iconUrl}
        isOpen={isOpen}
        onToggle={handleToggle}
      />
      <ChatPanel
        isOpen={isOpen}
        onClose={handleClose}
        context={context}
        appId={appId}
      />
    </>
  )
}

/**
 * FromRepoTreeNodeBuildCatalogItem
 */
export interface RepoTreeNode {
  title: string
  slug: string
  children?: RepoTreeNode[]
}

export function buildCatalogMenu(nodes: RepoTreeNode[]): CatalogItem[] {
  return nodes.map(node => ({
    title: node.title,
    path: node.slug,
    children: node.children ? buildCatalogMenu(node.children) : undefined,
  }))
}
