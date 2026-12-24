using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace RSTGameTranslation.Learning
{
    public enum LearningError { None, OcrLanguageMissing, NoText, ReadFailed }

    /// <summary>What would make the translation better or possible.</summary>
    public enum LearningNotice { None, CommunityFilesMissing, ModelMissing }

    public sealed record LearningResult(IReadOnlyList<TextBlockItem> Blocks, LearningError Error, LearningNotice Notice = LearningNotice.None);

    /// <summary>Screenshot -> blocks in the learned language with their translation.</summary>
    public static class LearningReader
    {
        public static async Task<LearningResult> ReadAsync(Bitmap image, LearningPack? pack, string source, string target)
        {
            try
            {
                OcrEngine? engine = CreateEngine(source);
                if (engine == null)
                    return new LearningResult(Array.Empty<TextBlockItem>(), LearningError.OcrLanguageMissing);

                List<ScreenLine> lines = await Task.Run(() => RecognizeAsync(engine, image));
                CommunityTranslation? community = pack?.FindTranslation(source, target);
                PhraseBook? book = community == null ? null : await Task.Run(() => pack!.GetBook(community));
                LearningNotice notice = community != null && book == null ? LearningNotice.CommunityFilesMissing : LearningNotice.None;
                List<TextBlockItem> blocks = TextBlocks.Build(lines, book, image.Height / 1080.0,
                    ScriptRules.For(LanguageCatalog.ToIsoCode(source)));

                List<TextBlockItem> unknown = blocks.Where(b => b.Translation == null).ToList();
                if (unknown.Count > 0 && !HasModel(source, target))
                {
                    notice = LearningNotice.ModelMissing;
                }
                else if (unknown.Count > 0)
                {
                    string[]? translated = await Task.Run(() =>
                        FirefoxTranslationService.TranslateBatch(unknown.Select(b => b.Text).ToList(), 
                            FirefoxTranslationModels.ToFirefoxCode(source)!, FirefoxTranslationModels.ToFirefoxCode(target)!));
                    for (int i = 0; translated != null && i < unknown.Count; i++)
                        unknown[i].SetMachineTranslation(translated[i]);
                }
                return new LearningResult(blocks, blocks.Count == 0 ? LearningError.NoText : LearningError.None, notice);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Learning] Reading failed: {ex}");
                return new LearningResult(Array.Empty<TextBlockItem>(), LearningError.ReadFailed);
            }
        }

        private static bool HasModel(string source, string target)
        {
            string? from = FirefoxTranslationModels.ToFirefoxCode(source), to = FirefoxTranslationModels.ToFirefoxCode(target);
            return from != null && to != null && FirefoxTranslationModels.ResolveChain(from, to).All(FirefoxTranslationModels.IsInstalled);
        }

        private static OcrEngine? CreateEngine(string source)
        {
            string[] tags = source switch
            {
                "zh-CN" => new[] { "zh-Hans", "zh-CN" },
                "zh-TW" => new[] { "zh-Hant", "zh-TW", "zh-HK" },
                _ => new[] { LanguageCatalog.ToIsoCode(source) },
            };
            Language? language = OcrEngine.AvailableRecognizerLanguages
                .Where(l => tags.Any(t => l.LanguageTag.Equals(t, StringComparison.OrdinalIgnoreCase)
                                          || l.LanguageTag.StartsWith(t + "-", StringComparison.OrdinalIgnoreCase)))
                .OrderByDescending(l => l.LanguageTag == "en-US")
                .FirstOrDefault();
            return language == null ? null : OcrEngine.TryCreateFromLanguage(language);
        }

        private static async Task<List<ScreenLine>> RecognizeAsync(OcrEngine engine, Bitmap image)
        {
            // Small game text is read more reliably enlarged; a 4K screen is large enough as it is
            double scale = Math.Clamp(3840.0 / image.Width, 1, 2);
            scale = Math.Min(scale, (double)OcrEngine.MaxImageDimension / Math.Max(image.Width, image.Height));

            using var enlarged = new Bitmap((int)(image.Width * scale), (int)(image.Height * scale));
            using (Graphics graphics = Graphics.FromImage(enlarged))
            {
                graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                graphics.DrawImage(image, 0, 0, enlarged.Width, enlarged.Height);
            }

            using var memory = new MemoryStream();
            enlarged.Save(memory, System.Drawing.Imaging.ImageFormat.Bmp);
            memory.Position = 0;
            BitmapDecoder decoder = await BitmapDecoder.CreateAsync(memory.AsRandomAccessStream());
            using SoftwareBitmap bitmap = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
            OcrResult result = await engine.RecognizeAsync(bitmap);

            return result.Lines.Where(l => l.Words.Count > 0).Select(line =>
            {
                double left = line.Words.Min(w => w.BoundingRect.Left), top = line.Words.Min(w => w.BoundingRect.Top);
                double right = line.Words.Max(w => w.BoundingRect.Right), bottom = line.Words.Max(w => w.BoundingRect.Bottom);
                return new ScreenLine(line.Text, left / scale, top / scale, (right - left) / scale, (bottom - top) / scale);
            }).ToList();
        }
    }
}
