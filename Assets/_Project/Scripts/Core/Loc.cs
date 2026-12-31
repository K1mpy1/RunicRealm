using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace RunicRealm
{
    public enum Language { English, Russian }

    /// <summary>
    /// Language of the game: English by default, Russian can be chosen in the main menu (remembered in PlayerPrefs).
    /// Texts of the interface stand in the code as pairs: Loc.T("Play", "Играть").
    /// Names and descriptions of runes, mobs, characters and so on are in Resources/Localization (en.txt, ru.txt);
    /// what is not there is shown as written in the asset. Check: menu RunicRealm → Check Translations.
    /// </summary>
    public static class Loc
    {
        private const string PrefsKey = "language";

        private struct Entry { public string title, summary; }

        private static readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();
        private static bool loaded;
        private static Language current;

        public static Language Current
        {
            get
            {
                if (!loaded) Load((Language)PlayerPrefs.GetInt(PrefsKey, (int)Language.English));
                return current;
            }
        }

        // Before the first scene; statics also survive Play mode restarts when domain reload is off
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init() => Load((Language)PlayerPrefs.GetInt(PrefsKey, (int)Language.English));

        /// <summary>Changes and remembers the language. The screens build their texts once, so reload the scene after it.</summary>
        public static void Set(Language language)
        {
            PlayerPrefs.SetInt(PrefsKey, (int)language);
            PlayerPrefs.Save();
            Load(language);
        }

        /// <summary>The text in the current language.</summary>
        public static string T(string english, string russian) => Current == Language.Russian ? russian : english;

        /// <param name="kind">Group in the file: Rune, Charm, Mob…</param>
        /// <param name="fallback">Text of the asset, used when the file has no translation.</param>
        public static string Title(string kind, Object asset, string fallback) =>
            Current >= 0 && entries.TryGetValue(kind + "/" + asset.name, out Entry entry) && entry.title.Length > 0 ? entry.title : fallback;

        public static string Summary(string kind, Object asset, string fallback) =>
            Current >= 0 && entries.TryGetValue(kind + "/" + asset.name, out Entry entry) && entry.summary.Length > 0 ? entry.summary : fallback;

        private static void Load(Language language)
        {
            current = language;
            loaded = true;
            // 1.5 in English, 1,5 in Russian, whatever the language of Windows is
            CultureInfo.CurrentCulture = language == Language.Russian ? new CultureInfo("ru-RU") : CultureInfo.InvariantCulture;

            entries.Clear();
            string path = "Localization/" + (language == Language.Russian ? "ru" : "en");
            var file = Resources.Load<TextAsset>(path);
            if (file == null)
            {
                Debug.LogError($"[Loc] Resources/{path}.txt is missing");
                return;
            }

            // Rune/MagicBolt = Magic Bolt | Fires a projectile…
            foreach (string line in file.text.Split('\n'))
            {
                int equals = line.IndexOf('=');
                if (equals < 0 || line[0] == '#') continue;
                string value = line.Substring(equals + 1);
                int bar = value.IndexOf('|');
                entries[line.Substring(0, equals).Trim()] = new Entry
                {
                    title = (bar < 0 ? value : value.Substring(0, bar)).Trim(),
                    summary = bar < 0 ? "" : value.Substring(bar + 1).Trim(),
                };
            }
        }
    }
}
