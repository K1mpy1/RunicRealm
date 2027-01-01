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
        /// <param name="withTalent">False where the talent is already shown next to it.</param>
        public static void Character(UiFlow flow, CharacterData character, FloorTier? tier, bool withTalent = true)
        {
            if (!string.IsNullOrEmpty(character.Summary)) flow.Paragraph(character.Summary);

            List<StatModifier> melted = SaveSystem.MeltedStats(character);
            bool buffed = tier.HasValue && character.ClassBuffActiveOn(tier.Value);

            flow.Heading(Loc.T("Build", "Билд"));
            flow.Row(RuneTexts.Of(character.build), RuneTexts.About(character.build), UiKit.TextMain, 0.25f);

            flow.Heading(Loc.T("Class", "Класс"));
            flow.Row(Loc.T("Class", "Класс"), StatNames.Of(character.characterClass));
            flow.Row(Loc.T("Class buff", "Баф класса"), Join(character.classBuff));
            if (tier.HasValue)
                flow.Row(Loc.T("On this floor", "На этом этаже"), buffed ? Loc.T("buff is active", "баф действует") : Loc.T("buff is not active", "баф не действует"), buffed ? UiKit.Good : UiKit.TextMuted);

            var modifiers = new List<StatModifier>(melted);
            if (buffed) modifiers.AddRange(character.classBuff);
            flow.Heading(tier.HasValue ? Loc.T("Stats on this floor", "Характеристики на этом этаже") : Loc.T("Stats", "Характеристики"));
            foreach (StatType stat in ShownStats)
            {
                float start = character.baseStats.Get(stat), final = StatMath.Final(stat, start, modifiers);
                if (Mathf.Approximately(start, final)) flow.Row(StatNames.Of(stat), Format(stat, final));
                else flow.Row(StatNames.Of(stat),
                    $"{Format(stat, final)}  <color={UiKit.Hex(UiKit.TextMuted)}>({Loc.T("base", "база")} {Format(stat, start)})</color>", UiKit.Good);
            }

            flow.Heading(Loc.T("Runes", "Руны"));
            RuneData first = character.startingRune;
            if (first != null) Rune(flow, character.specialRunes.Contains(first) ? Loc.T("starting, special", "стартовая, особая") : Loc.T("starting", "стартовая"), first);
            foreach (RuneData rune in character.specialRunes)
            {
                if (rune != null && rune != first) Rune(flow, Loc.T("special", "особая"), rune);
            }

            TalentData talent = withTalent ? TalentRoster.Of(character) : null;
            if (talent != null)
            {
                flow.Heading(Loc.T("Talent (Space)", "Талант (пробел)"));
                flow.Entry(UiKit.Glyph(talent), talent.color, talent.Title, TalentTexts.Cooldown(talent), About(talent));
            }

            flow.Heading(Loc.T("Permanent bonuses from artifacts", "Постоянные бонусы из артефактов"));
            if (melted.Count > 0) flow.Paragraph(Join(melted), UiKit.Accent);
            else flow.Paragraph(Loc.T("Nothing yet: artifacts give them after you win a level.", "Пока нет: их дают артефакты после победы на уровне."), UiKit.TextMuted);
        }

        private static void Rune(UiFlow flow, string kind, RuneData rune) =>
            flow.Entry(UiKit.Glyph(rune), rune.color, rune.Title, kind, rune.Summary);

        // ---------- Talent ----------

        private static string About(TalentData talent) =>
            $"{talent.Summary}\n<color={UiKit.Hex(UiKit.TextMuted)}>{TalentTexts.Stats(talent)}</color>";

        /// <summary>Opens the window with the talents. The choice is written to the save at once.</summary>
        public static void ChooseTalent(UiPopup popup, CharacterData character, System.Action onChanged) =>
            popup.Show($"{character.Title}: {Loc.T("talent", "талант")}", character.color, flow => TalentChoice(flow, character, talent =>
            {
                SaveSystem.ChooseTalent(character, talent);
                popup.Close();
                onChanged();
            }));

        /// <summary>All talents as buttons: the chosen one is marked, those not bought yet show their price.</summary>
        private static void TalentChoice(UiFlow flow, CharacterData character, System.Action<TalentData> onPick)
        {
            flow.Paragraph(Loc.T("The skill on Space. A talent bought in the shop is open for every hero.",
                "Навык на пробел. Купленный в магазине талант открыт всем героям."), UiKit.TextMuted);
            TalentData chosen = TalentRoster.Of(character);
            foreach (TalentData talent in TalentRoster.Current.talents)
            {
                if (talent == null) continue;
                TalentData pick = talent;
                bool open = TalentRoster.IsOpen(talent);
                string note = open ? TalentTexts.Cooldown(talent)
                    : Loc.T($"in the shop for {talent.price} shards", $"в магазине за {talent.price} осколков");
                flow.Choice("Talent " + talent.name, UiKit.Glyph(talent), talent.color, talent.Title, note, About(talent),
                    talent == chosen, open ? () => onPick(pick) : (UnityEngine.Events.UnityAction)null);
            }
        }

        // ---------- Floor ----------

        public static void Floor(UiFlow flow, FloorData floor, float[] chances, ArtifactType priority)
        {
            if (!string.IsNullOrEmpty(floor.Summary)) flow.Paragraph(floor.Summary);

            flow.Heading(Loc.T("Which artifacts drop", "Какие артефакты выпадают"));
            flow.Paragraph((floor.bonusArtifactType != ArtifactType.None
                ? Loc.T($"The floor gives {StatNames.Of(floor.bonusArtifactType)} more often.", $"Этаж чаще даёт тип «{StatNames.Of(floor.bonusArtifactType)}».") : Loc.T("A neutral floor.", "Нейтральный этаж."))
                + Loc.T(" Chances with the chosen priority:", " Шансы с учётом выбранного приоритета:"), UiKit.TextMuted);
            for (int i = 0; i < chances.Length; i++)
                flow.Bar(StatNames.Of((ArtifactType)i), chances[i], UiKit.Of((ArtifactType)i), (ArtifactType)i == priority);

            WaveConfig waves = LevelLoadout.WavesOf(floor);
            if (waves == null) return;
            flow.Heading(Loc.T("Enemies", "Противники"));
            flow.Row(Loc.T("Waves", "Волн"), waves.waves.Length.ToString());
            if (waves.boss != null) flow.Row(Loc.T("Boss", "Босс"), waves.boss.Title, UiKit.Accent);
            var names = new List<string>();
            foreach (MobData mob in MobsOf(new[] { waves }))
            {
                if (mob != waves.boss) names.Add(mob.Title);
            }
            flow.Space(6f);
            flow.Paragraph(string.Join(", ", names));
        }

        /// <summary>Every mob of these waves once, in order of appearance, with the pieces of splitting mobs; the bosses are the last.</summary>
        public static List<MobData> MobsOf(IReadOnlyList<WaveConfig> configs)
        {
            var result = new List<MobData>();
            foreach (WaveConfig config in configs)
            {
                foreach (WaveDefinition wave in config.waves)
                {
                    foreach (WaveEntry entry in wave.mobs) AddWithPieces(result, entry.mob);
                }
                foreach (WaveEntry entry in config.bossEscort) AddWithPieces(result, entry.mob);
            }

            List<MobData> bosses = BossesOf(configs);
            result.RemoveAll(bosses.Contains);
            result.AddRange(bosses);
            return result;
        }

        public static List<MobData> BossesOf(IReadOnlyList<WaveConfig> configs)
        {
            var result = new List<MobData>();
            foreach (WaveConfig config in configs)
            {
                if (config.boss != null && !result.Contains(config.boss)) result.Add(config.boss);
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
            if (!string.IsNullOrEmpty(mob.Summary)) flow.Paragraph(mob.Summary);

            flow.Heading(Loc.T("Base stats", "Базовые характеристики"));
            flow.Row("HP", $"{mob.maxHealth * balance.MobHealthFactor(1f):0}");
            flow.Row(Loc.T("Touch damage", "Урон касанием"), $"{mob.contactDamage:0.#}");
            flow.Row(Loc.T("Speed", "Скорость"), Has<DashMovement>(mob) ? Loc.T($"dash {mob.dash.dashSpeed:0.#}", $"рывок {mob.dash.dashSpeed:0.#}") : $"{mob.moveSpeed:0.#}");
            flow.Row(Loc.T("Charm XP", "Опыт чар"), $"{mob.charmXp:0.#}");
            flow.Paragraph(Loc.T("HP and damage grow with every wave.", "С каждой волной HP и урон растут."), UiKit.TextMuted);

            flow.Heading(Loc.T("Features", "Особенности"));
            foreach (string trait in Traits(mob)) flow.Paragraph("• " + trait);
        }

        /// <summary>What the mob does, read from the components of its prefab and its numbers.</summary>
        private static List<string> Traits(MobData mob)
        {
            var traits = new List<string>();
            if (mob.prefab == null) return traits;

            if (Has<ZigzagMovement>(mob)) traits.Add(Loc.T("Approaches in a zigzag", "Приближается зигзагом"));
            if (Has<ChaseMovement>(mob))
                traits.Add(mob.keepDistance > 0f ? Loc.T($"Keeps a distance of about {mob.keepDistance:0.#}", $"Держится на расстоянии около {mob.keepDistance:0.#}")
                    : mob.crowd.encircleRadius > 0f ? Loc.T("Surrounds the hero together with the others", "Окружает героя вместе с остальными")
                    : mob.crowd.leadSeconds >= 1f ? Loc.T("Runs to cut you off", "Бежит наперерез") : Loc.T("Goes straight at the hero", "Идёт прямо на героя"));
            if (Has<FlankMovement>(mob)) traits.Add(Loc.T("Goes around the crowd and attacks from another side", "Обходит толпу и нападает с другой стороны"));
            if (Has<DashMovement>(mob))
                traits.Add(Loc.T($"Aims for {mob.dash.aimSeconds:0.#} s, dashes every {mob.dash.dashInterval:0.#} s", $"Целится {mob.dash.aimSeconds:0.#} с, рывок раз в {mob.dash.dashInterval:0.#} с"));

            if (Has<BossPhases>(mob) && mob.phases.Count > 0)
            {
                for (int i = 0; i < mob.phases.Count; i++)
                {
                    BossPhase phase = mob.phases[i];
                    var attacks = new List<string>();
                    if (phase.shooter.projectilePrefab != null) attacks.Add(Shots(phase.shooter));
                    if (phase.spell.zonePrefab != null) attacks.Add(Spell(phase.spell));
                    string when = i == 0 ? "" : Loc.T($" (from {phase.startsAtHealth * 100f:0}% HP)", $" (с {phase.startsAtHealth * 100f:0}% HP)");
                    traits.Add($"{Loc.T("Phase", "Фаза")} {i + 1}{when}: {string.Join("; ", attacks)}");
                }
            }
            else
            {
                if (Has<ShooterAttack>(mob) && mob.shooter.projectilePrefab != null)
                    traits.Add(Capital(Shots(mob.shooter)) + (mob.shooter.leadFactor > 0f ? Loc.T(", leads its shots", ", с упреждением") : ""));
                if (Has<SpellCasterAttack>(mob) && mob.spell.zonePrefab != null) traits.Add(Capital(Spell(mob.spell)));
            }

            if (Has<RuneThrower>(mob))
                traits.Add(Loc.T($"Every {mob.thrower.throwInterval:0.#} s throws a trap that lasts {mob.thrower.zone.lifetime:0.#} s: ", $"Раз в {mob.thrower.throwInterval:0.#} с бросает ловушку на {mob.thrower.zone.lifetime:0.#} с: ") + Effect(mob.thrower.zone));
            if (Has<WallCaster>(mob)) traits.Add(Loc.T($"Every {mob.wall.castInterval:0.#} s raises a wall for {mob.wall.lifetime:0.#} s", $"Раз в {mob.wall.castInterval:0.#} с поднимает стену на {mob.wall.lifetime:0.#} с"));
            if (Has<TrailEmitter>(mob)) traits.Add(Loc.T("Leaves a trail: ", "Оставляет след: ") + Effect(mob.trail));
            if (Has<DeathRune>(mob)) traits.Add(Loc.T("Releases a rune on death, it explodes into a zone: ", "После смерти выпускает руну, она взрывается зоной: ") + Effect(mob.deathRune.zone));
            if (Has<DeathSplit>(mob) && mob.split.piece != null)
                traits.Add(Loc.T($"Splits on death: {mob.split.piece.Title} ×{mob.split.count}", $"При смерти распадается: {mob.split.piece.Title} ×{mob.split.count}"));
            if (mob.ignoresDodge && mob.ignoresResistance) traits.Add(Loc.T("Pierces dodge and resistance", "Пробивает уклонение и сопротивление"));
            else if (mob.ignoresDodge) traits.Add(Loc.T("Pierces dodge", "Пробивает уклонение"));
            else if (mob.ignoresResistance) traits.Add(Loc.T("Pierces resistance", "Пробивает сопротивление"));
            return traits;
        }

        private static string Shots(ShooterSettings s) => s.bulletsPerShot > 1
            ? (s.spreadDegrees >= 359f ? Loc.T("shoots in all directions", "стреляет во все стороны") : Loc.T("shoots in a fan", "стреляет веером"))
                + Loc.T($" every {s.fireInterval:0.#} s, bullets: {s.bulletsPerShot}, damage {s.bulletDamage:0.#}", $" раз в {s.fireInterval:0.#} с, пуль: {s.bulletsPerShot}, урон {s.bulletDamage:0.#}")
            : Loc.T($"shoots every {s.fireInterval:0.#} s, damage {s.bulletDamage:0.#}", $"стреляет раз в {s.fireInterval:0.#} с, урон {s.bulletDamage:0.#}");

        private static string Spell(SpellSettings s) =>
            Loc.T($"strikes with circles on the ground every {s.castInterval:0.#} s, circles: {s.circlesPerCast}, damage {s.damage:0.#}", $"бьёт кругами на земле раз в {s.castInterval:0.#} с, кругов: {s.circlesPerCast}, урон {s.damage:0.#}");

        private static string Effect(TrailSettings t)
        {
            switch (t.type)
            {
                case TrailType.Ice: return Loc.T("ice, slows and hurts a little", "лёд, замедляет и понемногу ранит");
                case TrailType.Fire: return Loc.T("fire, burns even after you leave it", "огонь, жжёт и после выхода");
                case TrailType.Lightning: return Loc.T($"lightning, damage {t.instantDamage:0.#} and a stun for {t.stunSeconds:0.#} s", $"молния, урон {t.instantDamage:0.#} и оглушение на {t.stunSeconds:0.#} с");
                default: return Loc.T("void, slows and weakens the damage of the hero", "пустота, замедляет и ослабляет урон героя");
            }
        }

        private static bool Has<T>(MobData mob) where T : Component => mob.prefab != null && mob.prefab.GetComponent<T>() != null;
        private static string Capital(string text) => char.ToUpper(text[0]) + text.Substring(1);
        private static string Join(List<StatModifier> list) => list == null || list.Count == 0 ? Loc.T("none", "нет") : string.Join(", ", list);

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
                case StatType.HealthRegen: return Loc.T($"{value:0.##} per second", $"{value:0.##} в секунду");
                default: return $"{value:0.#}";
            }
        }
    }
}
