using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using RSTGameTranslation.Learning;
using Xunit;

public class PhraseBookTests
{
    internal static PhraseBook Book(params (string English, string Czech)[] texts)
    {
        var body = new MemoryStream();
        using var w = new BinaryWriter(body);
        void Str(string s) { w.Write(-(s.Length + 1)); w.Write(Encoding.Unicode.GetBytes(s + "\0")); }
        w.Write(new byte[7]); // leading bytes, as inside a .pak
        w.Write(Convert.FromHexString("0E147475674A03FC4A15909DC3377F1B"));
        w.Write((byte)3);
        long offsetField = body.Position;
        w.Write(0L);
        w.Write(texts.Length);
        w.Write(1);
        w.Write(0); Str("ST_Test");
        w.Write(texts.Length);
        for (int i = 0; i < texts.Length; i++)
        {
            w.Write(0); Str("key" + i);
            w.Write(PhraseBook.Hash(texts[i].English));
            w.Write(i);
        }
        long strings = body.Position - 7;
        w.Write(texts.Length);
        foreach (var t in texts) { Str(t.Czech); w.Write(1); }
        body.Position = offsetField;
        w.Write(strings);
        var book = new PhraseBook();
        book.Add(body.ToArray());
        return book;
    }

    [Theory]
    [InlineData("Tracking Tag", "Sledovací značka")]
    [InlineData("TRACKING TAG", "Sledovací značka")]
    [InlineData("(9) SIGNALS", "Signály")]
    [InlineData("PDA: Hull breach.", "Trhlina v trupu.")]
    [InlineData("l agree", "Souhlasím")]
    [InlineData("IO Bio Scans", null)]
    [InlineData("10 Bio Scans Required", "Vyžadováno bioskenů: 10")]
    [InlineData("Total Bio Scans O", "Celkem bioskenů 0")]
    [InlineData("Unknown text", null)]
    public void FindsTextReadFromScreen(string read, string? expected)
    {
        var book = Book(("Tracking Tag", "Sledovací značka"), ("Signals", "Signály"), ("Hull breach.", "Trhlina v trupu."),
            ("I agree", "Souhlasím"), ("{0} Bio Scans Required", "Vyžadováno bioskenů: {0}"), ("Total Bio Scans {0}", "Celkem bioskenů {0}"));
        Assert.Equal(expected, book.Find(read));
    }

    [Fact]
    public void OriginalComesBackWithoutIconsAndWithNumbers()
    {
        var book = Book(("Signals", "Signály"), ("{0} Bio Scans Required", "Vyžadováno bioskenů: {0}"));
        book.Find("(9) SIGNALS", out string signals);
        book.Find("10 Bio Scans Required", out string scans);
        Assert.Equal(("Signals", "10 Bio Scans Required"), (signals, scans));
    }

    [Fact]
    public void HashIsCrc32OfUtf32() => Assert.Equal(0xB3281D2Eu, PhraseBook.Hash("Inventory"));
}

public class TextBlocksTests
{
    private static ScreenLine Line(string text, double x, double y) => new(text, x, y, text.Length * 7, 12);

    [Fact]
    public void KnownTitleIsSplitFromKnownWrappedDescription()
    {
        var book = PhraseBookTests.Book(("Chum Cloud", "Návnadový oblak"), ("Release a cloud to distract predators", "Vypustí oblak"));
        var blocks = TextBlocks.Build(new[] { Line("Chum Cloud", 380, 280), Line("Release a cloud to distract", 380, 298), Line("predators", 380, 316) }, book, 1, ScriptRules.For("en"));
        Assert.Equal(new[] { "Návnadový oblak", "Vypustí oblak" }, blocks.Select(b => b.Translation));
    }

    [Fact]
    public void UnknownWrappedParagraphStaysTogether()
    {
        var blocks = TextBlocks.Build(new[] { Line("Title", 100, 100), Line("This long sentence continues on the", 100, 117), Line("next line.", 100, 134) }, null, 1, ScriptRules.For("en"));
        Assert.Equal(new[] { "Title", "This long sentence continues on the next line." }, blocks.Select(b => b.Text));
    }

    [Fact]
    public void DistancesFollowResolution()
    {
        var blocks = TextBlocks.Build(new[] { Line("This long sentence continues on the", 200, 200), Line("next line.", 200, 234) }, null, 2, ScriptRules.For("en"));
        Assert.Single(blocks);
    }

    [Fact]
    public void IconsAreDroppedWhenGameHasPhraseBook()
    {
        var book = PhraseBookTests.Book(("Equip", "Vybavit"));
        Assert.Equal("Equip", Assert.Single(TextBlocks.Build(new[] { Line("Equip", 0, 0), Line("LTERR", 500, 0) }, book, 1, ScriptRules.For("en"))).Text);
    }
}

public class LanguageTests
{
    [Fact]
    public void JapaneseLinesJoinWithoutSpaces()
    {
        var lines = new[] { new ScreenLine("酸 素 が 少 な く", 100, 100, 96, 14), new ScreenLine("な っ て い ま す", 100, 118, 96, 14) };
        Assert.Equal("酸素が少なくなっています", Assert.Single(TextBlocks.Build(lines, null, 1, ScriptRules.For("ja"))).Text);
    }

    [Fact]
    public void CommunityTranslationNeedsBothLanguages()
    {
        var pack = new LearningPack { SourceLanguage = "en", Translations = { new CommunityTranslation { Language = "cs" }, new CommunityTranslation { Language = "de" } } };
        Assert.Equal("de", pack.FindTranslation("en", "de")?.Language);
        Assert.Null(pack.FindTranslation("en", "fr"));
        Assert.Null(pack.FindTranslation("ja", "cs"));
    }
}

public class DataTests
{
    private static Dictionary<string, string> Texts(string language) => JsonSerializer.Deserialize<Dictionary<string, string>>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Languages", language + ".json")))!;

    private static string Placeholders(string s) => string.Join(",", Regex.Matches(s, @"\{\d+\}").Select(m => m.Value).Distinct().Order());

    [Fact]
    public void CzechIsComplete()
    {
        var en = Texts("en");
        var cs = Texts("cs");
        Assert.Equal(en.Keys.Order(), cs.Keys.Order());
        Assert.All(en, t => Assert.Equal(Placeholders(t.Value), Placeholders(cs[t.Key])));
        Assert.All(cs, t => Assert.False(string.IsNullOrWhiteSpace(t.Value) && !string.IsNullOrWhiteSpace(en[t.Key]), t.Key));
    }

    [Fact]
    public void EveryInterfaceLanguageHasName() => Assert.All(
        Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Languages")),
        f => Assert.NotEmpty(Texts(Path.GetFileNameWithoutExtension(f))["Language_NativeName"]));

    [Fact]
    public void EveryPackIsComplete()
    {
        var packs = LearningPack.LoadAll(Path.Combine(AppContext.BaseDirectory, "Packs"));
        Assert.NotEmpty(packs);
        Assert.All(packs, p => Assert.True(p.Name != "" && p.NameEn != "" && p.SourceLanguage != "" && p.Processes.Count > 0
            && p.Translations.All(t => t.Language != "" && t.Author != "" && Uri.IsWellFormedUriString(t.Url, UriKind.Absolute))));
        Assert.Contains(packs, p => p.MatchesProcess("Subnautica2-Win64-Shipping"));
    }
}
