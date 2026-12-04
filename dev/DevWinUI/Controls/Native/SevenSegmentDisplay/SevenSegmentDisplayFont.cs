namespace DevWinUI;

internal static partial class SevenSegmentDisplayFont
{
    private const int a = 1, b = 2, c = 4, d = 8, e = 16, f = 32, g = 64;

    private static readonly int[] ValueMasks =
    [
        a | b | c | d | e | f,      // 0
        b | c,                      // 1
        a | b | d | e | g,          // 2
        a | b | c | d | g,          // 3
        b | c | f | g,              // 4
        a | c | d | f | g,          // 5
        a | c | d | e | f | g,      // 6
        a | b | c,                  // 7
        a | b | c | d | e | f | g,  // 8
        a | b | c | d | f | g,      // 9
        a | b | c | e | f | g,      // A
        c | d | e | f | g,          // b
        a | d | e | f,              // C
        b | c | d | e | g,          // d
        a | d | e | f | g,          // E
        a | e | f | g,              // F
        g                           // -
    ];

    private static readonly Dictionary<char, int> Map = new()
    {
        ['0'] = ValueMasks[0], ['1'] = ValueMasks[1], ['2'] = ValueMasks[2], ['3'] = ValueMasks[3],
        ['4'] = ValueMasks[4], ['5'] = ValueMasks[5], ['6'] = ValueMasks[6], ['7'] = ValueMasks[7],
        ['8'] = ValueMasks[8], ['9'] = ValueMasks[9],

        ['A'] = ValueMasks[10], ['a'] = ValueMasks[10],
        ['B'] = ValueMasks[11], ['b'] = ValueMasks[11],
        ['C'] = ValueMasks[12], ['c'] = ValueMasks[12],
        ['D'] = ValueMasks[13], ['d'] = ValueMasks[13],
        ['E'] = ValueMasks[14], ['e'] = ValueMasks[14],
        ['F'] = ValueMasks[15], ['f'] = ValueMasks[15],

        ['G'] = a | c | d | e | f, ['g'] = a | b | c | d | f | g,
        ['H'] = b | c | e | f | g, ['h'] = c | e | f | g,
        ['I'] = e | f, ['i'] = c,
        ['J'] = b | c | d | e, ['j'] = b | c | d | e,
        ['L'] = d | e | f, ['l'] = e | f,
        ['N'] = c | e | g, ['n'] = c | e | g,
        ['O'] = a | b | c | d | e | f, ['o'] = c | d | e | g,
        ['P'] = a | b | e | f | g, ['p'] = a | b | e | f | g,
        ['Q'] = a | b | c | f | g, ['q'] = a | b | c | f | g,
        ['R'] = e | g, ['r'] = e | g,
        ['S'] = a | c | d | f | g, ['s'] = a | c | d | f | g,
        ['T'] = d | e | f | g, ['t'] = d | e | f | g,
        ['U'] = b | c | d | e | f, ['u'] = c | d | e,
        ['Y'] = b | c | d | f | g, ['y'] = b | c | d | f | g,
        ['Z'] = a | b | d | e | g, ['z'] = a | b | d | e | g,

        [' '] = 0,
        ['-'] = g, ['\u2212'] = g, ['\u2013'] = g, ['\u2014'] = g,
        ['_'] = d,
        ['='] = d | g,
        ['~'] = a,
        ['"'] = b | f,
        ['\''] = f,
        ['\u00B0'] = a | b | f | g,
        ['*'] = a | b | f | g,
        ['['] = a | d | e | f, ['('] = a | d | e | f,
        [']'] = a | b | c | d, [')'] = a | b | c | d,
        ['?'] = a | b | e | g,
    };

    public static int MaskForValue(int value)
    {
        return value >= 0 && value < ValueMasks.Length ? ValueMasks[value] : 0;
    }

    public static int GetMask(char ch)
    {
        if (Map.TryGetValue(ch, out var mask))
        {
            return mask;
        }

        if (char.IsDigit(ch))
        {
            return ValueMasks[(int)char.GetNumericValue(ch)];
        }

        if (char.IsLetter(ch))
        {
            var other = char.IsUpper(ch) ? char.ToLowerInvariant(ch) : char.ToUpperInvariant(ch);
            if (Map.TryGetValue(other, out mask))
            {
                return mask;
            }
        }

        return 0;
    }

    public static void SetMask(char ch, int mask)
    {
        Map[ch] = mask & 0x7F;
    }
}
