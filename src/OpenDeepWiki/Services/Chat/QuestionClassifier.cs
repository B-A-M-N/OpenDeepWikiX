using System.Text.RegularExpressions;

namespace OpenDeepWiki.Services.Chat;

/// <summary>
/// Classifies a user question to determine the best answer mode.
/// Simple rule-based classifier — no LLM needed.
/// </summary>
public static class QuestionClassifier
{
    private static readonly string[] ResearchKeywords = [
        "trace", "end-to-end", "end to end", "why", "compare", "architecture",
        "security", "risk", "analyze", "deep dive", "in-depth", "indepth",
        "how does.*work", "explain.*flow", "walk through", "walkthrough",
        "investigate", "explore", "understand.*fully", "impact",
        "vulnerability", "audit", "review", "pattern", "anti-pattern",
        "bottleneck", "performance", "scalability", "reliability"
    ];

    private static readonly string[] MapKeywords = [
        "map", "show structure", "how pieces connect", "where should i look",
        "show me.*structure", "codebase.*structure", "project layout",
        "module layout", "dependency graph", "data flow", "architecture diagram",
        "overview", "high.level", "highlevel", "bird.*eye", "big picture",
        "how.*organized", "how.*structured", "layout",
        "show.*relationship", "show.*dependency"
    ];

    public static string Classify(string question)
    {
        if (string.IsNullOrWhiteSpace(question))
            return "fast";

        var q = question.ToLowerInvariant().Trim();

        // Check map keywords first (more specific)
        foreach (var keyword in MapKeywords)
        {
            if (ContainsPattern(q, keyword))
                return "map";
        }

        // Check research keywords
        foreach (var keyword in ResearchKeywords)
        {
            if (ContainsPattern(q, keyword))
                return "research";
        }

        return "fast";
    }

    private static bool ContainsPattern(string text, string pattern)
    {
        // Support simple wildcard patterns like "how.*organized"
        if (pattern.Contains('*') || pattern.Contains('.'))
        {
            try
            {
                var regex = new Regex(pattern, RegexOptions.IgnoreCase);
                return regex.IsMatch(text);
            }
            catch
            {
                return text.Contains(pattern, StringComparison.OrdinalIgnoreCase);
            }
        }

        return text.Contains(pattern, StringComparison.OrdinalIgnoreCase);
    }
}
