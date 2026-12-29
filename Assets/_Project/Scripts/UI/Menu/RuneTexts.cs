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

        /// <summary>Short name of a play style.</summary>
        public static string Of(RuneBuild build)
        {
            switch (build)
            {
                case RuneBuild.Guardian: return "Стойкость";
                case RuneBuild.Duelist: return "Натиск";
                case RuneBuild.Volley: return "Залп";
                case RuneBuild.Field: return "Поле";
                default: return "Универсал";
            }
        }

        /// <summary>What the play style is about.</summary>
        public static string About(RuneBuild build)
        {
            switch (build)
            {
                case RuneBuild.Guardian: return "Ауры, щит и шипы. Стой в толпе: руны растут от HP и сопротивления.";
                case RuneBuild.Duelist: return "Скорость и сильные одиночные удары. Беги: руны заряжаются от бега и растут от скорости.";
                case RuneBuild.Volley: return "Много снарядов, цепи и духи. Лучше всего усиливается чаром «+1 снаряд».";
                case RuneBuild.Field: return "Зоны, стены и взрывы. Держи врагов на своей земле, бери радиус.";
                default: return "Подходит к любым рунам.";
            }
        }

        /// <summary>The numbers of one level in a line: "урон 10, перезарядка 1 с, …".</summary>
        public static string Stats(RuneData rune, RuneLevelStats s)
        {
            var parts = new List<string>();
            RuneBehaviour behaviour = rune.behaviourPrefab;
            if (s.damage > 0f) parts.Add($"{(behaviour != null ? behaviour.DamageLabel : "урон")} {s.damage:0.#}");
            if (s.cooldown > 0f && behaviour != null) parts.Add($"{(s.blastRadius > 0f ? "восстановление спутника" : behaviour.CooldownLabel)} {s.cooldown:0.##} с");
            if (s.blockCooldown > 0f) parts.Add($"гасит пулю раз в {s.blockCooldown:0.##} с");
            if (s.radius > 0f) parts.Add($"радиус {s.radius:0.#}");
            if (s.blastRadius > 0f) parts.Add($"радиус взрыва {s.blastRadius:0.#}");
            if (s.range > 0f) parts.Add($"дальность {s.range:0.#}");
            if (behaviour != null && behaviour.CountLabel != null) parts.Add($"{behaviour.CountLabel}: {s.projectileCount}");
            if (s.effectSeconds > 0f && behaviour != null) parts.Add($"{behaviour.EffectLabel} {s.effectSeconds:0.##} с");
            return string.Join(", ", parts);
        }

        /// <summary>Everything the rune does besides the numbers of its level, one line per item.</summary>
        public static List<string> Traits(RuneData rune)
        {
            var traits = new List<string>();
            RuneEffects e = rune.effects;
            if (e.critChance > 0f) traits.Add($"Шанс крита {Percent(e.critChance)}, крит бьёт в {e.critMultiplier:0.#} раза сильнее");
            if (e.maxHealthShare > 0f) traits.Add($"Снимает ещё {Percent(e.maxHealthShare)} от максимального HP врага");
            if (e.executeBelow > 0f) traits.Add($"Добивает врагов, у которых осталось меньше {Percent(e.executeBelow)} HP (кроме боссов)");
            if (e.slowSeconds > 0f) traits.Add($"Замедляет на {Percent(e.slow)} на {e.slowSeconds:0.#} с");
            if (e.stunSeconds > 0f) traits.Add($"Останавливает на {e.stunSeconds:0.##} с");
            if (e.push > 0f) traits.Add($"Отбрасывает на {e.push:0.#}");
            if (e.burnSeconds > 0f) traits.Add($"Жжёт {e.burnSeconds:0.#} с: в секунду {Percent(e.burnShare)} урона удара");
            if (e.vulnerabilitySeconds > 0f) traits.Add($"Враг получает на {Percent(e.vulnerability)} больше урона от всего, {e.vulnerabilitySeconds:0.#} с");
            if (e.lifesteal > 0f) traits.Add($"Лечит на {Percent(e.lifesteal)} нанесённого урона, не больше {Percent(e.lifestealMaxPerSecond)} HP в секунду");
            foreach (StatScaling scaling in rune.scaling) traits.Add(Scaling(scaling));
            foreach (StatModifier bonus in rune.passivePerLevel) traits.Add($"Герою за каждый уровень руны: {bonus}");
            return traits;
        }

        private static string Scaling(StatScaling scaling)
        {
            // Resistance and dodge are fractions: 1 point of them is 100%, so the text counts in percents
            bool fraction = scaling.stat == StatType.DamageResistance || scaling.stat == StatType.DodgeChance;
            float perStep = scaling.bonusPerUnit * (fraction ? 0.01f : 1f);
            string step = scaling.stat == StatType.MaxHealth ? "за каждые 10 HP" : fraction ? "за каждый 1%" : "за каждую единицу";
            if (scaling.stat == StatType.MaxHealth) perStep *= 10f;
            string from = fraction ? $"{scaling.reference * 100f:0.#}%" : $"{scaling.reference:0.#}";
            return $"Сильнее от характеристики «{StatNames.Of(scaling.stat)}»: +{perStep * 100f:0.#}% {step} сверх {from}";
        }

        private static string Percent(float value) => $"{value * 100f:0.#}%";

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
            flow.Row("Билд", Of(rune.build));
            flow.Row("Срабатывает", rune.Mode == RuneMode.Aura ? "действует постоянно" : "сама, раз в перезарядку");
            flow.Row("Где выпадает", Where(rune, roster));

            List<string> traits = Traits(rune);
            if (traits.Count > 0)
            {
                flow.Heading("Особенности");
                foreach (string trait in traits) flow.Paragraph("• " + trait);
            }

            flow.Heading("По уровням");
            for (int level = 1; level <= rune.MaxLevel; level++)
                flow.Row($"Уровень {level}", Stats(rune, rune.GetLevel(level)), level == rune.MaxLevel ? UiKit.Accent : UiKit.TextMain, 0.15f);
            flow.Paragraph("Чары, артефакты и характеристики героя усиливают эти числа.", UiKit.TextMuted);
        }
    }
}
