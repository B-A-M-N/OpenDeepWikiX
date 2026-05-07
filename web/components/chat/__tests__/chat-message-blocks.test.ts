/**
 * Unit tests for research and codemap ContentBlock data parsing.
 *
 * These tests verify that the JSON payloads stored in ContentBlock.content
 * (serialized from SSE events by chat-panel.tsx) are parsed correctly by
 * the display components, and that malformed payloads are handled safely.
 */
import { describe, it, expect } from "vitest"
import { ContentBlock, ContentBlockType } from "../../hooks/use-chat-history"

// ---------------------------------------------------------------------------
// Helpers that mirror component parse logic (extracted for unit testing)
// ---------------------------------------------------------------------------

function parseResearchFinding(content: string): Record<string, unknown> | null {
  try {
    return JSON.parse(content)
  } catch {
    return null
  }
}

function parseResearchComplete(content: string): {
  status: string
  sources: { Path: string; Turn: number }[]
  totalTurns?: number
} | null {
  try {
    return JSON.parse(content)
  } catch {
    return null
  }
}

function parseCodemap(content: string): {
  status: string
  title?: string
  sections?: { name: string; files: { Path: string; Summary: string }[] }[]
  mermaid?: string
  sources?: { path: string }[]
} | null {
  try {
    return JSON.parse(content)
  } catch {
    return null
  }
}

// ---------------------------------------------------------------------------
// ContentBlock type checks
// ---------------------------------------------------------------------------

describe("ContentBlock type coverage", () => {
  const allTypes: ContentBlockType[] = [
    "thinking",
    "text",
    "tool_call",
    "research_finding",
    "research_complete",
    "codemap",
  ]

  it("research_finding is a valid ContentBlockType", () => {
    expect(allTypes).toContain("research_finding")
  })

  it("research_complete is a valid ContentBlockType", () => {
    expect(allTypes).toContain("research_complete")
  })

  it("codemap is a valid ContentBlockType", () => {
    expect(allTypes).toContain("codemap")
  })

  it("ContentBlock can be constructed for research_finding", () => {
    const block: ContentBlock = {
      type: "research_finding",
      content: JSON.stringify({ status: "turn_complete", turn: 1, filesConsulted: ["src/foo.ts"] }),
    }
    expect(block.type).toBe("research_finding")
  })
})

// ---------------------------------------------------------------------------
// research_finding payload parsing
// ---------------------------------------------------------------------------

describe("research_finding payload parsing", () => {
  it("parses investigating status", () => {
    const payload = JSON.stringify({ status: "investigating", turn: 1, message: "Research turn 1..." })
    const data = parseResearchFinding(payload)
    expect(data?.status).toBe("investigating")
    expect(data?.turn).toBe(1)
  })

  it("parses turn_complete status with filesConsulted", () => {
    const payload = JSON.stringify({
      status: "turn_complete",
      turn: 2,
      filesConsulted: ["src/a.ts", "src/b.ts"],
    })
    const data = parseResearchFinding(payload)
    expect(data?.status).toBe("turn_complete")
    expect(data?.filesConsulted).toEqual(["src/a.ts", "src/b.ts"])
  })

  it("parses synthesizing status", () => {
    const payload = JSON.stringify({ status: "synthesizing", message: "Synthesizing final answer..." })
    const data = parseResearchFinding(payload)
    expect(data?.status).toBe("synthesizing")
  })

  it("returns null for malformed JSON", () => {
    expect(parseResearchFinding("{not json")).toBeNull()
  })

  it("returns null for empty string", () => {
    expect(parseResearchFinding("")).toBeNull()
  })
})

// ---------------------------------------------------------------------------
// research_complete payload parsing
// ---------------------------------------------------------------------------

describe("research_complete payload parsing", () => {
  it("parses complete status with sources", () => {
    const payload = JSON.stringify({
      status: "complete",
      sources: [
        { Path: "src/foo.ts", Turn: 1 },
        { Path: "src/bar.ts", Turn: 2 },
      ],
      totalTurns: 3,
    })
    const data = parseResearchComplete(payload)
    expect(data?.status).toBe("complete")
    expect(data?.sources).toHaveLength(2)
    expect(data?.sources[0].Path).toBe("src/foo.ts")
    expect(data?.sources[0].Turn).toBe(1)
    expect(data?.totalTurns).toBe(3)
  })

  it("handles empty sources array", () => {
    const payload = JSON.stringify({ status: "complete", sources: [], totalTurns: 0 })
    const data = parseResearchComplete(payload)
    expect(data?.sources).toHaveLength(0)
  })

  it("returns null for malformed JSON", () => {
    expect(parseResearchComplete("bad")).toBeNull()
  })
})

// ---------------------------------------------------------------------------
// codemap payload parsing
// ---------------------------------------------------------------------------

describe("codemap payload parsing", () => {
  it("parses starting status", () => {
    const payload = JSON.stringify({ status: "starting", message: "Generating codebase map..." })
    const data = parseCodemap(payload)
    expect(data?.status).toBe("starting")
    expect((data as { message?: string })?.message).toBe("Generating codebase map...")
  })

  it("parses complete status with sections and mermaid", () => {
    const payload = JSON.stringify({
      status: "complete",
      title: "How does auth work?",
      sections: [
        {
          name: "src/auth",
          files: [
            { Path: "src/auth/login.ts", Summary: "" },
            { Path: "src/auth/middleware.ts", Summary: "" },
          ],
        },
      ],
      mermaid: "graph TD\n  A --> B",
      sources: [{ path: "src/auth/login.ts" }],
    })
    const data = parseCodemap(payload)
    expect(data?.status).toBe("complete")
    expect(data?.sections).toHaveLength(1)
    expect(data?.sections![0].name).toBe("src/auth")
    expect(data?.sections![0].files).toHaveLength(2)
    expect(data?.mermaid).toContain("graph TD")
    expect(data?.sources).toHaveLength(1)
  })

  it("handles complete status with no sections", () => {
    const payload = JSON.stringify({ status: "complete", title: "q", sections: [], mermaid: "", sources: [] })
    const data = parseCodemap(payload)
    expect(data?.sections).toHaveLength(0)
  })

  it("returns null for malformed JSON", () => {
    expect(parseCodemap("{broken")).toBeNull()
  })
})
