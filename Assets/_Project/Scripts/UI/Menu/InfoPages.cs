using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Texts of the detail windows (character, floor, mob), built from the data assets. Used by the preparation
    /// screen, the character list and the bestiary, so the same thing is described the same way everywhere.
    /// </summary>
    public static class InfoPages
    {
        // Luck is left out: what it does is an open question in the design doc
        private static readonly StatType[] ShownStats =
        {
            StatType.MaxHealth, StatType.HealthRegen, StatType.DamageResistance,
            StatType.MoveSpeed, StatType.DodgeChance, StatType.PickupRadius,
            StatType.Damage, StatType.Cooldown, StatType.AreaRadius, StatType.Range,
            StatType.CharmXpGain, StatType.ArtifactSpawnRate,
        };

        // ---------- Character ----------

        /// <param name="tier">The floor the character stands on, or null to show the stats without the class buff.</param>
        public static void Character(UiFlow flow, CharacterData character, FloorTier? tier)
        {
            if (!string.IsNullOrEmpty(character.description)) flow.Paragraph(character.description);

            List<StatModifier> melted = SaveSystem.MeltedStats(character);
            bool buffed = tier.HasValue && character.ClassBuffActiveOn(tier.Value);

            flow.Heading("Билд");
            flow.Row(RuneTexts.Of(character.build), RuneTexts.About(character.build), UiKit.TextMain, 0.25f);

            flow.Heading("Класс");
            flow.Row("Класс", StatNames.Of(character.characterClass));
            flow.Row("Баф класса", Join(character.classBuff));
            if (tier.HasValue)
                flow.Row("На этом этаже", buffed ? "баф действует" : "баф не действует", buffed ? UiKit.Good : UiKit.TextMuted);

            var modifiers = new List<StatModifier>(melted);
            if (buffed) modifiers.AddRange(character.classBuff);
            flow.Heading(tier.HasValue ? "Характеристики на этом этаже" : "Характеристики");
            foreach (StatType stat in ShownStats)
            {
                float start = character.baseStats.Get(stat), final = StatMath.Final(stat, start, modifiers);
                if (Mathf.Approximately(start, final)) flow.Row(StatNames.Of(stat), Format(stat, final));
                else flow.Row(StatNames.Of(stat),
                    $"{Format(stat, final)}  <color={UiKit.Hex(UiKit.TextMuted)}>(база {Format(stat, start)})</color>", UiKit.Good);
            }

            flow.Heading("Руны");
            RuneData first = character.startingRune;
            if (first != null) Rune(flow, character.specialRunes.Contains(first) ? "стартовая, особая" : "стартовая", first);
            foreach (RuneData rune in character.specialRunes)
            {
                if (rune != null && rune != first) Rune(flow, "особая", rune);
            }

            flow.Heading("Постоянные бонусы из артефактов");
            if (melted.Count > 0) flow.Paragraph(Join(melted), UiKit.Accent);
            else flow.Paragraph("Пока нет: их дают артефакты после победы на уровне.", UiKit.TextMuted);
        }

        private static void Rune(UiFlow flow, string kind, RuneData rune) =>
            flow.Entry(UiKit.Glyph(rune), rune.color, rune.displayName, kind, rune.description);

        // ---------- Floor ----------

        public static void Floor(UiFlow flow, FloorData floor, float[] chances, ArtifactType priority)
        {
            if (!string.IsNullOrEmpty(floor.description)) flow.Paragraph(floor.description);

            flow.Heading("Какие артефакты выпадают");
            flow.Paragraph((floor.bonusArtifactType != ArtifactType.None
                ? $"Этаж чаще даёт тип «{StatNames.Of(floor.bonusArtifactType)}»." : "Нейтральный этаж.")
                + " Шансы с учётом выбранного приоритета:", UiKit.TextMuted);
            for (int i = 0; i < chances.Length; i++)
                flow.Bar(StatNames.Of((ArtifactType)i), chances[i], UiKit.Of((ArtifactType)i), (ArtifactType)i == priority);

            WaveConfig waves = floor.waveConfig;
            if (waves == null) return;
            flow.Heading("Противники");
            flow.Row("Волн", waves.waves.Length.ToString());
            if (waves.boss != null) flow.Row("Босс", waves.boss.displayName, UiKit.Accent);
            var names = new List<string>();
            foreach (MobData mob in MobsOf(floor))
            {
                if (mob != waves.boss) names.Add(mob.displayName);
            }
            flow.Space(6f);
            flow.Paragraph(string.Join(", ", names));
        }

        /// <summary>Every mob of the floor once, in order of appearance, with the pieces of splitting mobs; the boss is the last.</summary>
        public static List<MobData> MobsOf(FloorData floor)
        {
            var result = new List<MobData>();
            WaveConfig config = floor != null ? floor.waveConfig : null;
            if (config == null) return result;

            foreach (WaveDefinition wave in config.waves)
            {
                foreach (WaveEntry entry in wave.mobs) AddWithPieces(result, entry.mob);
            }
            foreach (WaveEntry entry in config.bossEscort) AddWithPieces(result, entry.mob);
            if (config.boss != null)
            {
                result.Remove(config.boss);
                result.Add(config.boss);
            }
            return result;
        }

        private static void AddWithPieces(List<MobData> list, MobData mob)
        {
            while (mob != null && !list.Contains(mob))
            {
                list.Add(mob);
                mob = Has<DeathSplit>(mob) ? mob.split.piece : null;
            }
        }

        // ---------- Mob ----------

        public static void Mob(UiFlow flow, MobData mob, BalanceConfig balance)
        {
            if (!string.IsNullOrEmpty(mob.description)) flow.Paragraph(mob.description);

            flow.Heading("Базовые характеристики");
            flow.Row("HP", $"{mob.maxHealth * balance.MobHealthFactor(1f):0}");
            flow.Row("Урон касанием", $"{mob.contactDamage:0.#}");
            flow.Row("Скорость", Has<DashMovement>(mob) ? $"рывок {mob.dash.dashSpeed:0.#}" : $"{mob.moveSpeed:0.#}");
            flow.Row("Опыт чар", $"{mob.charmXp:0.#}");
            flow.Paragraph("С каждой волной HP и урон растут.", UiKit.TextMuted);

            flow.Heading("Особенности");
            foreach (string trait in Traits(mob)) flow.Paragraph("• " + trait);
        }

        /// <summary>What the mob does, read from the components of its prefab and its numbers.</summary>
        private static List<string> Traits(MobData mob)
        {
            var traits = new List<string>();
            if (mob.prefab == null) return traits;

            if (Has<ZigzagMovement>(mob)) traits.Add("Приближается зигзагом");
            if (Has<ChaseMovement>(mob))
                traits.Add(mob.keepDistance > 0f ? $"Держится на расстоянии около {mob.keepDistance:0.#}"
                    : mob.crowd.encircleRadius > 0f ? "Окружает героя вместе с остальными"
                    : mob.crowd.leadSeconds >= 1f ? "Бежит наперерез" : "Идёт прямо на героя");
            if (Has<FlankMovement>(mob)) traits.Add("Обходит толпу и нападает с другой стороны");
            if (Has<DashMovement>(mob))
                traits.Add($"Целится {mob.dash.aimSeconds:0.#} с, рывок раз в {mob.dash.dashInterval:0.#} с");

            if (Has<BossPhases>(mob) && mob.phases.Count > 0)
            {
                for (int i = 0; i < mob.phases.Count; i++)
                {
                    BossPhase phase = mob.phases[i];
                    var attacks = new List<string>();
                    if (phase.shooter.projectilePrefab != null) attacks.Add(Shots(phase.shooter));
                    if (phase.spell.zonePrefab != null) attacks.Add(Spell(phase.spell));
                    string when = i == 0 ? "" : $" (с {phase.startsAtHealth * 100f:0}% HP)";
                    traits.Add($"Фаза {i + 1}{when}: {string.Join("; ", attacks)}");
                }
            }
            else
            {
                if (Has<ShooterAttack>(mob) && mob.shooter.projectilePrefab != null)
                    traits.Add(Capital(Shots(mob.shooter)) + (mob.shooter.leadFactor > 0f ? ", с упреждением" : ""));
                if (Has<SpellCasterAttack>(mob) && mob.spell.zonePrefab != null) traits.Add(Capital(Spell(mob.spell)));
            }

            if (Has<RuneThrower>(mob))
                traits.Add($"Раз в {mob.thrower.throwInterval:0.#} с бросает ловушку на {mob.thrower.zone.lifetime:0.#} с: " + Effect(mob.thrower.zone));
            if (Has<WallCaster>(mob)) traits.Add($"Раз в {mob.wall.castInterval:0.#} с поднимает стену на {mob.wall.lifetime:0.#} с");
            if (Has<TrailEmitter>(mob)) traits.Add("Оставляет след: " + Effect(mob.trail));
            if (Has<DeathRune>(mob)) traits.Add("После смерти выпускает руну, она взрывается зоной: " + Effect(mob.deathRune.zone));
            if (Has<DeathSplit>(mob) && mob.split.piece != null)
                traits.Add($"При смерти распадается: {mob.split.piece.displayName} ×{mob.split.count}");
            if (mob.ignoresDodge && mob.ignoresResistance) traits.Add("Пробивает уклонение и сопротивление");
            else if (mob.ignoresDodge) traits.Add("Пробивает уклонение");
            else if (mob.ignoresResistance) traits.Add("Пробивает сопротивление");
            return traits;
        }

        private static string Shots(ShooterSettings s) => s.bulletsPerShot > 1
            ? $"стреляет {(s.spreadDegrees >= 359f ? "во все стороны" : "веером")} раз в {s.fireInterval:0.#} с, пуль: {s.bulletsPerShot}, урон {s.bulletDamage:0.#}"
            : $"стреляет раз в {s.fireInterval:0.#} с, урон {s.bulletDamage:0.#}";

        private static string Spell(SpellSettings s) =>
            $"бьёт кругами на земле раз в {s.castInterval:0.#} с, кругов: {s.circlesPerCast}, урон {s.damage:0.#}";

        private static string Effect(TrailSettings t)
        {
            switch (t.type)
            {
                case TrailType.Ice: return "лёд, замедляет и понемногу ранит";
                case TrailType.Fire: return "огонь, жжёт и после выхода";
                case TrailType.Lightning: return $"молния, урон {t.instantDamage:0.#} и оглушение на {t.stunSeconds:0.#} с";
                default: return "пустота, замедляет и ослабляет урон героя";
            }
        }

        private static bool Has<T>(MobData mob) where T : Component => mob.prefab != null && mob.prefab.GetComponent<T>() != null;
        private static string Capital(string text) => char.ToUpper(text[0]) + text.Substring(1);
        private static string Join(List<StatModifier> list) => list == null || list.Count == 0 ? "нет" : string.Join(", ", list);

        private static string Format(StatType stat, float value)
        {
            switch (stat)
            {
                case StatType.DodgeChance:
                case StatType.DamageResistance: return $"{value * 100f:0.#}%";
                case StatType.Damage:
                case StatType.Cooldown:
                case StatType.AreaRadius:
                case StatType.Range:
                case StatType.CharmXpGain:
                case StatType.ArtifactSpawnRate: return $"×{value:0.##}";
                case StatType.HealthRegen: return $"{value:0.##} в секунду";
                default: return $"{value:0.#}";
            }
        }
    }
}
