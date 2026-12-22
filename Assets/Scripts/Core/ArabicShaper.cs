using System.Collections.Generic;
using System.Text;

namespace NeonRush3D
{
    /// Contextual Arabic letter shaping + Lam-Alef ligatures + visual RTL reordering
    /// (preserving LTR runs for Latin letters and digits) for Unity UI Text.
    public static class ArabicShaper
    {
        private static readonly Dictionary<char, char> Iso = new Dictionary<char, char>();
        private static readonly HashSet<char> Dual = new HashSet<char>();

        static ArabicShaper()
        {
            void R(char c, int f) { Iso[c] = (char)f; }
            void D(char c, int f) { Iso[c] = (char)f; Dual.Add(c); }

            R('\u0621', 0xFE80); R('\u0622', 0xFE81); R('\u0623', 0xFE83); R('\u0624', 0xFE85); R('\u0625', 0xFE87);
            D('\u0626', 0xFE89); R('\u0627', 0xFE8D); D('\u0628', 0xFE8F); R('\u0629', 0xFE93); D('\u062A', 0xFE95);
            D('\u062B', 0xFE99); D('\u062C', 0xFE9D); D('\u062D', 0xFEA1); D('\u062E', 0xFEA5); R('\u062F', 0xFEA9);
            R('\u0630', 0xFEAB); R('\u0631', 0xFEAD); R('\u0632', 0xFEAF); D('\u0633', 0xFEB1); D('\u0634', 0xFEB5);
            D('\u0635', 0xFEB9); D('\u0636', 0xFEBD); D('\u0637', 0xFEC1); D('\u0638', 0xFEC5); D('\u0639', 0xFEC9);
            D('\u063A', 0xFECD); D('\u0641', 0xFED1); D('\u0642', 0xFED5); D('\u0643', 0xFED9); D('\u0644', 0xFEDD);
            D('\u0645', 0xFEE1); D('\u0646', 0xFEE5); D('\u0647', 0xFEE9); R('\u0648', 0xFEED); R('\u0649', 0xFEEF);
            D('\u064A', 0xFEF1);
            D('\u0640', 0x0640); // Tatweel
        }

        public static bool ContainsArabic(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c >= '\u0600' && c <= '\u06FF') return true;
            }
            return false;
        }

        public static string Shape(string input)
        {
            if (string.IsNullOrEmpty(input) || !ContainsArabic(input))
                return input;

            string[] lines = input.Split('\n');
            for (int i = 0; i < lines.Length; i++)
                lines[i] = ShapeLine(lines[i]);
            return string.Join("\n", lines);
        }

        private static bool IsArabicLetter(char c) => Iso.ContainsKey(c);

        private static char LamAlef(char alef, bool prevJoin)
        {
            int baseCode;
            switch (alef)
            {
                case '\u0622': baseCode = 0xFEF5; break;
                case '\u0623': baseCode = 0xFEF7; break;
                case '\u0625': baseCode = 0xFEF9; break;
                case '\u0627': baseCode = 0xFEFB; break;
                default: return '\0';
            }
            return (char)(baseCode + (prevJoin ? 1 : 0));
        }

        private static string ShapeLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return line;

            var shaped = new List<char>(line.Length);
            int n = line.Length;
            for (int i = 0; i < n; i++)
            {
                char c = line[i];
                if (!IsArabicLetter(c))
                {
                    shaped.Add(c);
                    continue;
                }

                bool prevJoin = i > 0 && Dual.Contains(line[i - 1]);

                // Lam-Alef ligature
                if (c == '\u0644' && i + 1 < n)
                {
                    char lig = LamAlef(line[i + 1], prevJoin);
                    if (lig != '\0')
                    {
                        shaped.Add(lig);
                        i++;
                        continue;
                    }
                }

                bool nextJoin = i + 1 < n && IsArabicLetter(line[i + 1]) && Dual.Contains(c);

                if (c == '\u0640')
                {
                    shaped.Add(c);
                    continue;
                }

                char baseIso = Iso[c];
                if (prevJoin && nextJoin) shaped.Add((char)(baseIso + 3)); // medial
                else if (prevJoin) shaped.Add((char)(baseIso + 1));        // final
                else if (nextJoin) shaped.Add((char)(baseIso + 2));        // initial
                else shaped.Add(baseIso);                                  // isolated
            }

            // Visual RTL reorder keeping LTR runs (ASCII letters/digits/symbols like + - . / % :) intact
            var sb = new StringBuilder(shaped.Count);
            int idx = shaped.Count - 1;
            while (idx >= 0)
            {
                if (IsLtrChar(shaped[idx]))
                {
                    int end = idx;
                    while (idx >= 0 && IsLtrChar(shaped[idx])) idx--;
                    for (int k = idx + 1; k <= end; k++)
                        sb.Append(shaped[k]);
                }
                else
                {
                    char ch = shaped[idx];
                    if (ch == '(') ch = ')';
                    else if (ch == ')') ch = '(';
                    else if (ch == '[') ch = ']';
                    else if (ch == ']') ch = '[';
                    sb.Append(ch);
                    idx--;
                }
            }
            return sb.ToString();
        }

        private static bool IsLtrChar(char c)
        {
            if (c >= '0' && c <= '9') return true;
            if (c >= 'A' && c <= 'Z') return true;
            if (c >= 'a' && c <= 'z') return true;
            if (c == '.' || c == ':' || c == '/' || c == '%' || c == '+' || c == '-' || c == '_') return true;
            return false;
        }
    }
}
