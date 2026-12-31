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
                case RuneCategory.FloorUnique: return Loc.T("Floor rune", "Руна этажа");
                case RuneCategory.CharacterSpecial: return Loc.T("Special rune", "Особая руна");
                default: return Loc.T("Common rune", "Общая руна");
            }
        }

        /// <summary>Short name of a play style.</summary>
        public static string Of(RuneBuild build)
        {
            switch (build)
            {
                case RuneBuild.Guardian: return Loc.T("Guardian", "Стойкость");
                case RuneBuild.Duelist: return Loc.T("Duelist", "Натиск");
                case RuneBuild.Volley: return Loc.T("Volley", "Залп");
                case RuneBuild.Field: return Loc.T("Field", "Поле");
                default: return Loc.T("Universal", "Универсал");
            }
        }

        /// <summary>What the play style is about.</summary>
        public static string About(RuneBuild build)
        {
            switch (build)
            {
                case RuneBuild.Guardian: return Loc.T("Auras, a shield and thorns. Stand in the crowd: the runes grow with HP and resistance.", "Ауры, щит и шипы. Стой в толпе: руны растут от HP и сопротивления.");
                case RuneBuild.Duelist: return Loc.T("Speed and heavy single hits. Run: the runes are charged by running and grow with speed.", "Скорость и сильные одиночные удары. Беги: руны заряжаются от бега и растут от скорости.");
                case RuneBuild.Volley: return Loc.T("Many projectiles, chains and spirits. The Extra Projectile charm helps it most.", "Много снарядов, цепи и духи. Лучше всего усиливается чаром «+1 снаряд».");
                case RuneBuild.Field: return Loc.T("Zones, walls and explosions. Keep the enemies on your ground and take radius.", "Зоны, стены и взрывы. Держи врагов на своей земле, бери радиус.");
                default: return Loc.T("Fits any runes.", "Подходит к любым рунам.");
            }
        }

        /// <summary>The numbers of one level in a line: "damage 10, cooldown 1 s, …".</summary>
        public static string Stats(RuneData rune, RuneLevelStats s)
        {
            var parts = new List<string>();
            RuneBehaviour behaviour = rune.behaviourPrefab;
            if (s.damage > 0f) parts.Add($"{(behaviour != null ? behaviour.DamageLabel : Loc.T("damage", "урон"))} {s.damage:0.#}");
            if (s.cooldown > 0f && behaviour != null) parts.Add($"{(s.blastRadius > 0f ? Loc.T("satellite recovery", "восстановление спутника") : behaviour.CooldownLabel)} {s.cooldown:0.##} {Second}");
            if (s.blockCooldown > 0f) parts.Add(Loc.T($"blocks a bullet every {s.blockCooldown:0.##} s", $"гасит пулю раз в {s.blockCooldown:0.##} с"));
            if (s.radius > 0f) parts.Add(Loc.T($"radius {s.radius:0.#}", $"радиус {s.radius:0.#}"));
            if (s.blastRadius > 0f) parts.Add(Loc.T($"blast radius {s.blastRadius:0.#}", $"радиус взрыва {s.blastRadius:0.#}"));
            if (s.range > 0f) parts.Add(Loc.T($"range {s.range:0.#}", $"дальность {s.range:0.#}"));
            if (behaviour != null && behaviour.CountLabel != null) parts.Add($"{behaviour.CountLabel}: {s.projectileCount}");
            if (s.effectSeconds > 0f && behaviour != null) parts.Add($"{behaviour.EffectLabel} {s.effectSeconds:0.##} {Second}");
            return string.Join(", ", parts);
        }

        /// <summary>Everything the rune does besides the numbers of its level, one line per item.</summary>
        public static List<string> Traits(RuneData rune)
        {
            var traits = new List<string>();
            RuneEffects e = rune.effects;
            if (e.critChance > 0f) traits.Add(Loc.T($"Crit chance {Percent(e.critChance)}, a crit hits {e.critMultiplier:0.#} times harder", $"Шанс крита {Percent(e.critChance)}, крит бьёт в {e.critMultiplier:0.#} раза сильнее"));
            if (e.maxHealthShare > 0f) traits.Add(Loc.T($"Also takes {Percent(e.maxHealthShare)} of the max HP of the enemy", $"Снимает ещё {Percent(e.maxHealthShare)} от максимального HP врага"));
            if (e.executeBelow > 0f) traits.Add(Loc.T($"Finishes off enemies with less than {Percent(e.executeBelow)} HP left (except bosses)", $"Добивает врагов, у которых осталось меньше {Percent(e.executeBelow)} HP (кроме боссов)"));
            if (e.slowSeconds > 0f) traits.Add(Loc.T($"Slows by {Percent(e.slow)} for {e.slowSeconds:0.#} s", $"Замедляет на {Percent(e.slow)} на {e.slowSeconds:0.#} с"));
            if (e.stunSeconds > 0f) traits.Add(Loc.T($"Stops for {e.stunSeconds:0.##} s", $"Останавливает на {e.stunSeconds:0.##} с"));
            if (e.push > 0f) traits.Add(Loc.T($"Pushes away by {e.push:0.#}", $"Отбрасывает на {e.push:0.#}"));
            if (e.burnSeconds > 0f) traits.Add(Loc.T($"Burns for {e.burnSeconds:0.#} s: {Percent(e.burnShare)} of the hit damage per second", $"Жжёт {e.burnSeconds:0.#} с: в секунду {Percent(e.burnShare)} урона удара"));
            if (e.vulnerabilitySeconds > 0f) traits.Add(Loc.T($"The enemy takes {Percent(e.vulnerability)} more damage from everything for {e.vulnerabilitySeconds:0.#} s", $"Враг получает на {Percent(e.vulnerability)} больше урона от всего, {e.vulnerabilitySeconds:0.#} с"));
            if (e.lifesteal > 0f) traits.Add(Loc.T($"Heals {Percent(e.lifesteal)} of the damage dealt, at most {Percent(e.lifestealMaxPerSecond)} HP per second", $"Лечит на {Percent(e.lifesteal)} нанесённого урона, не больше {Percent(e.lifestealMaxPerSecond)} HP в секунду"));
            foreach (StatScaling scaling in rune.scaling) traits.Add(Scaling(scaling));
            foreach (StatModifier bonus in rune.passivePerLevel) traits.Add(rune.MaxLevel > 1 ? Loc.T($"To the hero for every rune level: {bonus}", $"Герою за каждый уровень руны: {bonus}") : Loc.T($"To the hero: {bonus}", $"Герою: {bonus}"));
            return traits;
        }

        private static string Scaling(StatScaling scaling)
        {
            // Resistance and dodge are fractions: 1 point of them is 100%, so the text counts in percents
            bool fraction = scaling.stat == StatType.DamageResistance || scaling.stat == StatType.DodgeChance;
            float perStep = scaling.bonusPerUnit * (fraction ? 0.01f : 1f);
            string step = scaling.stat == StatType.MaxHealth ? Loc.T("for every 10 HP", "за каждые 10 HP") : fraction ? Loc.T("for every 1%", "за каждый 1%") : Loc.T("for every point", "за каждую единицу");
            if (scaling.stat == StatType.MaxHealth) perStep *= 10f;
            string from = fraction ? $"{scaling.reference * 100f:0.#}%" : $"{scaling.reference:0.#}";
            return Loc.T($"Grows with {StatNames.Of(scaling.stat)}: +{perStep * 100f:0.#}% {step} above {from}", $"Сильнее от характеристики «{StatNames.Of(scaling.stat)}»: +{perStep * 100f:0.#}% {step} сверх {from}");
        }

        private static string Second => Loc.T("s", "с");
        private static string Percent(float value) => $"{value * 100f:0.#}%";

        /// <summary>Where the rune can be offered.</summary>
        public static string Where(RuneData rune, CharacterRoster roster)
        {
            if (rune.category == RuneCategory.FloorUnique)
                return rune.floor != null ? Loc.T($"Only on the {rune.floor.Title}", $"Только на этаже «{rune.floor.Title}»") : Loc.T("Only on its own floor", "Только на своём этаже");
            if (rune.category != RuneCategory.CharacterSpecial) return Loc.T("On any floor, for any character", "На любом этаже, любому персонажу");

            string owners = Owners(rune, roster);
            return owners.Length > 0 ? Loc.T($"Only on the floor of: {owners}", $"Только на этаже персонажа: {owners}") : Loc.T("Only on the floor of its character", "Только на этаже своего персонажа");
        }

        /// <summary>Names of the characters that list the rune as special.</summary>
        public static string Owners(RuneData rune, CharacterRoster roster)
        {
            var names = new List<string>();
            foreach (CharacterRoster.Entry entry in roster.characters)
            {
                if (entry.character != null && (rune is UltraRuneData ultra ? entry.character.specialUltraRunes.Contains(ultra)
                    : entry.character.specialRunes.Contains(rune))) names.Add(entry.character.Title);
            }
            return string.Join(", ", names);
        }

        /// <summary>"Lightning 5 + Chain Lightning 5"; with the runes of the level: "Lightning 3/5 + …".</summary>
        public static string Recipe(UltraRuneData ultra, RuneSystem owner = null) => string.Join(" + ", ultra.recipe.ConvertAll(i =>
            owner == null ? $"{i.rune.Title} {i.level}"
            : owner.IsUsedUp(i.rune) ? Loc.T($"{i.rune.Title} (already merged)", $"{i.rune.Title} (уже слита)")
            : $"{i.rune.Title} {owner.GetLevel(i.rune)}/{i.level}"));

        /// <summary>The whole page of a rune in the bestiary.</summary>
        public static void Page(UiFlow flow, RuneData rune, CharacterRoster roster)
        {
            if (!string.IsNullOrEmpty(rune.Summary)) flow.Paragraph(rune.Summary);

            flow.Heading(Loc.T("About the Rune", "О руне"));
            var ultra = rune as UltraRuneData;
            flow.Row(Loc.T("Kind", "Вид"), ultra != null ? Loc.T("Ultra rune", "Ультраруна") : Of(rune.category));
            flow.Row(Loc.T("Build", "Билд"), Of(rune.build));
            flow.Row(Loc.T("Works", "Срабатывает"), rune.Mode == RuneMode.Aura ? Loc.T("constantly", "действует постоянно") : Loc.T("by itself, every cooldown", "сама, раз в перезарядку"));
            flow.Row(ultra != null ? Loc.T("Created", "Где создаётся") : Loc.T("Offered", "Где выпадает"), Where(rune, roster));
            if (ultra != null) flow.Row(Loc.T("Recipe", "Рецепт"), Recipe(ultra), UiKit.Accent);

            List<string> traits = Traits(rune);
            if (traits.Count > 0)
            {
                flow.Heading(Loc.T("Features", "Особенности"));
                foreach (string trait in traits) flow.Paragraph("• " + trait);
            }

            if (ultra != null)
            {
                flow.Heading(Loc.T("Numbers", "Числа"));
                flow.Paragraph(Stats(rune, rune.GetLevel(1)));
            }
            else
            {
                flow.Heading(Loc.T("By Level", "По уровням"));
                for (int level = 1; level <= rune.MaxLevel; level++)
                    flow.Row(Loc.T($"Level {level}", $"Уровень {level}"), Stats(rune, rune.GetLevel(level)), level == rune.MaxLevel ? UiKit.Accent : UiKit.TextMain, 0.15f);
            }
            flow.Paragraph(Loc.T("Charms, artifacts and the stats of the hero raise these numbers.", "Чары, артефакты и характеристики героя усиливают эти числа."), UiKit.TextMuted);
        }
    }
}
