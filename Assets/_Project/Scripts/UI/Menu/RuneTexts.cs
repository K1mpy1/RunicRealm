using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>How a rune and its numbers are described in the bestiary, on the choice cards and in the pause menu.</summary>
    public static class RuneTexts
    {
        public static string Of(RuneCategory category)
        {
            switch (category)
            {
                case RuneCategory.FloorUnique: return "Руна этажа";
                case RuneCategory.CharacterSpecial: return "Особая руна";
                default: return "Общая руна";
            }
        }

        /// <summary>The numbers of one level in a line: "урон 10, перезарядка 1 с, …".</summary>
        public static string Stats(RuneData rune, RuneLevelStats s)
        {
            var parts = new List<string>();
            RuneBehaviour behaviour = rune.behaviourPrefab;
            if (s.damage > 0f) parts.Add($"урон {s.damage:0.#}");
            if (s.cooldown > 0f && behaviour != null) parts.Add($"{behaviour.CooldownLabel} {s.cooldown:0.##} с");
            if (s.radius > 0f) parts.Add($"радиус {s.radius:0.#}");
            if (s.range > 0f) parts.Add($"дальность {s.range:0.#}");
            if (behaviour != null && behaviour.CountLabel != null) parts.Add($"{behaviour.CountLabel}: {s.projectileCount}");
            if (s.effectSeconds > 0f) parts.Add($"барьер {s.effectSeconds:0.##} с");
            return string.Join(", ", parts);
        }

        /// <summary>Where the rune can be offered.</summary>
        public static string Where(RuneData rune, CharacterRoster roster)
        {
            if (rune.category == RuneCategory.FloorUnique)
                return rune.floor != null ? $"Только на этаже «{rune.floor.displayName}»" : "Только на своём этаже";
            if (rune.category != RuneCategory.CharacterSpecial) return "На любом этаже, любому персонажу";

            string owners = Owners(rune, roster);
            return owners.Length > 0 ? $"Только на этаже персонажа: {owners}" : "Только на этаже своего персонажа";
        }

        /// <summary>Names of the characters that list the rune as special.</summary>
        public static string Owners(RuneData rune, CharacterRoster roster)
        {
            var names = new List<string>();
            foreach (CharacterRoster.Entry entry in roster.characters)
            {
                if (entry.character != null && entry.character.specialRunes.Contains(rune)) names.Add(entry.character.displayName);
            }
            return string.Join(", ", names);
        }

        /// <summary>The whole page of a rune in the bestiary.</summary>
        public static void Page(UiFlow flow, RuneData rune, CharacterRoster roster)
        {
            if (!string.IsNullOrEmpty(rune.description)) flow.Paragraph(rune.description);

            flow.Heading("О руне");
            flow.Row("Вид", Of(rune.category));
            flow.Row("Срабатывает", rune.Mode == RuneMode.Aura ? "действует постоянно" : "сама, раз в перезарядку");
            flow.Row("Где выпадает", Where(rune, roster));

            flow.Heading("По уровням");
            for (int level = 1; level <= rune.MaxLevel; level++)
                flow.Row($"Уровень {level}", Stats(rune, rune.GetLevel(level)), level == rune.MaxLevel ? UiKit.Accent : UiKit.TextMain, 0.15f);
            flow.Paragraph("Чары, артефакты и характеристики героя усиливают эти числа.", UiKit.TextMuted);
        }
    }
}
