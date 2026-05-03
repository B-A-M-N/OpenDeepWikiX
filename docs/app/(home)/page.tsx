import Link from 'next/link';
import {
  Zap,
  Globe,
  GitBranch,
  Puzzle,
  Brain,
  Plug,
  ArrowRight,
  Terminal,
  Settings,
  Rocket,
} from 'lucide-react';

const features = [
  {
    icon: Zap,
    title: 'Quick Conversion',
    description:
      'Use AI Driven Analysis，In a few minutes, any GitHub、GitLab or Gitee Repository converted to comprehensive wiki。',
  },
  {
    icon: Globe,
    title: 'Multi-language support',
    description:
      'Generate documentation in multiple languages for global teams using built-in translation support。',
  },
  {
    icon: GitBranch,
    title: 'Code structure diagram',
    description:
      'Use Mermaid Automatically generate architecture diagrams and code structure visualization。',
  },
  {
    icon: Puzzle,
    title: 'Custom model support',
    description:
      'Use OpenAI、Azure OpenAI、Anthropic or any compatible API Provider performs wiki Generate。',
  },
  {
    icon: Brain,
    title: 'AI Intelligent analysis',
    description:
      'Use / Utilize Semantic Kernel Perform intelligent code analysis、Directory generation and content creation。',
  },
  {
    icon: Plug,
    title: 'MCP Protocol',
    description:
      'Via Model Context Protocol（MCP）Use Streamable HTTP or SSE Mode and AI Tool integration。',
  },
];

const steps = [
  {
    number: 1,
    icon: Terminal,
    title: 'Clone and configure',
    description: 'Clone the repository and set your in environment variables AI Provider API Key。',
    code: 'git clone https://github.com/AIDotNet/OpenDeepWiki.git',
  },
  {
    number: 2,
    icon: Settings,
    title: 'Use Docker Start / Startup',
    description: 'Use Docker Compose One command to start the backend API And frontend。',
    code: 'docker compose up -d',
  },
  {
    number: 3,
    icon: Rocket,
    title: 'Generate Wiki',
    description: 'Submit Repository URL，Let AI Analyze codebase to generate comprehensive documentation。',
    code: 'Open http://localhost:3000',
  },
];

export default function HomePage() {
  return (
    <>
      {/* Hero Section */}
      <section className="flex flex-col items-center justify-center text-center px-6 py-24 md:py-32">
        <div className="inline-flex items-center gap-2 rounded-full border px-4 py-1.5 text-sm text-fd-muted-foreground mb-6">
          <Zap className="size-4" />
          <span>AI Driven Code Knowledge Base</span>
        </div>
        <h1 className="text-4xl font-extrabold tracking-tight sm:text-5xl md:text-6xl">
          OpenDeepWiki
        </h1>
        <p className="mt-4 max-w-2xl text-lg text-fd-muted-foreground">
          Use AI Driven analysis will any GitHub、GitLab or Gitee Repository converted to comprehensive wiki。
          Understand the codebase faster，Get developers started faster，and keep the documentation up to date。
        </p>
        <div className="mt-8 flex flex-wrap items-center justify-center gap-4">
          <Link
            href="/docs"
            className="inline-flex items-center gap-2 rounded-lg bg-fd-primary px-6 py-3 text-sm font-medium text-fd-primary-foreground shadow transition-colors hover:bg-fd-primary/90"
          >
            Quick Start
            <ArrowRight className="size-4" />
          </Link>
          <a
            href="https://github.com/AIDotNet/OpenDeepWiki"
            target="_blank"
            rel="noopener noreferrer"
            className="inline-flex items-center gap-2 rounded-lg border px-6 py-3 text-sm font-medium transition-colors hover:bg-fd-accent"
          >
            <GitBranch className="size-4" />
            GitHub
          </a>
        </div>
      </section>

      {/* Features Grid */}
      <section className="px-6 py-16 md:py-24">
        <div className="mx-auto max-w-6xl">
          <h2 className="text-center text-3xl font-bold tracking-tight">
            Core functions
          </h2>
          <p className="mt-3 text-center text-fd-muted-foreground">
            Everything needed to convert code repository into active documents。
          </p>
          <div className="mt-12 grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
            {features.map((feature) => (
              <div
                key={feature.title}
                className="group rounded-xl border bg-fd-card p-6 transition-colors hover:bg-fd-accent/50"
              >
                <div className="mb-4 inline-flex rounded-lg border p-2.5">
                  <feature.icon className="size-5 text-fd-primary" />
                </div>
                <h3 className="text-lg font-semibold">{feature.title}</h3>
                <p className="mt-2 text-sm leading-relaxed text-fd-muted-foreground">
                  {feature.description}
                </p>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* Quick Start Section */}
      <section className="border-t px-6 py-16 md:py-24">
        <div className="mx-auto max-w-4xl">
          <h2 className="text-center text-3xl font-bold tracking-tight">
            Quick Start
          </h2>
          <p className="mt-3 text-center text-fd-muted-foreground">
            Up and running in three simple steps。
          </p>
          <div className="mt-12 space-y-8">
            {steps.map((step) => (
              <div key={step.number} className="flex gap-5">
                <div className="flex flex-col items-center">
                  <div className="flex size-10 shrink-0 items-center justify-center rounded-full bg-fd-primary text-sm font-bold text-fd-primary-foreground">
                    {step.number}
                  </div>
                  {step.number < steps.length && (
                    <div className="mt-2 h-full w-px bg-fd-border" />
                  )}
                </div>
                <div className="pb-8">
                  <div className="flex items-center gap-2">
                    <step.icon className="size-4 text-fd-muted-foreground" />
                    <h3 className="font-semibold">{step.title}</h3>
                  </div>
                  <p className="mt-1 text-sm text-fd-muted-foreground">
                    {step.description}
                  </p>
                  <pre className="mt-3 overflow-x-auto rounded-lg border bg-fd-secondary/50 px-4 py-3 text-sm">
                    <code>{step.code}</code>
                  </pre>
                </div>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* Footer CTA */}
      <section className="border-t px-6 py-16 md:py-24">
        <div className="mx-auto max-w-2xl text-center">
          <h2 className="text-3xl font-bold tracking-tight">
            Ready to start?？
          </h2>
          <p className="mt-3 text-fd-muted-foreground">
            Learn more about the documentation or in GitHub Explore source code on。
          </p>
          <div className="mt-8 flex flex-wrap items-center justify-center gap-4">
            <Link
              href="/docs"
              className="inline-flex items-center gap-2 rounded-lg bg-fd-primary px-6 py-3 text-sm font-medium text-fd-primary-foreground shadow transition-colors hover:bg-fd-primary/90"
            >
              Read document
              <ArrowRight className="size-4" />
            </Link>
            <a
              href="https://github.com/AIDotNet/OpenDeepWiki"
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex items-center gap-2 rounded-lg border px-6 py-3 text-sm font-medium transition-colors hover:bg-fd-accent"
            >
              At / In / On GitHub View on
            </a>
          </div>
        </div>
      </section>
    </>
  );
}
