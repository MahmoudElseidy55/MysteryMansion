using System.Collections.Generic;
using System.Text;

/// <summary>
/// Arabic letter shaping (joining) for TextMeshPro 3.0.7, which handles
/// right-to-left layout but does NOT join Arabic letters. This converts
/// logical Arabic text to presentation forms (FE80-FEF4) so letters
/// connect correctly, including lam-alef ligatures. Forms table generated
/// from the arabic-reshaper letter data (Unicode presentation forms).
/// Shaping is idempotent: already-shaped text passes through unchanged.
/// </summary>
public static class ArabicShaper
{
    // [isolated, final, initial, medial]
    private static readonly Dictionary<char, char[]> Forms = new Dictionary<char, char[]>
    {
            ['\u0621'] = new[] { '\uFE80', '\0', '\0', '\0' },
            ['\u0622'] = new[] { '\uFE81', '\uFE82', '\0', '\0' },
            ['\u0623'] = new[] { '\uFE83', '\uFE84', '\0', '\0' },
            ['\u0624'] = new[] { '\uFE85', '\uFE86', '\0', '\0' },
            ['\u0625'] = new[] { '\uFE87', '\uFE88', '\0', '\0' },
            ['\u0626'] = new[] { '\uFE89', '\uFE8A', '\uFE8B', '\uFE8C' },
            ['\u0627'] = new[] { '\uFE8D', '\uFE8E', '\0', '\0' },
            ['\u0628'] = new[] { '\uFE8F', '\uFE90', '\uFE91', '\uFE92' },
            ['\u0629'] = new[] { '\uFE93', '\uFE94', '\0', '\0' },
            ['\u062A'] = new[] { '\uFE95', '\uFE96', '\uFE97', '\uFE98' },
            ['\u062B'] = new[] { '\uFE99', '\uFE9A', '\uFE9B', '\uFE9C' },
            ['\u062C'] = new[] { '\uFE9D', '\uFE9E', '\uFE9F', '\uFEA0' },
            ['\u062D'] = new[] { '\uFEA1', '\uFEA2', '\uFEA3', '\uFEA4' },
            ['\u062E'] = new[] { '\uFEA5', '\uFEA6', '\uFEA7', '\uFEA8' },
            ['\u062F'] = new[] { '\uFEA9', '\uFEAA', '\0', '\0' },
            ['\u0630'] = new[] { '\uFEAB', '\uFEAC', '\0', '\0' },
            ['\u0631'] = new[] { '\uFEAD', '\uFEAE', '\0', '\0' },
            ['\u0632'] = new[] { '\uFEAF', '\uFEB0', '\0', '\0' },
            ['\u0633'] = new[] { '\uFEB1', '\uFEB2', '\uFEB3', '\uFEB4' },
            ['\u0634'] = new[] { '\uFEB5', '\uFEB6', '\uFEB7', '\uFEB8' },
            ['\u0635'] = new[] { '\uFEB9', '\uFEBA', '\uFEBB', '\uFEBC' },
            ['\u0636'] = new[] { '\uFEBD', '\uFEBE', '\uFEBF', '\uFEC0' },
            ['\u0637'] = new[] { '\uFEC1', '\uFEC2', '\uFEC3', '\uFEC4' },
            ['\u0638'] = new[] { '\uFEC5', '\uFEC6', '\uFEC7', '\uFEC8' },
            ['\u0639'] = new[] { '\uFEC9', '\uFECA', '\uFECB', '\uFECC' },
            ['\u063A'] = new[] { '\uFECD', '\uFECE', '\uFECF', '\uFED0' },
            ['\u0640'] = new[] { '\u0640', '\u0640', '\u0640', '\u0640' },
            ['\u0641'] = new[] { '\uFED1', '\uFED2', '\uFED3', '\uFED4' },
            ['\u0642'] = new[] { '\uFED5', '\uFED6', '\uFED7', '\uFED8' },
            ['\u0643'] = new[] { '\uFED9', '\uFEDA', '\uFEDB', '\uFEDC' },
            ['\u0644'] = new[] { '\uFEDD', '\uFEDE', '\uFEDF', '\uFEE0' },
            ['\u0645'] = new[] { '\uFEE1', '\uFEE2', '\uFEE3', '\uFEE4' },
            ['\u0646'] = new[] { '\uFEE5', '\uFEE6', '\uFEE7', '\uFEE8' },
            ['\u0647'] = new[] { '\uFEE9', '\uFEEA', '\uFEEB', '\uFEEC' },
            ['\u0648'] = new[] { '\uFEED', '\uFEEE', '\0', '\0' },
            ['\u0649'] = new[] { '\uFEEF', '\uFEF0', '\uFBE8', '\uFBE9' },
            ['\u064A'] = new[] { '\uFEF1', '\uFEF2', '\uFEF3', '\uFEF4' },
            ['\u0671'] = new[] { '\uFB50', '\uFB51', '\0', '\0' },
            ['\u0677'] = new[] { '\uFBDD', '\0', '\0', '\0' },
            ['\u0679'] = new[] { '\uFB66', '\uFB67', '\uFB68', '\uFB69' },
            ['\u067A'] = new[] { '\uFB5E', '\uFB5F', '\uFB60', '\uFB61' },
            ['\u067B'] = new[] { '\uFB52', '\uFB53', '\uFB54', '\uFB55' },
            ['\u067E'] = new[] { '\uFB56', '\uFB57', '\uFB58', '\uFB59' },
            ['\u067F'] = new[] { '\uFB62', '\uFB63', '\uFB64', '\uFB65' },
            ['\u0680'] = new[] { '\uFB5A', '\uFB5B', '\uFB5C', '\uFB5D' },
            ['\u0683'] = new[] { '\uFB76', '\uFB77', '\uFB78', '\uFB79' },
            ['\u0684'] = new[] { '\uFB72', '\uFB73', '\uFB74', '\uFB75' },
            ['\u0686'] = new[] { '\uFB7A', '\uFB7B', '\uFB7C', '\uFB7D' },
            ['\u0687'] = new[] { '\uFB7E', '\uFB7F', '\uFB80', '\uFB81' },
            ['\u0688'] = new[] { '\uFB88', '\uFB89', '\0', '\0' },
            ['\u068C'] = new[] { '\uFB84', '\uFB85', '\0', '\0' },
            ['\u068D'] = new[] { '\uFB82', '\uFB83', '\0', '\0' },
            ['\u068E'] = new[] { '\uFB86', '\uFB87', '\0', '\0' },
            ['\u0691'] = new[] { '\uFB8C', '\uFB8D', '\0', '\0' },
            ['\u0698'] = new[] { '\uFB8A', '\uFB8B', '\0', '\0' },
            ['\u06A4'] = new[] { '\uFB6A', '\uFB6B', '\uFB6C', '\uFB6D' },
            ['\u06A6'] = new[] { '\uFB6E', '\uFB6F', '\uFB70', '\uFB71' },
            ['\u06A9'] = new[] { '\uFB8E', '\uFB8F', '\uFB90', '\uFB91' },
            ['\u06AD'] = new[] { '\uFBD3', '\uFBD4', '\uFBD5', '\uFBD6' },
            ['\u06AF'] = new[] { '\uFB92', '\uFB93', '\uFB94', '\uFB95' },
            ['\u06B1'] = new[] { '\uFB9A', '\uFB9B', '\uFB9C', '\uFB9D' },
            ['\u06B3'] = new[] { '\uFB96', '\uFB97', '\uFB98', '\uFB99' },
            ['\u06BA'] = new[] { '\uFB9E', '\uFB9F', '\0', '\0' },
            ['\u06BB'] = new[] { '\uFBA0', '\uFBA1', '\uFBA2', '\uFBA3' },
            ['\u06BE'] = new[] { '\uFBAA', '\uFBAB', '\uFBAC', '\uFBAD' },
            ['\u06C0'] = new[] { '\uFBA4', '\uFBA5', '\0', '\0' },
            ['\u06C1'] = new[] { '\uFBA6', '\uFBA7', '\uFBA8', '\uFBA9' },
            ['\u06C5'] = new[] { '\uFBE0', '\uFBE1', '\0', '\0' },
            ['\u06C6'] = new[] { '\uFBD9', '\uFBDA', '\0', '\0' },
            ['\u06C7'] = new[] { '\uFBD7', '\uFBD8', '\0', '\0' },
            ['\u06C8'] = new[] { '\uFBDB', '\uFBDC', '\0', '\0' },
            ['\u06C9'] = new[] { '\uFBE2', '\uFBE3', '\0', '\0' },
            ['\u06CB'] = new[] { '\uFBDE', '\uFBDF', '\0', '\0' },
            ['\u06CC'] = new[] { '\uFBFC', '\uFBFD', '\uFBFE', '\uFBFF' },
            ['\u06D0'] = new[] { '\uFBE4', '\uFBE5', '\uFBE6', '\uFBE7' },
            ['\u06D2'] = new[] { '\uFBAE', '\uFBAF', '\0', '\0' },
            ['\u06D3'] = new[] { '\uFBB0', '\uFBB1', '\0', '\0' },
            ['\u200D'] = new[] { '\u200D', '\u200D', '\u200D', '\u200D' },
    };

