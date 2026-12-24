using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace RSTGameTranslation
{
    /// <summary>Defaults for the first start, taken from the display language of Windows.</summary>
    public static class SystemLanguage
    {
        // CultureInfo.CurrentUICulture is not used: the app switches its threads to the invariant culture
        private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo(GetUserDefaultUILanguage());

        /// <summary>Name of the matching file in the Languages folder, or "en".</summary>
        public static string InterfaceLanguage
        {
            get
            {
                string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Languages");
                string language = Culture.TwoLetterISOLanguageName;
                return Directory.Exists(folder)
                    ? Directory.GetFiles(folder, "*.json").Select(f => Path.GetFileNameWithoutExtension(f)!)
                        .Where(n => n == language || n.StartsWith(language + "_", StringComparison.Ordinal))
                        .OrderBy(n => n.Length).FirstOrDefault() ?? "en"
                    : "en";
            }
        }

        /// <summary>Language to translate into.</summary>
        public static string TranslationLanguage
        {
            get
            {
                string language = Culture.TwoLetterISOLanguageName;
                if (language == "zh")
                    return Culture.Name is "zh-TW" or "zh-HK" or "zh-MO" ? "zh-TW" : "zh-CN";
                return LanguageCatalog.Find(language)?.Code ?? "en";
            }
        }

        [DllImport("kernel32.dll")]
        private static extern ushort GetUserDefaultUILanguage();
    }
}
