using System.Text.RegularExpressions;

namespace DevWinUI;

public partial class WordCloudItem
{
    [GeneratedRegex(@"[\p{L}\p{N}]+(?:['’\-][\p{L}\p{N}]+)*")]
    private static partial Regex WordPattern();

    private static readonly string[] DefaultStopWords =
    [
        "the", "and", "for", "are", "but", "not", "you", "all", "any", "can", "had", "her", "was", "one", "our", "out",
        "his", "has", "have", "him", "how", "its", "may", "new", "now", "old", "see", "two", "who", "did", "get", "she",
        "that", "this", "with", "from", "they", "will", "would", "there", "their", "what", "about", "which", "when",
        "were", "been", "than", "then", "them", "these", "those", "into", "your", "also", "more", "some", "such", "only",
        "other", "could", "should", "because", "while", "where", "each", "just", "like", "over", "very", "most", "much"
    ];

    public WordCloudItem()
    {
    }

    public WordCloudItem(string text, double weight)
    {
        Text = text;
        Weight = weight;
    }

    public string Text { get; set; } = string.Empty;
    public double Weight { get; set; } = 1;
    public Brush? Fill { get; set; }
    public object? Tag { get; set; }

    public static IList<WordCloudItem> FromText(string text, int maxItems = 100, int minLength = 3, IEnumerable<string>? stopWords = null)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var stop = new HashSet<string>(stopWords ?? DefaultStopWords, StringComparer.OrdinalIgnoreCase);
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (Match match in WordPattern().Matches(text))
        {
            var word = match.Value;
            if (word.Length < minLength || stop.Contains(word))
            {
                continue;
            }

            counts[word] = counts.TryGetValue(word, out var count) ? count + 1 : 1;
        }

        return [.. counts
            .OrderByDescending(p => p.Value)
            .Take(Math.Max(maxItems, 1))
            .Select(p => new WordCloudItem(p.Key, p.Value))];
    }
}