    private static readonly HashSet<char> JoinAfter = new HashSet<char> { '\u0626', '\u0628', '\u062A', '\u062B', '\u062C', '\u062D', '\u062E', '\u0633', '\u0634', '\u0635', '\u0636', '\u0637', '\u0638', '\u0639', '\u063A', '\u0640', '\u0641', '\u0642', '\u0643', '\u0644', '\u0645', '\u0646', '\u0647', '\u0649', '\u064A', '\u0679', '\u067A', '\u067B', '\u067E', '\u067F', '\u0680', '\u0683', '\u0684', '\u0686', '\u0687', '\u06A4', '\u06A6', '\u06A9', '\u06AD', '\u06AF', '\u06B1', '\u06B3', '\u06BB', '\u06BE', '\u06C1', '\u06CC', '\u06D0', '\u200D' };
    private static readonly HashSet<char> JoinBefore = new HashSet<char> { '\u0622', '\u0623', '\u0624', '\u0625', '\u0626', '\u0627', '\u0628', '\u0629', '\u062A', '\u062B', '\u062C', '\u062D', '\u062E', '\u062F', '\u0630', '\u0631', '\u0632', '\u0633', '\u0634', '\u0635', '\u0636', '\u0637', '\u0638', '\u0639', '\u063A', '\u0640', '\u0641', '\u0642', '\u0643', '\u0644', '\u0645', '\u0646', '\u0647', '\u0648', '\u0649', '\u064A', '\u0671', '\u0679', '\u067A', '\u067B', '\u067E', '\u067F', '\u0680', '\u0683', '\u0684', '\u0686', '\u0687', '\u0688', '\u068C', '\u068D', '\u068E', '\u0691', '\u0698', '\u06A4', '\u06A6', '\u06A9', '\u06AD', '\u06AF', '\u06B1', '\u06B3', '\u06BA', '\u06BB', '\u06BE', '\u06C0', '\u06C1', '\u06C5', '\u06C6', '\u06C7', '\u06C8', '\u06C9', '\u06CB', '\u06CC', '\u06D0', '\u06D2', '\u06D3', '\u200D' };

