using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Enumeration;
using System.Linq;
using System.Text.Json;

namespace RSTGameTranslation.Learning
{
    /// <summary>A community translation of a game. The files are not part of the app, only the link is.</summary>
    public sealed class CommunityTranslation
    {
        /// <summary>Language code; also the name of the folder the user puts the files into.</summary>
        public string Language { get; set; } = "";
        public string Author { get; set; } = "";
        public string Url { get; set; } = "";
    }

    /// <summary>
    /// A game described by data: app/Learning/Packs/&lt;id&gt;/pack.json, with the translation files in
    /// one subfolder per language. Adding a game or a language means adding files, not code.
    /// </summary>
    public sealed class LearningPack
    {
        private static readonly string[] BookExtensions = { ".pak", ".locres" };
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            PropertyNameCaseInsensitive = true,
        };

        private readonly Dictionary<string, PhraseBook> _books = new(StringComparer.OrdinalIgnoreCase);

        public string Name { get; set; } = "";
        public string NameEn { get; set; } = "";
        /// <summary>Process names without .exe; * is allowed. The store (Steam, Epic) does not matter.</summary>
        public List<string> Processes { get; set; } = new();
        /// <summary>Language the translations were made from.</summary>
        public string SourceLanguage { get; set; } = "";
        public List<CommunityTranslation> Translations { get; set; } = new();

        public string Id { get; private set; } = "";
        public string Folder { get; private set; } = "";

        public static List<LearningPack> LoadAll(string root)
        {
            var packs = new List<LearningPack>();
            if (!Directory.Exists(root))
                return packs;
            foreach (string folder in Directory.GetDirectories(root))
            {
                string file = Path.Combine(folder, "pack.json");
                if (!File.Exists(file))
                    continue;
                try
                {
                    LearningPack pack = JsonSerializer.Deserialize<LearningPack>(File.ReadAllText(file), JsonOptions)!;
                    pack.Id = Path.GetFileName(folder);
                    pack.Folder = folder;
                    packs.Add(pack);
                }
                catch (JsonException ex)
                {
                    Console.WriteLine($"[Learning] {file}: {ex.Message}");
                }
            }
            return packs;
        }

        public bool MatchesProcess(string processName) =>
            Processes.Any(p => FileSystemName.MatchesSimpleExpression(p, processName, ignoreCase: true));

        public CommunityTranslation? FindTranslation(string source, string target) =>
            !SourceLanguage.Equals(source, StringComparison.OrdinalIgnoreCase) ? null
            : Translations.FirstOrDefault(t => t.Language.Equals(target, StringComparison.OrdinalIgnoreCase));

        public string GetFilesFolder(CommunityTranslation translation) => Path.Combine(Folder, translation.Language);

        /// <summary>The phrase book, or null when the user has not supplied readable files yet.</summary>
        public PhraseBook? GetBook(CommunityTranslation translation)
        {
            if (_books.TryGetValue(translation.Language, out PhraseBook? book))
                return book;

            book = new PhraseBook();
            string folder = GetFilesFolder(translation);
            if (Directory.Exists(folder))
            {
                foreach (string file in Directory.GetFiles(folder).Where(f => BookExtensions.Contains(Path.GetExtension(f).ToLowerInvariant())))
                {
                    try
                    {
                        book.AddFile(file);
                    }
                    catch (Exception ex) when (ex is IOException or InvalidDataException or IndexOutOfRangeException
                                                   or ArgumentException or OverflowException or UnauthorizedAccessException)
                    {
                        Console.WriteLine($"[Learning] {file}: {ex.Message}");
                    }
                }
            }
            Console.WriteLine($"[Learning] Pack {Id}/{translation.Language}: {book.Count} texts");
            if (book.Count == 0)
                return null; // not remembered, so files added later are found without a restart
            _books[translation.Language] = book;
            return book;
        }
    }
}
