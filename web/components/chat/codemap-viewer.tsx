"use client"

import * as React from "react"
import { useTheme } from "next-themes"
import { ChevronDown, ChevronRight, FileCode, Loader2, GitBranch } from "lucide-react"
import { cn } from "@/lib/utils"

interface MapFile {
  Path: string
  Summary: string
}

interface MapSection {
  name: string
  files: MapFile[]
}

interface CodemapCompleteData {
  status: "complete"
  title: string
  sections: MapSection[]
  mermaid: string
  sources: { path: string }[]
}

interface CodemapStartingData {
  status: "starting"
  message: string
}

type CodemapData = CodemapStartingData | CodemapCompleteData

function MermaidChart({ code }: { code: string }) {
  const { resolvedTheme } = useTheme()
  const isDark = resolvedTheme === "dark"
  const id = React.useId().replace(/:/g, "")
  const [svg, setSvg] = React.useState<string>("")
  const [error, setError] = React.useState(false)

  React.useEffect(() => {
    if (!code.trim()) return
    const diagramId = `codemap-mermaid-${id}`
    let cancelled = false

    async function render() {
      try {
        const mermaid = (await import("mermaid")).default
        mermaid.initialize({
          startOnLoad: false,
          theme: isDark ? "dark" : "default",
          securityLevel: "loose",
          suppressErrorRendering: true,
        })
        const { svg } = await mermaid.render(diagramId, code)
        if (!cancelled) setSvg(svg)
      } catch {
        if (!cancelled) setError(true)
      } finally {
        // Clean up any stray mermaid error elements injected into <body>
        document
          .querySelectorAll(`body > div[id^="${diagramId}"], body > svg[id^="${diagramId}"]`)
          .forEach((el) => el.remove())
      }
    }

    render()
    return () => { cancelled = true }
  }, [code, isDark, id])

  if (error || !code.trim()) return null

  if (!svg) {
    return (
      <div className="flex items-center justify-center rounded-lg border border-border bg-muted/30 p-6">
        <Loader2 className="h-4 w-4 animate-spin text-muted-foreground" />
      </div>
    )
  }

  return (
    <div
      className="overflow-auto rounded-lg border border-border bg-background p-4"
      dangerouslySetInnerHTML={{ __html: svg }}
    />
  )
}

function SectionTree({ sections }: { sections: MapSection[] }) {
  const [openSections, setOpenSections] = React.useState<Set<string>>(
    () => new Set(sections.slice(0, 3).map((s) => s.name))
  )

  function toggle(name: string) {
    setOpenSections((prev) => {
      const next = new Set(prev)
      if (next.has(name)) next.delete(name)
      else next.add(name)
      return next
    })
  }

  return (
    <div className="space-y-1">
      {sections.map((section) => {
        const open = openSections.has(section.name)
        return (
          <div key={section.name}>
            <button
              type="button"
              onClick={() => toggle(section.name)}
              className="flex w-full items-center gap-2 rounded px-2 py-1 text-left text-sm font-medium text-foreground hover:bg-muted/50"
            >
              {open ? (
                <ChevronDown className="h-3.5 w-3.5 shrink-0 text-muted-foreground" />
              ) : (
                <ChevronRight className="h-3.5 w-3.5 shrink-0 text-muted-foreground" />
              )}
              <GitBranch className="h-3.5 w-3.5 shrink-0 text-emerald-500" />
              <span>{section.name}</span>
              <span className="ml-auto text-xs text-muted-foreground">{section.files.length}</span>
            </button>
            {open && (
              <div className="ml-6 mt-0.5 space-y-0.5 border-l border-border pl-3">
                {section.files.map((file) => (
                  <div
                    key={file.Path}
                    className="flex items-center gap-2 rounded px-2 py-0.5 text-xs text-muted-foreground hover:text-foreground"
                  >
                    <FileCode className="h-3 w-3 shrink-0" />
                    <span className="truncate font-mono">{file.Path}</span>
                  </div>
                ))}
              </div>
            )}
          </div>
        )
      })}
    </div>
  )
}

export function CodemapViewer({ content }: { content: string }) {
  const [diagramOpen, setDiagramOpen] = React.useState(false)

  let data: CodemapData
  try {
    data = JSON.parse(content) as CodemapData
  } catch {
    return null
  }

  if (data.status === "starting") {
    return (
      <div className="flex items-center gap-2 rounded-lg border border-emerald-500/30 bg-emerald-500/5 px-3 py-2 text-sm text-emerald-600 dark:text-emerald-400">
        <Loader2 className="h-3.5 w-3.5 animate-spin" />
        <span>{data.message}</span>
      </div>
    )
  }

  const { title, sections, mermaid, sources } = data as CodemapCompleteData

  return (
    <div className="w-full overflow-hidden rounded-lg border border-emerald-500/30 bg-emerald-500/5">
      {/* Header */}
      <div className="flex items-center gap-2 border-b border-emerald-500/20 px-3 py-2">
        <GitBranch className="h-4 w-4 text-emerald-500" />
        <span className="text-sm font-medium text-emerald-700 dark:text-emerald-300">
          Codebase Map
        </span>
        {title && (
          <span className="truncate text-xs text-muted-foreground">— {title}</span>
        )}
      </div>

      <div className="p-3 space-y-3">
        {/* Section tree */}
        {sections && sections.length > 0 && (
          <SectionTree sections={sections} />
        )}

        {/* Mermaid diagram toggle */}
        {mermaid && (
          <div>
            <button
              type="button"
              onClick={() => setDiagramOpen((v) => !v)}
              className="flex items-center gap-1 text-xs text-muted-foreground hover:text-foreground"
            >
              {diagramOpen ? (
                <ChevronDown className="h-3.5 w-3.5" />
              ) : (
                <ChevronRight className="h-3.5 w-3.5" />
              )}
              <span>Dependency diagram</span>
            </button>
            {diagramOpen && <div className="mt-2"><MermaidChart code={mermaid} /></div>}
          </div>
        )}

        {/* Sources */}
        {sources && sources.length > 0 && (
          <div className="text-xs text-muted-foreground">
            <span className="font-medium">{sources.length} file{sources.length !== 1 ? "s" : ""} referenced</span>
          </div>
        )}
      </div>
    </div>
  )
}