    private static bool IsMark(char c) => (c >= '\u064B' && c <= '\u065F') || c == '\u0670';

    public static string Shape(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;

        var sb = new StringBuilder(input.Length);
        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];

            if (IsMark(c)) { sb.Append(c); continue; }
            if (c == '\u200D') continue; // ZWJ: dropped, joining handled by neighbours
            if (c == '\u0640') { sb.Append(c); continue; } // tatweel
            if (!Forms.ContainsKey(c)) { sb.Append(c); continue; }

            // Lam-Alef ligatures: ل + ا/أ/إ/آ collapse to one glyph.
            if (c == '\u0644' && i + 1 < input.Length)
            {
                char n = input[i + 1];
                if (n == '\u0627' || n == '\u0623' || n == '\u0625' || n == '\u0622')
                {
                    bool joinPrev = JoinsPrev(input, i);
                    sb.Append(LamAlefChar(n, joinPrev));
                    i++; // skip the alef (following marks are copied next iterations)
                    continue;
                }
            }

            bool jp = JoinsPrev(input, i);
            bool jn = JoinsNext(input, i);
            int form = jp && jn ? 3 : jp ? 1 : jn ? 2 : 0;
            char rep = Forms[c][form];
            if (rep == '\0') rep = Forms[c][0];
            sb.Append(rep);
        }
        return sb.ToString();
    }

    private static char LamAlefChar(char alef, bool joinPrev)
    {
        switch (alef)
        {
            case '\u0627': return joinPrev ? '\uFEFC' : '\uFEFB'; // لا
            case '\u0623': return joinPrev ? '\uFEF8' : '\uFEF7'; // لأ
            case '\u0625': return joinPrev ? '\uFEFA' : '\uFEF9'; // لإ
            default: return joinPrev ? '\uFEF6' : '\uFEF5';       // لآ
        }
    }

    private static int PrevLetterIndex(string s, int i)
    {
        for (int j = i - 1; j >= 0; j--)
        {
            char c = s[j];
            if (IsMark(c) || c == '\u200D') continue;
            return j;
        }
        return -1;
    }

    private static int NextLetterIndex(string s, int i)
    {
        for (int j = i + 1; j < s.Length; j++)
        {
            char c = s[j];
            if (IsMark(c) || c == '\u200D') continue;
            return j;
        }
        return -1;
    }

    private static bool JoinsPrev(string s, int i)
    {
        int p = PrevLetterIndex(s, i);
        if (p < 0) return false;
        char pc = s[p];
        if (pc == '\u0640') return true;
        return JoinAfter.Contains(pc) && JoinBefore.Contains(s[i]);
    }

    private static bool JoinsNext(string s, int i)
    {
        int n = NextLetterIndex(s, i);
        if (n < 0) return false;
        char nc = s[n];
        if (nc == '\u0640') return JoinAfter.Contains(s[i]);
        return JoinAfter.Contains(s[i]) && JoinBefore.Contains(nc);
    }
}
