using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace RSTGameTranslation.Learning
{
    /// <summary>One line read from the screen, in pixels of the captured image.</summary>
    public sealed record ScreenLine(string Text, double X, double Y, double Width, double Height)
    {
        public double Right => X + Width;
        public double Bottom => Y + Height;
    }

    public enum TranslationOrigin { None, Community, Machine }

    /// <summary>A sentence, label or paragraph on the screen.</summary>
    public sealed class TextBlockItem
    {
        public TextBlockItem(IReadOnlyList<ScreenLine> lines, string text, string? translation = null)
        {
            Text = text;
            X = lines.Min(l => l.X);
            Y = lines.Min(l => l.Y);
            Width = lines.Max(l => l.Right) - X;
            Height = lines.Max(l => l.Bottom) - Y;
            Translation = translation;
            Origin = translation == null ? TranslationOrigin.None : TranslationOrigin.Community;
        }

        public string Text { get; }
        public double X { get; }
        public double Y { get; }
        public double Width { get; }
        public double Height { get; }
        public string? Translation { get; private set; }
        public TranslationOrigin Origin { get; private set; }

        public void SetMachineTranslation(string text)
        {
            Translation = text;
            Origin = TranslationOrigin.Machine;
        }
    }

    public static class TextBlocks
    {
        /// <summary>
        /// Joins lines into blocks. Text known to the phrase book wins (longest run of lines first);
        /// the remaining lines are joined for as long as they look like one wrapped paragraph.
        /// </summary>
        /// <param name="scale">Image height relative to 1080, so distances work at any resolution.</param>
        public static List<TextBlockItem> Build(IEnumerable<ScreenLine> lines, PhraseBook? book, double scale, ScriptRules rules)
        {
            int minLetters = rules.Spaces ? 3 : 2;
            var blocks = new List<TextBlockItem>();
            foreach (List<ScreenLine> column in Columns(lines.Where(l => l.Text.Count(char.IsLetter) >= minLetters), scale))
            {
                var pending = new List<ScreenLine>();
                for (int i = 0; i < column.Count;)
                {
                    int matched = 0;
                    for (int size = column.Count - i; size > 0 && book != null; size--)
                    {
                        List<ScreenLine> run = column.GetRange(i, size);
                        if (book.Find(Join(run, rules), out string original) is { } translation)
                        {
                            AddUnknown(blocks, pending, book, rules);
                            blocks.Add(new TextBlockItem(run, original, translation));
                            matched = size;
                            break;
                        }
                    }

                    if (matched == 0)
                    {
                        if (pending.Count > 0 && IsHardBreak(pending[^1], column[i], column, rules))
                            AddUnknown(blocks, pending, book, rules);
                        pending.Add(column[i]);
                        matched = 1;
                    }
                    i += matched;
                }
                AddUnknown(blocks, pending, book, rules);
            }
            return blocks.OrderBy(b => b.Y).ThenBy(b => b.X).ToList();
        }

        private static string Join(IEnumerable<ScreenLine> lines, ScriptRules rules) => rules.Spaces
            ? string.Join(" ", lines.Select(l => l.Text))
            : string.Concat(lines.Select(l => l.Text)).Replace(" ", ""); // OCR puts spaces between characters

        // Lines under each other with the same left edge
        private static IEnumerable<List<ScreenLine>> Columns(IEnumerable<ScreenLine> lines, double scale)
        {
            var columns = new List<List<ScreenLine>>();
            foreach (ScreenLine line in lines.OrderBy(l => l.Y))
            {
                List<ScreenLine>? column = columns.FirstOrDefault(c =>
                    Math.Abs(c[0].X - line.X) < 8 * scale &&
                    line.Y - c[^1].Y > 8 * scale && line.Y - c[^1].Y < 24 * scale);
                if (column == null)
                    columns.Add(new List<ScreenLine> { line });
                else
                    column.Add(line);
            }
            return columns;
        }

        // The next word would have fitted on the previous line, so the text did not wrap there
        private static bool IsHardBreak(ScreenLine previous, ScreenLine next, List<ScreenLine> column, ScriptRules rules)
        {
            double charWidth = next.Width / Math.Max(1, next.Text.Length);
            int nextLength = rules.Spaces ? next.Text.Split(' ')[0].Length + 2 : 4;
            double nextWord = nextLength * charWidth;
            return previous.Right + nextWord < column.Max(l => l.Right);
        }

        private static void AddUnknown(List<TextBlockItem> blocks, List<ScreenLine> pending, PhraseBook? book, ScriptRules rules)
        {
            if (pending.Count == 0)
                return;
            string text = Join(pending, rules);
            if (rules.English)
                text = Regex.Replace(text, @"\bl\b(?!['’])", "I");
            var block = new TextBlockItem(pending.ToList(), text);
            pending.Clear();
            // In a game with a phrase book, a lone unknown word is nearly always an icon or a logo
            if (book == null || !rules.Spaces || block.Text.Split(' ').Count(w => w.Count(char.IsLetter) >= 2) >= 2)
                blocks.Add(block);
        }
    }
}
