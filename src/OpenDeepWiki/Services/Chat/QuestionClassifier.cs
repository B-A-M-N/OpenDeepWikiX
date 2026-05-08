using System.Text.RegularExpressions;

namespace OpenDeepWiki.Services.Chat;

/// <summary>
/// Classifies a user question to determine the best answer mode.
/// Simple rule-based classifier — no LLM needed.
/// </summary>
public static class QuestionClassifier
{
    // Weight 2 = strong signal, weight 1 = moderate signal
    private static readonly (string Pattern, int Weight)[] ResearchPatterns =
    [
        ("end.to.end", 2),
        ("how does .+ work", 2),
        ("explain .+ flow", 2),
        ("walk.?through", 2),
        ("deep.?dive", 2),
        ("in.?depth", 2),
        ("understand .+ fully", 2),
        ("vulnerability", 2),
        ("security audit", 2),
        ("trace", 1),
        ("why", 1),
        ("compare", 1),
        ("architecture", 1),
        ("security", 1),
        ("risk", 1),
        ("analyze", 1),
        ("investigate", 1),
        ("explore", 1),
        ("impact", 1),
        ("audit", 1),
        ("review", 1),
        ("pattern", 1),
        ("anti.?pattern", 1),
        ("bottleneck", 1),
        ("performance", 1),
        ("scalability", 1),
        ("reliability", 1),
    ];

    private static readonly (string Pattern, int Weight)[] MapPatterns =
    [
        ("architecture diagram", 2),
        ("dependency graph", 2),
        ("show .* structure", 2),
        ("how .* organized", 2),
        ("how .* structured", 2),
        ("show .* relationship", 2),
        ("show .* dependency", 2),
        ("bird.?s?.?eye", 2),
        ("big picture", 2),
        ("map", 1),
        ("show structure", 1),
        ("how pieces connect", 1),
        ("where should i look", 1),
        ("codebase .* structure", 1),
        ("project layout", 1),
        ("module layout", 1),
        ("data flow", 1),
        ("overview", 1),
        ("high.?level", 1),
        ("layout", 1),
    ];

    private const int ResearchThreshold = 2;
    private const int MapThreshold = 2;

    public static string Classify(string question)
    {
        if (string.IsNullOrWhiteSpace(question))
            return "fast";

        var q = question.ToLowerInvariant().Trim();

        int mapScore = ScorePatterns(q, MapPatterns);
        int researchScore = ScorePatterns(q, ResearchPatterns);

        if (mapScore >= MapThreshold && mapScore >= researchScore)
            return "map";

        if (researchScore >= ResearchThreshold)
            return "research";

        return "fast";
    }

    private static int ScorePatterns(string text, (string Pattern, int Weight)[] patterns)
    {
        int score = 0;
        foreach (var (pattern, weight) in patterns)
        {
            if (MatchesPattern(text, pattern))
                score += weight;
        }
        return score;
    }

    private static bool MatchesPattern(string text, string pattern)
    {
        if (pattern.Contains('*') || pattern.Contains('.') || pattern.Contains('+'))
        {
            try
            {
                return Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase);
            }
            catch
            {
                return text.Contains(pattern, StringComparison.OrdinalIgnoreCase);
            }
        }
        return text.Contains(pattern, StringComparison.OrdinalIgnoreCase);
    }
}
