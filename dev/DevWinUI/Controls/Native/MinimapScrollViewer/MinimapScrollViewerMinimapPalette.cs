namespace DevWinUI;

internal sealed partial class MinimapScrollViewerMinimapPalette
{
    public enum Kind : byte { Text, Tag, Attribute, String, Punctuation, Number, Comment }

    private readonly Color[] _colors;

    private MinimapScrollViewerMinimapPalette(Color[] colors)
    {
        _colors = colors;
    }

    public Color Get(Kind kind)
    {
        return _colors[(int)kind];
    }

    public static MinimapScrollViewerMinimapPalette Create(Color text, Color tag, Color attribute, Color str, Color punctuation, Color number, Color comment)
    {
        return new MinimapScrollViewerMinimapPalette([text, tag, attribute, str, punctuation, number, comment]);
    }

    public static float GlyphWeight(char ch)
    {
        return ch switch
        {
            ' ' or '\t' or '\r' or '\n' => 0f,
            '.' or ',' or '\'' or '`' or '^' or '\u00B7' => 0.35f,
            ':' or ';' or '!' or '|' or '-' or '_' or '"' => 0.55f,
            '<' or '>' or '/' or '=' or '(' or ')' or '{' or '}' or '[' or ']' => 0.7f,
            _ => 1f
        };
    }

    public static void Classify(string line, Kind[] kinds)
    {
        var n = Math.Min(line.Length, kinds.Length);
        Array.Clear(kinds, 0, kinds.Length);
        var inTag = false;
        var seenTagName = false;
        var quote = '\0';

        for (var i = 0; i < n; i++)
        {
            var ch = line[i];

            if (quote != '\0')
            {
                kinds[i] = Kind.String;
                if (ch == quote)
                {
                    quote = '\0';
                }
                continue;
            }

            if (ch == '/' && i + 1 < n && line[i + 1] == '/')
            {
                for (; i < n; i++)
                {
                    kinds[i] = Kind.Comment;
                }
                return;
            }

            if (ch == '"' || (inTag && ch == '\''))
            {
                quote = ch;
                kinds[i] = Kind.String;
                continue;
            }

            if (ch == '<')
            {
                inTag = true;
                seenTagName = false;
                kinds[i] = Kind.Punctuation;
                continue;
            }

            if (ch == '>')
            {
                inTag = false;
                kinds[i] = Kind.Punctuation;
                continue;
            }

            if (ch is '/' or '=' or '?' or '!')
            {
                kinds[i] = Kind.Punctuation;
                continue;
            }

            if (char.IsLetter(ch) || ch == '_')
            {
                var j = i;
                while (j < n && (char.IsLetterOrDigit(line[j]) || line[j] is '_' or '-' or ':' or '.'))
                {
                    j++;
                }

                var kind = Kind.Text;
                if (inTag)
                {
                    kind = seenTagName ? Kind.Attribute : Kind.Tag;
                    seenTagName = true;
                }
                for (var k = i; k < j; k++)
                {
                    kinds[k] = kind;
                }
                i = j - 1;
                continue;
            }

            if (char.IsDigit(ch))
            {
                kinds[i] = inTag ? Kind.Text : Kind.Number;
            }
        }
    }
}
