using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace RunicRealm.EditorTools
{
    /// <summary>Finds runes, mobs, characters and so on whose name or description is not translated (Resources/Localization).</summary>
    public static class TranslationCheck
    {
        [MenuItem("RunicRealm/Check Translations")]
        private static void Check()
        {
            var problems = new List<string>();
            Language usual = Loc.Current;
            foreach (Language language in new[] { Language.English, Language.Russian })
            {
                Loc.Set(language);
                foreach (ScriptableObject asset in All())
                {
                    Read(asset, out string title, out string summary);
                    if (IsWrong(title, language)) problems.Add($"{language}: {asset.name}, name \"{title}\"");
                    if (IsWrong(summary, language)) problems.Add($"{language}: {asset.name}, description \"{summary}\"");
                }
            }
            Loc.Set(usual);

            if (problems.Count == 0) Debug.Log("[TranslationCheck] Everything is translated into both languages");
            else Debug.LogWarning($"[TranslationCheck] Not translated: {problems.Count}\n{string.Join("\n", problems)}");
        }

        private static IEnumerable<ScriptableObject> All() => AssetDatabase
            .FindAssets("t:ScriptableObject", new[] { "Assets/_Project/Data" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(asset => asset != null && !asset.name.EndsWith("_Stub") && asset.name != "TestMob");

        private static void Read(ScriptableObject asset, out string title, out string summary)
        {
            title = summary = "";
            switch (asset)
            {
                case RuneData rune: title = rune.Title; summary = rune.Summary; break;
                case CharmData charm: title = charm.Title; summary = charm.Summary; break;
                case CharacterData character: title = character.Title; summary = character.Summary; break;
                case MobData mob: title = mob.Title; summary = mob.Summary; break;
                case LevelData level: title = level.Title; summary = level.Summary; break;
                case FloorData floor: title = floor.Title; summary = floor.Summary; break;
                case TalentData talent: title = talent.Title; summary = talent.Summary; break;
                case ArtifactData artifact: title = artifact.Title; break;
            }
        }

        // An English text has no Russian letters, a Russian one has at least one
        private static bool IsWrong(string text, Language language) =>
            !string.IsNullOrEmpty(text) && Regex.IsMatch(text, "[а-яА-ЯёЁ]") != (language == Language.Russian);
    }
}
