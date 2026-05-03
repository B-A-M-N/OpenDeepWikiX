"use client"

import * as React from "react"
import { useTranslations } from "next-intl"
import { MessageCircle, X } from "lucide-react"
import { cn } from "@/lib/utils"

/**
 * Floating ball component properties
 */
export interface FloatingBallProps {
  /** Whether it is enabled */
  enabled: boolean
  /** Custom iconURL */
  iconUrl?: string
  /** Whether currently expanded */
  isOpen: boolean
  /** Toggle Expand/Collapse callback */
  onToggle: () => void
  /** Custom class name */
  className?: string
}

/**
 * Floating ball component
 * 
 * Round button fixed at the bottom right of the page，Click to expand dialogue panel
 * 
 * Requirements: 1.1, 1.2, 1.3, 1.4, 1.5
 */
export function FloatingBall({
  enabled,
  iconUrl,
  isOpen,
  onToggle,
  className,
}: FloatingBallProps) {
  const t = useTranslations("chat")
  
  // If function is not enabled，Do not show floating ball
  if (!enabled) {
    return null
  }

  return (
    <button
      type="button"
      onClick={onToggle}
      className={cn(
        // Basic style
        "fixed z-50 flex items-center justify-center",
        "w-14 h-14 rounded-full",
        "bg-primary text-primary-foreground",
        "shadow-lg",
        // Position：Bottom right corner
        "right-6 bottom-6",
        // Transition animation
        "transition-all duration-200 ease-in-out",
        // hoverEffect：Zoom In1.1Times
        "hover:scale-110",
        // Click effect
        "active:scale-95",
        // Focus style
        "focus:outline-none focus:ring-2 focus:ring-primary focus:ring-offset-2",
        className
      )}
      aria-label={isOpen ? t("panel.close") : t("assistant.title")}
      aria-expanded={isOpen}
    >
      {isOpen ? (
        // Expand state shows close icon
        <X className="h-6 w-6" />
      ) : iconUrl ? (
        // Custom icon
        <img
          src={iconUrl}
          alt={t("assistant.title")}
          className="h-8 w-8 rounded-full object-cover"
        />
      ) : (
        // Default message icon
        <MessageCircle className="h-6 w-6" />
      )}
    </button>
  )
}
