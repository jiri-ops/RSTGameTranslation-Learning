using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace RSTGameTranslation.Learning
{
    /// <summary>
    /// Texts of a community translation, found by their English original. A .locres file does not
    /// hold the original, only its CRC-32 (over UTF-32), so a sentence read from the screen is
    /// hashed and looked up. The text must match exactly; <see cref="Candidates"/> undoes the
    /// usual OCR mistakes and the upper case that games apply when drawing.
    /// </summary>
    public sealed class PhraseBook
    {
        private static readonly byte[] LocresMagic = Convert.FromHexString("0E147475674A03FC4A15909DC3377F1B");
        private static readonly uint[] CrcTable = BuildCrcTable();

        private readonly Dictionary<uint, string> _byHash = new();

        public int Count => _byHash.Count;

        /// <summary>Adds every uncompressed .locres found inside the file (.pak or a bare .locres).</summary>
        public void AddFile(string path) => Add(File.ReadAllBytes(path));

        public void Add(byte[] data)
        {
            int start = data.AsSpan().IndexOf(LocresMagic);
            while (start >= 0)
            {
                ReadLocres(data, start);
                int next = data.AsSpan(start + LocresMagic.Length).IndexOf(LocresMagic);
                start = next < 0 ? -1 : start + LocresMagic.Length + next;
            }
        }

        /// <summary>The translation of an English text, or null when the book does not have it.</summary>
        public string? Find(string text) => Find(text, out _);

        /// <param name="original">The text as the game has it, without what OCR added around it.</param>
        public string? Find(string text, out string original)
        {
            foreach (var (candidate, numbers) in Candidates(text))
            {
                if (_byHash.TryGetValue(Hash(candidate), out string? translation))
                {
                    original = candidate;
                    for (int i = 0; i < numbers.Length; i++)
                    {
                        translation = translation.Replace("{" + i + "}", numbers[i]);
                        original = original.Replace("{" + i + "}", numbers[i]);
                    }
                    return translation;
                }
            }
            original = text;
            return null;
        }

        public static uint Hash(string text)
        {
            uint crc = 0xFFFFFFFF;
            foreach (Rune rune in text.EnumerateRunes())
            {
                uint value = (uint)rune.Value;
                for (int i = 0; i < 4; i++, value >>= 8)
                    crc = (crc >> 8) ^ CrcTable[(crc ^ value) & 0xFF];
            }
            return ~crc;
        }

        private static readonly (Regex Pattern, string Replacement)[] Prefixes =
        {
            (new Regex(@"^[^:]{2,20}: ", RegexOptions.Compiled), ""),         // speaker name
            (new Regex(@"^\S{1,3} (?=[A-Z])", RegexOptions.Compiled), ""),    // icon or key read as text
        };

        private static IEnumerable<(string Text, string[] Numbers)> Candidates(string text)
        {
            text = Regex.Replace(text, @"\s+", " ").Trim();
            var seen = new HashSet<string>();
            var bases = new List<string> { text };
            bases.AddRange(Prefixes.Select(p => p.Pattern.Replace(text, p.Replacement)));

            foreach (string b in bases)
            {
                string[] spellings =
                {
                    b,
                    Regex.Replace(b, @"\bl\b", "I"),
                    Regex.Replace(b, @"\bO\b", "0"),
                    b.Replace('\'', '’'),
                    b.Replace(" - ", " – "),
                };
                foreach (string s in spellings)
                {
                    if (seen.Add(s))
                        yield return (s, Array.Empty<string>());
                    if (!s.Any(char.IsLower) && s.Any(char.IsLetter))
                    {
                        string title = Regex.Replace(s.ToLowerInvariant(), @"(?<![\p{L}'’])\p{L}", m => m.Value.ToUpperInvariant());
                        string sentence = char.ToUpperInvariant(s[0]) + s[1..].ToLowerInvariant();
                        if (seen.Add(title))
                            yield return (title, Array.Empty<string>());
                        if (seen.Add(sentence))
                            yield return (sentence, Array.Empty<string>());
                    }
                }

                // "10 Bio Scans Required" is stored as "{0} Bio Scans Required"
                var numbers = new List<string>();
                string template = Regex.Replace(Regex.Replace(b, @"\bO\b", "0"), @"\d+", m =>
                {
                    numbers.Add(m.Value);
                    return "{" + (numbers.Count - 1) + "}";
                });
                if (numbers.Count > 0 && seen.Add(template))
                    yield return (template, numbers.ToArray());
            }
        }

        private void ReadLocres(byte[] data, int start)
        {
            using var reader = new BinaryReader(new MemoryStream(data, start, data.Length - start));
            reader.BaseStream.Position = LocresMagic.Length;
            byte version = reader.ReadByte();
            if (version is not (2 or 3)) // 2 and 3 share the layout; older ones have no string table with counts
                throw new InvalidDataException($"locres version {version}");

            long stringsAt = reader.ReadInt64();
            long entriesAt = reader.BaseStream.Position;
            reader.BaseStream.Position = stringsAt;
            var strings = new string[reader.ReadInt32()];
            for (int i = 0; i < strings.Length; i++)
            {
                strings[i] = ReadString(reader);
                reader.ReadInt32(); // reference count
            }

            reader.BaseStream.Position = entriesAt;
            reader.ReadUInt32(); // total number of entries
            uint namespaces = reader.ReadUInt32();
            for (uint n = 0; n < namespaces; n++)
            {
                reader.ReadUInt32();
                ReadString(reader);
                uint keys = reader.ReadUInt32();
                for (uint k = 0; k < keys; k++)
                {
                    reader.ReadUInt32();
                    ReadString(reader);
                    uint sourceHash = reader.ReadUInt32();
                    _byHash.TryAdd(sourceHash, strings[reader.ReadInt32()]);
                }
            }
        }

        // Unreal string: a negative length means UTF-16
        private static string ReadString(BinaryReader reader)
        {
            int length = reader.ReadInt32();
            string value = length >= 0
                ? Encoding.Latin1.GetString(reader.ReadBytes(length))
                : Encoding.Unicode.GetString(reader.ReadBytes(-length * 2));
            return value.TrimEnd('\0');
        }

        private static uint[] BuildCrcTable()
        {
            var table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int bit = 0; bit < 8; bit++)
                    c = (c & 1) != 0 ? (c >> 1) ^ 0xEDB88320 : c >> 1;
                table[i] = c;
            }
            return table;
        }
    }
}
