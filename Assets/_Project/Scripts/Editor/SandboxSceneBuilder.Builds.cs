using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace RunicRealm.EditorTools
{
    /// <summary>
    /// The runes of the four builds (Guardian, Duelist, Volley, Field) and the four characters made for them:
    /// 8 common runes, 4 for each floor, 2 special ones for each new character; the first three characters get a second special one. Existing assets are never overwritten,
    /// so the numbers can be tuned in the Inspector and the menu item can be run again.
    /// </summary>
    public static partial class SandboxSceneBuilder
    {
        private const string WindHeroPath = CharactersFolder + "/WindHero.asset";
        private const string BloodHeroPath = CharactersFolder + "/BloodHero.asset";
        private const string SpiritHeroPath = CharactersFolder + "/SpiritHero.asset";
        private const string AlchemistPath = CharactersFolder + "/Alchemist.asset";
        private const float NormalRunSpeed = 8f; // runes that recharge by running take their normal time at this speed

        [MenuItem("RunicRealm/Add Build Runes And Heroes")]
        public static void AddBuildContent()
        {
            EnsureBuildContent();
            CheckRuneSymbols();
            Debug.Log("[SandboxSceneBuilder] Build runes and heroes are in place");
        }

        private static void EnsureBuildContent()
        {
            BuildPrefabs p = EnsureBuildPrefabs();
            List<RuneData> runes = EnsureCommonBuildRunes(p);
            runes.AddRange(EnsureFloorRunes(p));

            RuneData phantomSlash = Rune("Special_PhantomSlash", "Phantom Slash", RuneCategory.CharacterSpecial, RuneBuild.Duelist, p.slash, new Color(0.5f, 1f, 0.9f),
                "Широкий взмах клинком. Чем быстрее бежит герой, тем чаще и сильнее удар.",
                Levels(cooldown: F(1.1f, 1.05f, 1f, 0.9f, 0.8f), damage: F(14, 19, 26, 36, 48), range: F(3f, 3.2f, 3.4f, 3.6f, 3.8f), count: N(1, 1, 1, 1, 2)),
                r => { r.effects.critChance = 0.25f; r.effects.critMultiplier = 2.5f; Grow(r, StatType.MoveSpeed, NormalRunSpeed, 0.15f); },
                Line(-0.6f, -0.7f, 0.1f, 0.7f), Line(-0.1f, -0.7f, 0.6f, 0.7f));
            RuneData killShot = Rune("Special_KillShot", "Kill Shot", RuneCategory.CharacterSpecial, RuneBuild.Duelist, p.killShot, new Color(0.85f, 1f, 0.55f),
                "Пробивающий клинок в самого живучего врага: частые криты, раненых добивает.",
                Levels(cooldown: F(2.6f, 2.4f, 2.2f, 2f, 1.8f), damage: F(37, 53, 73, 97, 123), range: F(16), speed: 34f, count: N(1, 1, 1, 2, 2)),
                r => { r.effects.critChance = 0.35f; r.effects.critMultiplier = 2.5f; r.effects.executeBelow = 0.15f; Grow(r, StatType.MoveSpeed, NormalRunSpeed, 0.1f); },
                Line(-0.75f, 0f, 0.5f, 0f), Line(0.5f, 0f, 0.1f, 0.4f), Line(0.5f, 0f, 0.1f, -0.4f), Line(0.75f, 0.5f, 0.75f, -0.5f));

            RuneData bloodRing = Rune("Special_BloodRing", "Blood Ring", RuneCategory.CharacterSpecial, RuneBuild.Guardian, p.aura, new Color(0.95f, 0.2f, 0.3f),
                "Кровавая аура: ранит всех вокруг и лечит героя. Сильно растёт от максимального HP.",
                Levels(cooldown: F(0.5f), damage: F(3, 4.5f, 6.5f, 9, 12), radius: F(2.8f, 3.2f, 3.6f, 4f, 4.4f)),
                r => { r.effects.lifesteal = 0.04f; r.effects.lifestealMaxPerSecond = 0.025f; Grow(r, StatType.MaxHealth, 100f, 0.008f); },
                Line(0f, 0.75f, -0.5f, -0.1f), Line(0f, 0.75f, 0.5f, -0.1f), Line(-0.5f, -0.1f, -0.3f, -0.7f), Line(0.5f, -0.1f, 0.3f, -0.7f), Line(-0.3f, -0.7f, 0.3f, -0.7f));
            RuneData titanHeart = Rune("Special_TitanHeart", "Titan Heart", RuneCategory.CharacterSpecial, RuneBuild.Guardian, p.burst, new Color(1f, 0.45f, 0.5f),
                "Каждый удар сердца бьёт и отбрасывает врагов вокруг. Повышает максимальное HP.",
                Levels(cooldown: F(1.2f), damage: F(9, 13, 19, 28, 40), radius: F(3f, 3.3f, 3.6f, 3.9f, 4.2f)),
                r =>
                {
                    r.effects.push = 0.6f;
                    Grow(r, StatType.MaxHealth, 100f, 0.008f);
                    Grow(r, StatType.DamageResistance, 0.1f, 1.5f);
                    r.passivePerLevel.Add(Pct(StatType.MaxHealth, 0.03f));
                },
                Line(-0.4f, 0.75f, -0.4f, -0.75f), Line(-0.4f, 0.6f, 0.45f, 0.3f), Line(0.45f, 0.3f, -0.4f, 0f));

            RuneData wispSwarm = Rune("Special_WispSwarm", "Wisp Swarm", RuneCategory.CharacterSpecial, RuneBuild.Volley, p.swarm, new Color(0.75f, 0.6f, 1f),
                "Рой огоньков разлетается во все стороны и сам находит врагов.",
                Levels(cooldown: F(1.5f, 1.4f, 1.3f, 1.2f, 1.1f), damage: F(6, 9, 13, 19, 27), range: F(14), speed: 11f, count: N(4, 4, 5, 6, 7)),
                null,
                Line(0.5f, 0.7f, -0.5f, 0.7f), Line(-0.5f, 0.7f, -0.5f, 0f), Line(-0.5f, 0f, 0.5f, 0f), Line(0.5f, 0f, 0.5f, -0.7f), Line(0.5f, -0.7f, -0.5f, -0.7f));
            RuneData spiritGuard = Rune("Special_SpiritGuard", "Spirit Guard", RuneCategory.CharacterSpecial, RuneBuild.Volley, p.guard, new Color(0.55f, 0.6f, 1f),
                "Большие духи-стражи летают вокруг героя: бьют и останавливают врагов. Погасив пулю, страж тускнеет: пока блок не восстановится, пули пролетают.",
                Levels(cooldown: F(0.6f), damage: F(7, 10, 15, 21, 32), radius: F(2.6f, 2.7f, 2.8f, 2.9f, 3f), speed: 8f, count: N(2, 2, 3, 3, 4), block: F(3f, 2.7f, 2.4f, 2.1f, 1.8f)),
                r => r.effects.stunSeconds = 0.3f,
                Line(-0.7f, 0.6f, 0.7f, 0.6f), Line(-0.4f, 0.6f, -0.4f, -0.7f), Line(0.4f, 0.6f, 0.4f, -0.7f));

            RuneData acidFlask = Rune("Special_AcidFlask", "Acid Flask", RuneCategory.CharacterSpecial, RuneBuild.Field, p.acid, new Color(0.65f, 0.95f, 0.2f),
                "Бросает колбу с кислотой. Остаётся лужа: в ней враги получают больше урона от всего.",
                Levels(cooldown: F(2.6f, 2.4f, 2.2f, 2f, 1.9f), damage: F(12, 17, 24, 34, 48), range: F(11), radius: F(2f, 2.1f, 2.3f, 2.4f, 2.6f), speed: 13f, count: N(1, 1, 2, 2, 2)),
                r => { r.element = RuneElement.Poison; r.effects.vulnerability = 0.15f; r.effects.vulnerabilitySeconds = 1.5f; },
                Line(-0.6f, -0.7f, -0.6f, 0.7f), Line(-0.6f, 0.7f, 0.6f, -0.7f), Line(0.6f, -0.7f, 0.6f, 0.7f));
            RuneData toxicMist = Rune("Special_ToxicMist", "Toxic Mist", RuneCategory.CharacterSpecial, RuneBuild.Field, p.aura, new Color(0.4f, 0.8f, 0.35f),
                "Ядовитый туман вокруг героя: враги слабеют и после выхода. Повышает радиус рун и опыт чар.",
                Levels(cooldown: F(1f), damage: F(4, 6, 9, 13, 19), radius: F(3f, 3.4f, 3.7f, 4f, 4.4f)),
                r =>
                {
                    r.element = RuneElement.Poison;
                    r.effects.burnShare = 0.6f;
                    r.effects.burnSeconds = 3f;
                    r.passivePerLevel.Add(Pct(StatType.AreaRadius, 0.02f));
                    r.passivePerLevel.Add(Pct(StatType.CharmXpGain, 0.02f));
                },
                Line(-0.75f, 0.3f, -0.35f, 0.75f), Line(-0.35f, 0.75f, 0.1f, 0.3f), Line(0.1f, 0.3f, 0.6f, 0.75f), Line(-0.6f, -0.75f, -0.1f, -0.3f), Line(-0.1f, -0.3f, 0.35f, -0.75f), Line(0.35f, -0.75f, 0.75f, -0.3f));

            // Second special runes of the first three characters: they start with the first one and find this one on their floor
            RuneData starfall = Rune("Special_Starfall", "Starfall", RuneCategory.CharacterSpecial, RuneBuild.Volley, AssetDatabase.LoadAssetAtPath<LightningRune>(LightningRunePrefabPath), new Color(1f, 0.85f, 0.5f),
                "Звёзды падают с неба на случайных врагов и взрываются, задевая соседних.",
                Levels(cooldown: F(2.6f, 2.4f, 2.2f, 2f, 1.8f), damage: F(18, 25, 34, 42, 54), range: F(14), radius: F(1.8f, 1.9f, 2f, 2.1f, 2.2f), count: N(2, 2, 3, 4, 5)),
                null,
                Line(-0.6f, 0.7f, 0f, 0.2f), Line(0f, 0.2f, 0.6f, 0.7f), Line(-0.6f, 0f, 0f, -0.5f), Line(0f, -0.5f, 0.6f, 0f));
            RuneData boulder = Rune("Special_Boulder", "Boulder", RuneCategory.CharacterSpecial, RuneBuild.Guardian, AssetDatabase.LoadAssetAtPath<AreaStrikeRune>(FireballRunePrefabPath), new Color(0.75f, 0.55f, 0.35f),
                "Герой бросает тяжёлый валун: он глушит всех, на кого упал. Растёт от максимального HP.",
                Levels(cooldown: F(3f, 2.8f, 2.6f, 2.4f, 2.2f), damage: F(26, 36, 48, 62, 70), range: F(10), radius: F(2.2f, 2.4f, 2.6f, 2.8f, 3f), speed: 11f, count: N(1, 1, 1, 2, 2)),
                r => { r.effects.stunSeconds = 0.5f; r.effects.push = 0.8f; Grow(r, StatType.MaxHealth, 100f, 0.006f); },
                Line(0f, 0.75f, 0f, 0f), Line(0f, 0f, -0.6f, -0.7f), Line(0f, 0f, 0.6f, -0.7f));
            RuneData stormCloud = Rune("Special_StormCloud", "Storm Cloud", RuneCategory.CharacterSpecial, RuneBuild.None, p.zone, new Color(0.5f, 0.7f, 0.95f),
                "Грозовая туча повисает над врагами: ранит и замедляет всех под ней. Повышает урон всех рун.",
                Levels(cooldown: F(4f, 3.8f, 3.6f, 3.3f, 3f), damage: F(6, 8, 11, 16, 22), range: F(11), radius: F(2.4f, 2.6f, 2.8f, 3f, 3.2f), count: N(1, 1, 2, 2, 3), seconds: F(3f, 3.2f, 3.5f, 3.7f, 4f)),
                r => { r.element = RuneElement.Lightning; r.effects.slow = 0.25f; r.effects.slowSeconds = 0.8f; r.passivePerLevel.Add(Pct(StatType.Damage, 0.02f)); },
                Line(0.4f, 0.75f, 0.4f, -0.4f), Line(0.4f, -0.4f, 0f, -0.75f), Line(0f, -0.75f, -0.4f, -0.4f));
            AddSpecial(HighCharacterPath, starfall);
            AddSpecial(LowCharacterPath, boulder);
            AddSpecial(CharacterPath, stormCloud);

            runes.AddRange(new[] { phantomSlash, killShot, bloodRing, titanHeart, wispSwarm, spiritGuard, acidFlask, toxicMist, starfall, boulder, stormCloud });
            var pool = AssetDatabase.LoadAssetAtPath<RunePool>(RunePoolPath);
            foreach (RuneData rune in runes)
            {
                if (!pool.runes.Contains(rune)) pool.runes.Add(rune);
            }
            EditorUtility.SetDirty(pool);

            AssignOldBuilds();
            TuneControlFactors();

            var wind = EnsureAsset<CharacterData>(WindHeroPath, c =>
            {
                FillHero(c, "Странник ветра", "Самый быстрый и самый хрупкий. Не стреляет: рубит на бегу, и чем быстрее бежит, тем сильнее.",
                    CharacterClass.Upper, RuneBuild.Duelist, ArtifactType.Agility, new Color(0.45f, 0.95f, 0.88f), phantomSlash, killShot);
                c.baseStats = new CharacterBaseStats { maxHealth = 75f, moveSpeed = 9.5f, dodgeChance = 0.2f, damageResistance = 0f, damage = 1.15f };
                c.classBuff = new List<StatModifier> { Pct(StatType.MoveSpeed, 0.15f), Pct(StatType.Damage, 0.15f), Pct(StatType.Cooldown, -0.1f) };
                c.symbol = new[] { Line(-0.7f, 0.45f, 0.35f, 0.45f), Line(0.35f, 0.45f, 0.7f, 0.75f), Line(-0.45f, 0f, 0.7f, 0f), Line(-0.7f, -0.45f, 0.35f, -0.45f), Line(0.35f, -0.45f, 0.7f, -0.75f) };
            });
            var blood = EnsureAsset<CharacterData>(BloodHeroPath, c =>
            {
                FillHero(c, "Кровавый страж", "Стоит в самой гуще. Ауры ранят врагов и лечат его, а сила растёт вместе с запасом HP.",
                    CharacterClass.Lower, RuneBuild.Guardian, ArtifactType.Survival, new Color(0.92f, 0.32f, 0.36f), bloodRing, titanHeart);
                c.baseStats = new CharacterBaseStats { maxHealth = 150f, healthRegen = 0.5f, moveSpeed = 6.5f, dodgeChance = 0f, damageResistance = 0.15f, damage = 0.95f, areaRadius = 1.1f };
                c.classBuff = new List<StatModifier> { Pct(StatType.MaxHealth, 0.2f), Flat(StatType.HealthRegen, 1f), Pct(StatType.AreaRadius, 0.15f) };
                c.symbol = new[] { Line(0f, 0.75f, -0.5f, -0.1f), Line(0f, 0.75f, 0.5f, -0.1f), Line(-0.5f, -0.1f, 0f, -0.7f), Line(0.5f, -0.1f, 0f, -0.7f) };
            });
            var spirit = EnsureAsset<CharacterData>(SpiritHeroPath, c =>
            {
                FillHero(c, "Призыватель", "За него сражаются духи: сами ищут врагов и прикрывают от пуль. Любит чар «+1 снаряд».",
                    CharacterClass.General, RuneBuild.Volley, ArtifactType.Magic, new Color(0.72f, 0.56f, 1f), wispSwarm, spiritGuard);
                c.baseStats = new CharacterBaseStats { maxHealth = 90f, moveSpeed = 8f, dodgeChance = 0.1f, damageResistance = 0.05f, cooldown = 0.95f, range = 1.1f };
                c.classBuff = new List<StatModifier> { Pct(StatType.MaxHealth, 0.08f), Pct(StatType.Range, 0.08f), Pct(StatType.Cooldown, -0.06f) };
                c.symbol = new[] { Line(0f, 0.75f, 0.35f, 0.35f), Line(0.35f, 0.35f, 0f, -0.05f), Line(0f, -0.05f, -0.35f, 0.35f), Line(-0.35f, 0.35f, 0f, 0.75f), Line(-0.55f, -0.2f, -0.55f, -0.7f), Line(0f, -0.35f, 0f, -0.75f), Line(0.55f, -0.2f, 0.55f, -0.7f) };
            });
            var alchemist = EnsureAsset<CharacterData>(AlchemistPath, c =>
            {
                FillHero(c, "Алхимик", "Заливает поле кислотой и ядом. Враги в лужах слабеют, а чары копятся быстрее.",
                    CharacterClass.General, RuneBuild.Field, ArtifactType.Efficiency, new Color(0.65f, 0.85f, 0.25f), acidFlask, toxicMist);
                c.baseStats = new CharacterBaseStats { maxHealth = 100f, moveSpeed = 7.5f, dodgeChance = 0.05f, damageResistance = 0.1f, areaRadius = 1.1f, charmXpGain = 1.15f, artifactSpawnRate = 1.1f };
                c.classBuff = new List<StatModifier> { Pct(StatType.MaxHealth, 0.05f), Pct(StatType.AreaRadius, 0.08f), Pct(StatType.CharmXpGain, 0.1f) };
                c.symbol = new[] { Line(-0.2f, 0.75f, 0.2f, 0.75f), Line(-0.2f, 0.75f, -0.2f, 0.15f), Line(0.2f, 0.75f, 0.2f, 0.15f), Line(-0.2f, 0.15f, -0.6f, -0.7f), Line(0.2f, 0.15f, 0.6f, -0.7f), Line(-0.6f, -0.7f, 0.6f, -0.7f), Line(-0.4f, -0.25f, 0.4f, -0.25f) };
            });
            AddToRoster(wind, blood, spirit, alchemist);

            AssetDatabase.SaveAssets();
        }

        // ---------- Common runes ----------

        private static List<RuneData> EnsureCommonBuildRunes(BuildPrefabs p) => new List<RuneData>
        {
            Rune("FrostAura", "Frost Aura", RuneCategory.Common, RuneBuild.Guardian, p.aura, new Color(0.5f, 0.85f, 1f),
                "Морозная аура: враги рядом с героем двигаются медленнее и понемногу теряют HP.",
                Levels(cooldown: F(0.5f), damage: F(1, 1.4f, 2, 2.8f, 4), radius: F(3f, 3.5f, 4f, 4.5f, 5f)),
                r => { r.effects.slow = 0.35f; r.effects.slowSeconds = 0.8f; Grow(r, StatType.MaxHealth, 100f, 0.004f); },
                Line(-0.75f, 0f, 0.75f, 0f), Line(-0.38f, 0.65f, 0.38f, -0.65f), Line(0.38f, 0.65f, -0.38f, -0.65f)),

            Rune("Thorns", "Thorns", RuneCategory.Common, RuneBuild.Guardian, p.thorns, new Color(0.8f, 0.5f, 0.3f),
                "Когда героя ранят, шипы бьют и отбрасывают всех вокруг. Даёт немного сопротивления.",
                Levels(cooldown: F(1), damage: F(16, 24, 35, 50, 72), radius: F(3f, 3.3f, 3.6f, 4f, 4.4f)),
                r => { r.effects.push = 1.2f; Grow(r, StatType.MaxHealth, 100f, 0.006f); r.passivePerLevel.Add(Flat(StatType.DamageResistance, 0.01f)); },
                Line(-0.75f, 0.4f, -0.4f, -0.4f), Line(-0.4f, -0.4f, 0f, 0.4f), Line(0f, 0.4f, 0.4f, -0.4f), Line(0.4f, -0.4f, 0.75f, 0.4f)),

            Rune("RuneShield", "Rune Shield", RuneCategory.Common, RuneBuild.Guardian, p.shield, new Color(0.55f, 0.8f, 0.95f),
                "Щит принимает урон вместо HP, даже от пробивающих атак. Разбитый щит взрывается.",
                Levels(cooldown: F(10f, 9.5f, 9f, 8.5f, 8f), damage: F(15, 22, 30, 40, 55), radius: F(3f, 3.2f, 3.5f, 3.7f, 4f)),
                r => { r.effects.push = 2f; Grow(r, StatType.MaxHealth, 100f, 0.008f); },
                Line(-0.6f, 0.7f, 0.6f, 0.7f), Line(-0.6f, 0.7f, -0.6f, -0.1f), Line(0.6f, 0.7f, 0.6f, -0.1f), Line(-0.6f, -0.1f, 0f, -0.75f), Line(0.6f, -0.1f, 0f, -0.75f)),

            Rune("SpearThrust", "Spear Thrust", RuneCategory.Common, RuneBuild.Duelist, p.thrust, new Color(1f, 0.95f, 0.6f),
                "Мощный укол копьём сквозь врагов. Заряжается от бега и растёт от скорости.",
                Levels(cooldown: F(1.4f, 1.3f, 1.2f, 1.1f, 1f), damage: F(22, 32, 46, 66, 95), range: F(4.5f, 4.7f, 5f, 5.2f, 5.5f), radius: F(0.5f), count: N(1, 1, 1, 2, 2)),
                r => { r.effects.critChance = 0.15f; r.effects.critMultiplier = 2.5f; Grow(r, StatType.MoveSpeed, NormalRunSpeed, 0.12f); },
                Line(-0.7f, -0.7f, 0.7f, 0.7f), Line(0.7f, 0.7f, 0.7f, 0.1f), Line(0.7f, 0.7f, 0.1f, 0.7f)),

            Rune("BladeBoomerang", "Blade Boomerang", RuneCategory.Common, RuneBuild.Duelist, p.boomerang, new Color(0.7f, 0.95f, 0.7f),
                "Клинок пролетает сквозь всех врагов и возвращается. Растёт от скорости героя.",
                Levels(cooldown: F(2f, 1.9f, 1.8f, 1.6f, 1.5f), damage: F(12, 17, 24, 34, 48), range: F(8f, 8f, 8.5f, 8.5f, 9f), speed: 14f, count: N(1, 1, 2, 2, 3)),
                r => Grow(r, StatType.MoveSpeed, NormalRunSpeed, 0.1f),
                Line(-0.4f, 0.75f, 0.5f, 0f), Line(0.5f, 0f, -0.4f, -0.75f)),

            Rune("ChainLightning", "Chain Lightning", RuneCategory.Common, RuneBuild.Volley, p.chain, new Color(0.55f, 0.65f, 1f),
                "Молния бьёт ближайшего врага и перескакивает на соседних.",
                Levels(cooldown: F(1.7f, 1.6f, 1.5f, 1.35f, 1.2f), damage: F(12, 17, 25, 35, 50), range: F(11), radius: F(4.5f), count: N(3, 4, 5, 6, 8)),
                null,
                Line(-0.75f, 0.6f, -0.25f, 0.6f), Line(-0.25f, 0.6f, -0.25f, 0f), Line(-0.25f, 0f, 0.25f, 0f), Line(0.25f, 0f, 0.25f, -0.6f), Line(0.25f, -0.6f, 0.75f, -0.6f)),

            Rune("SpiritLantern", "Spirit Lantern", RuneCategory.Common, RuneBuild.Volley, p.familiar, new Color(0.6f, 1f, 0.95f),
                "Духи летают рядом с героем и сами стреляют по врагам.",
                Levels(cooldown: F(1.3f, 1.2f, 1.1f, 1f, 0.9f), damage: F(16, 21, 28, 38, 52), range: F(11), speed: 15f, count: N(1, 2, 2, 3, 3)),
                null,
                Line(-0.7f, 0.7f, 0f, 0.7f), Line(-0.7f, 0.7f, -0.7f, 0f), Line(0.7f, -0.7f, 0f, -0.7f), Line(0.7f, -0.7f, 0.7f, 0f)),

            Rune("LavaPool", "Lava Pool", RuneCategory.Common, RuneBuild.Field, p.zone, new Color(1f, 0.35f, 0.1f),
                "Под случайными врагами разливается лава. Жжёт, пока враг в ней, и ещё немного после.",
                Levels(cooldown: F(3.5f, 3.3f, 3.1f, 2.8f, 2.6f), damage: F(8, 11, 15, 20, 27), range: F(10), radius: F(1.8f, 1.9f, 2f, 2.2f, 2.4f), count: N(1, 1, 2, 2, 3), seconds: F(3f, 3.2f, 3.5f, 3.7f, 4f)),
                r => { r.effects.burnShare = 0.5f; r.effects.burnSeconds = 2f; },
                Line(-0.6f, 0.75f, -0.6f, -0.7f), Line(-0.6f, -0.7f, 0.7f, -0.7f)),
        };

        // ---------- Floor runes ----------

        private static List<RuneData> EnsureFloorRunes(BuildPrefabs p)
        {
            var low = AssetDatabase.LoadAssetAtPath<FloorData>(LowFloorPath);
            var mid = AssetDatabase.LoadAssetAtPath<FloorData>(FloorPath);
            var high = AssetDatabase.LoadAssetAtPath<FloorData>(HighFloorPath);
            const RuneCategory floorRune = RuneCategory.FloorUnique;

            return new List<RuneData>
            {
                // High floor: fast mobs that are hard to hit, a lot of bullets, dodge and resistance do not help
                Rune("High_WindBlades", "Wind Blades", floorRune, RuneBuild.Volley, p.homing, new Color(0.7f, 1f, 0.8f),
                    "Лезвия ветра сами поворачивают за врагом: от них не увернуться зигзагом.",
                    Levels(cooldown: F(1.1f, 1.05f, 1f, 0.9f, 0.8f), damage: F(10, 14, 20, 29, 42), range: F(14), speed: 18f, count: N(2, 2, 3, 3, 4)),
                    r => r.floor = high,
                    Line(-0.7f, 0.5f, 0.7f, 0.5f), Line(-0.7f, 0f, 0.4f, 0f), Line(-0.7f, -0.5f, 0.1f, -0.5f)),
                Rune("High_StormMirror", "Storm Mirror", floorRune, RuneBuild.Guardian, p.reflect, new Color(0.8f, 0.9f, 1f),
                    "Зеркало отбивает пулю обратно во врага. Потом перезаряжается, и пули пролетают. Повышает максимальное HP.",
                    Levels(cooldown: F(3.5f, 3.1f, 2.7f, 2.2f, 1.8f), damage: F(20, 30, 42, 60, 85), range: F(14), radius: F(3f, 3.2f, 3.4f, 3.6f, 3.8f), speed: 20f),
                    r => { r.floor = high; Grow(r, StatType.MaxHealth, 100f, 0.006f); r.passivePerLevel.Add(Pct(StatType.MaxHealth, 0.02f)); },
                    Line(-0.4f, 0.75f, -0.4f, -0.75f), Line(-0.4f, 0f, 0.5f, 0.7f), Line(-0.4f, 0f, 0.5f, -0.7f)),
                Rune("High_Tailwind", "Tailwind", floorRune, RuneBuild.Duelist, p.trail, new Color(0.55f, 0.95f, 1f),
                    "Герой бегает быстрее, а за ним остаётся режущий вихрь.",
                    Levels(cooldown: F(0.3f), damage: F(6, 9, 14, 23, 36), radius: F(1.1f, 1.2f, 1.3f, 1.4f, 1.5f), seconds: F(2f, 2.2f, 2.5f, 2.7f, 3f)),
                    r => { r.floor = high; Grow(r, StatType.MoveSpeed, NormalRunSpeed, 0.1f); r.passivePerLevel.Add(Pct(StatType.MoveSpeed, 0.02f)); },
                    Line(-0.6f, 0.5f, -0.05f, 0f), Line(-0.05f, 0f, -0.6f, -0.5f), Line(0.1f, 0.5f, 0.65f, 0f), Line(0.65f, 0f, 0.1f, -0.5f)),
                Rune("High_ThunderStep", "Thunder Step", floorRune, RuneBuild.Duelist, p.thunderStep, new Color(1f, 0.9f, 0.45f),
                    "Бег копит заряд. Рядом с врагом он бьёт громом по всем вокруг и останавливает их.",
                    Levels(cooldown: F(2.2f, 2.1f, 1.9f, 1.8f, 1.6f), damage: F(16, 22, 32, 43, 62), radius: F(3f, 3.2f, 3.5f, 3.7f, 4f)),
                    r => { r.floor = high; r.effects.stunSeconds = 0.4f; Grow(r, StatType.MoveSpeed, NormalRunSpeed, 0.12f); },
                    Line(0f, 0.75f, 0f, -0.4f), Line(-0.45f, 0f, 0f, -0.4f), Line(0.45f, 0f, 0f, -0.4f), Line(-0.6f, -0.75f, 0.6f, -0.75f)),

                // Middle floor: a big crowd on all sides
                Rune("Mid_SparkNova", "Spark Nova", floorRune, RuneBuild.Volley, p.nova, new Color(1f, 0.75f, 0.4f),
                    "Искры летят сразу во все стороны и пробивают по несколько врагов.",
                    Levels(cooldown: F(2f, 1.9f, 1.8f, 1.6f, 1.5f), damage: F(11, 15, 22, 31, 44), range: F(8), speed: 13f, count: N(8, 9, 10, 12, 14)),
                    r => r.floor = mid,
                    Line(-0.75f, 0f, 0.75f, 0f), Line(0f, 0.75f, 0f, -0.75f)),
                Rune("Mid_BlackHole", "Black Hole", floorRune, RuneBuild.Field, p.zone, new Color(0.55f, 0.3f, 0.9f),
                    "Воронка стягивает врагов в одну точку и ранит их. Хороша вместе со взрывами.",
                    Levels(cooldown: F(6f, 5.8f, 5.5f, 5.3f, 5f), damage: F(2.5f, 3.5f, 5, 8, 12), range: F(9), radius: F(3f, 3.2f, 3.5f, 3.7f, 4f), count: N(1, 1, 1, 1, 2), seconds: F(2.5f, 2.7f, 3f, 3.2f, 3.5f), push: F(7f, 7.5f, 8f, 8.5f, 9f)),
                    r => r.floor = mid,
                    Line(-0.7f, 0.7f, 0.7f, 0.7f), Line(0.7f, 0.7f, 0.7f, -0.7f), Line(0.7f, -0.7f, -0.4f, -0.7f), Line(-0.4f, -0.7f, -0.4f, 0.2f), Line(-0.4f, 0.2f, 0.2f, 0.2f)),
                Rune("Mid_Harvest", "Harvest", floorRune, RuneBuild.Guardian, p.aura, new Color(0.45f, 0.9f, 0.4f),
                    "Аура жатвы: чем больше врагов рядом, тем быстрее лечится герой.",
                    Levels(cooldown: F(0.5f), damage: F(2.5f, 3.7f, 5.5f, 8, 11), radius: F(2.5f, 2.9f, 3.3f, 3.6f, 4f)),
                    r => { r.floor = mid; r.effects.lifesteal = 0.03f; r.effects.lifestealMaxPerSecond = 0.02f; Grow(r, StatType.MaxHealth, 100f, 0.005f); },
                    Line(0.6f, 0.7f, -0.6f, 0.4f), Line(-0.6f, 0.4f, -0.6f, -0.4f), Line(-0.6f, -0.4f, 0.6f, -0.7f)),
                Rune("Mid_Earthquake", "Earthquake", floorRune, RuneBuild.Field, p.quake, new Color(0.8f, 0.6f, 0.35f),
                    "Земля дрожит далеко вокруг героя: удар по всей толпе, враги замирают.",
                    Levels(cooldown: F(4f, 3.8f, 3.5f, 3.3f, 3f), damage: F(12, 17, 24, 33, 46), radius: F(5f, 5.5f, 6f, 6.5f, 7f)),
                    r => { r.floor = mid; r.effects.stunSeconds = 0.6f; },
                    Line(-0.75f, -0.5f, 0.75f, -0.5f), Line(-0.3f, 0.7f, 0.1f, 0.2f), Line(0.1f, 0.2f, -0.15f, -0.1f), Line(-0.15f, -0.1f, 0.2f, -0.5f)),

                // Low floor: a few big mobs with a lot of HP
                Rune("Low_TitanHammer", "Titan Hammer", floorRune, RuneBuild.Duelist, p.hammer, new Color(1f, 0.6f, 0.3f),
                    "Молот падает на самого живучего врага: бьёт сильнее по большим и добивает раненых.",
                    Levels(cooldown: F(3f, 2.8f, 2.6f, 2.4f, 2.2f), damage: F(45, 66, 95, 138, 200), range: F(10), radius: F(1.6f, 1.7f, 1.8f, 1.9f, 2f), count: N(1, 1, 1, 1, 2)),
                    r => { r.floor = low; r.effects.maxHealthShare = 0.04f; r.effects.executeBelow = 0.12f; },
                    Line(-0.6f, 0.7f, 0.6f, 0.7f), Line(-0.6f, 0.7f, -0.6f, 0.2f), Line(0.6f, 0.7f, 0.6f, 0.2f), Line(-0.6f, 0.2f, 0.6f, 0.2f), Line(0f, 0.2f, 0f, -0.75f)),
                Rune("Low_StoneWall", "Stone Wall", floorRune, RuneBuild.Field, p.wall, new Color(0.7f, 0.7f, 0.75f),
                    "Стена встаёт между героем и врагом: держит, ранит и останавливает пули. Герой проходит сквозь неё.",
                    Levels(cooldown: F(7f, 6.7f, 6.3f, 6f, 5.5f), damage: F(5, 7, 10, 14, 20), range: F(8), radius: F(2f, 2.2f, 2.5f, 2.7f, 3f), count: N(1, 1, 1, 2, 2), seconds: F(3f, 3.3f, 3.7f, 4f, 4.5f), push: F(16f)),
                    r => r.floor = low,
                    Line(-0.75f, 0.35f, 0.75f, 0.35f), Line(-0.75f, -0.35f, 0.75f, -0.35f), Line(-0.75f, 0.35f, -0.75f, -0.35f), Line(0.75f, 0.35f, 0.75f, -0.35f), Line(0f, 0.35f, 0f, -0.35f)),
                Rune("Low_Curse", "Curse", floorRune, RuneBuild.Guardian, p.aura, new Color(0.7f, 0.25f, 0.75f),
                    "Большая аура проклятия: враги рядом получают больше урона от всех рун.",
                    Levels(cooldown: F(0.5f), damage: F(1, 1.5f, 2, 3, 4), radius: F(4f, 4.5f, 5f, 5.5f, 6f)),
                    r => { r.floor = low; r.effects.vulnerability = 0.2f; r.effects.vulnerabilitySeconds = 1f; Grow(r, StatType.MaxHealth, 100f, 0.005f); },
                    Line(-0.5f, 0.7f, 0.5f, 0.7f), Line(-0.5f, -0.7f, 0.5f, -0.7f), Line(-0.5f, 0.7f, 0.5f, -0.7f), Line(0.5f, 0.7f, -0.5f, -0.7f)),
                Rune("Low_RuneMines", "Rune Mines", floorRune, RuneBuild.Field, p.mines, new Color(1f, 0.5f, 0.55f),
                    "Герой оставляет за собой мины. Мина взрывается под первым врагом.",
                    Levels(cooldown: F(1.6f, 1.5f, 1.4f, 1.3f, 1.2f), damage: F(28, 38, 52, 70, 95), radius: F(2f, 2.1f, 2.3f, 2.4f, 2.6f), count: N(1, 1, 2, 2, 3), seconds: F(8f)),
                    r => { r.floor = low; r.effects.push = 1f; },
                    Line(-0.6f, 0.7f, 0f, 0f), Line(0.6f, 0.7f, 0f, 0f), Line(0f, 0f, 0f, -0.75f), Line(-0.4f, -0.75f, 0.4f, -0.75f)),
            };
        }

        // ---------- Prefabs ----------

        private class BuildPrefabs
        {
            public RuneBehaviour aura, thorns, shield, thrust, slash, boomerang, chain, familiar, zone, homing, reflect, trail,
                thunderStep, nova, quake, hammer, wall, mines, burst, killShot, swarm, guard, acid;
        }

        private static BuildPrefabs EnsureBuildPrefabs()
        {
            var visual = AssetDatabase.LoadAssetAtPath<LightningVisual>(LightningVisualPath);
            Projectile homing = Shot("HomingShot", 0.35f, pierce: 0, homingDegrees: 320f, returns: false);
            Projectile wisp = Shot("WispShot", 0.3f, pierce: 0, homingDegrees: 240f, returns: false);
            Projectile spiritShot = Shot("SpiritShot", 0.28f, pierce: 0, homingDegrees: 120f, returns: false);
            Projectile spark = Shot("SparkShot", 0.3f, pierce: 2, homingDegrees: 0f, returns: false);
            Projectile blade = Shot("KillShotBlade", 0.55f, pierce: 4, homingDegrees: 0f, returns: false);
            Projectile boomerang = Shot("BoomerangBlade", 0.7f, pierce: 99, homingDegrees: 0f, returns: true);
            RuneZone zone = Simple<RuneZone>(ProjectilePrefabsFolder, "RuneZone", null);
            RuneZone mine = Simple<RuneZone>(ProjectilePrefabsFolder, "RuneMine", so => so.FindProperty("isMine").boolValue = true);
            RuneWall wall = Simple<RuneWall>(ProjectilePrefabsFolder, "RuneWall", null);

            return new BuildPrefabs
            {
                aura = AssetDatabase.LoadAssetAtPath<DamageAuraRune>(AuraRunePrefabPath),
                thorns = RunePrefab<RetaliationRune>("ThornsRune", null),
                shield = RunePrefab<ShieldRune>("ShieldRune", null),
                thrust = RunePrefab<SlashRune>("ThrustRune", so => Run(so)),
                slash = RunePrefab<SlashRune>("SlashRune", so => { Run(so); so.FindProperty("arcDegrees").floatValue = 140f; }),
                boomerang = RunePrefab<ProjectileRune>("BoomerangRune", so => Fires(so, boomerang)),
                chain = RunePrefab<ChainRune>("ChainRune", so => so.FindProperty("visualPrefab").objectReferenceValue = visual),
                familiar = RunePrefab<FamiliarRune>("FamiliarRune", so => Fires(so, spiritShot)),
                zone = RunePrefab<ZoneRune>("ZoneRune", so => so.FindProperty("zonePrefab").objectReferenceValue = zone),
                homing = RunePrefab<ProjectileRune>("HomingRune", so => Fires(so, homing)),
                reflect = RunePrefab<ReflectRune>("ReflectRune", so => Fires(so, homing)),
                trail = RunePrefab<ZoneRune>("TrailRune", so =>
                {
                    Run(so);
                    so.FindProperty("zonePrefab").objectReferenceValue = zone;
                    so.FindProperty("underCharacter").boolValue = true;
                    so.FindProperty("scatter").floatValue = 0f;
                }),
                thunderStep = RunePrefab<BurstRune>("ThunderStepRune", so => Run(so)),
                nova = RunePrefab<ProjectileRune>("NovaRune", so => { Fires(so, spark); so.FindProperty("allDirections").boolValue = true; }),
                quake = RunePrefab<BurstRune>("EarthquakeRune", so =>
                {
                    so.FindProperty("stones").boolValue = true;
                    so.FindProperty("shake").floatValue = 0.14f;
                }),
                hammer = RunePrefab<LightningRune>("HammerRune", so =>
                {
                    so.FindProperty("visualPrefab").objectReferenceValue = visual;
                    Targets(so, MobTargeting.Strongest);
                }),
                wall = RunePrefab<WallRune>("WallRune", so => so.FindProperty("wallPrefab").objectReferenceValue = wall),
                mines = RunePrefab<ZoneRune>("MinesRune", so =>
                {
                    so.FindProperty("zonePrefab").objectReferenceValue = mine;
                    so.FindProperty("underCharacter").boolValue = true;
                }),
                burst = RunePrefab<BurstRune>("BurstRune", so => so.FindProperty("shake").floatValue = 0.02f),
                killShot = RunePrefab<ProjectileRune>("KillShotRune", so => { Fires(so, blade); Targets(so, MobTargeting.Strongest); }),
                swarm = RunePrefab<ProjectileRune>("SwarmRune", so => { Fires(so, wisp); so.FindProperty("allDirections").boolValue = true; }),
                guard = RunePrefab<OrbitRune>("SpiritGuardRune", so => so.FindProperty("satelliteSize").floatValue = 0.9f),
                acid = RunePrefab<AreaStrikeRune>("AcidFlaskRune", so => so.FindProperty("projectilePrefab").objectReferenceValue = EnsureAcidFlask(zone)),
            };
        }

        private static void Run(SerializedObject so) => so.FindProperty("runSpeedForFullCharge").floatValue = NormalRunSpeed;
        private static void Fires(SerializedObject so, Projectile shot) => so.FindProperty("projectilePrefab").objectReferenceValue = shot;
        private static void Targets(SerializedObject so, MobTargeting targeting) => so.FindProperty("targeting").intValue = (int)targeting;

        private static T RunePrefab<T>(string name, System.Action<SerializedObject> setup) where T : RuneBehaviour =>
            Simple<T>(RunePrefabsFolder, name, setup);

        /// <summary>A prefab with one component; its private fields are filled the same way the Inspector does.</summary>
        private static T Simple<T>(string folder, string name, System.Action<SerializedObject> setup) where T : Component
        {
            string path = $"{folder}/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            var go = new GameObject(name);
            var so = new SerializedObject(go.AddComponent<T>());
            setup?.Invoke(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(go, path).GetComponent<T>();
        }

        /// <summary>A copy of the magic bolt with another size and way of flying.</summary>
        private static Projectile Shot(string name, float size, int pierce, float homingDegrees, bool returns)
        {
            string path = $"{ProjectilePrefabsFolder}/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<Projectile>(path);
            if (existing != null) return existing;

            GameObject go = PrefabUtility.LoadPrefabContents(BoltProjectilePath);
            go.name = name;
            go.transform.localScale = Vector3.one * size;
            var so = new SerializedObject(go.GetComponent<Projectile>());
            so.FindProperty("pierce").intValue = pierce;
            so.FindProperty("homingDegrees").floatValue = homingDegrees;
            so.FindProperty("returns").boolValue = returns;
            so.ApplyModifiedPropertiesWithoutUndo();
            var saved = PrefabUtility.SaveAsPrefabAsset(go, path).GetComponent<Projectile>();
            PrefabUtility.UnloadPrefabContents(go);
            return saved;
        }

        private static AreaProjectile EnsureAcidFlask(RuneZone puddle)
        {
            const string path = ProjectilePrefabsFolder + "/AcidFlask.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<AreaProjectile>(path);
            if (existing != null) return existing;

            GameObject go = PrefabUtility.LoadPrefabContents(FireballProjectilePath);
            go.name = "AcidFlask";
            SetField(go.GetComponent<AreaProjectile>(), "puddlePrefab", puddle);
            var saved = PrefabUtility.SaveAsPrefabAsset(go, path).GetComponent<AreaProjectile>();
            PrefabUtility.UnloadPrefabContents(go);
            return saved;
        }

        // ---------- Data helpers ----------

        private static float[] F(params float[] values) => values;
        private static int[] N(params int[] values) => values;

        /// <summary>Five levels; an array with one number means "the same on every level". No count = nothing to count.</summary>
        private static RuneLevelStats[] Levels(float[] cooldown, float[] damage, float[] range = null, float[] radius = null,
            float speed = 0f, int[] count = null, float[] seconds = null, float[] push = null, float[] block = null)
        {
            var levels = new RuneLevelStats[5];
            for (int i = 0; i < levels.Length; i++)
            {
                levels[i] = new RuneLevelStats
                {
                    cooldown = At(cooldown, i), damage = At(damage, i), range = At(range, i), radius = At(radius, i), projectileSpeed = speed,
                    projectileCount = At(count, i), effectSeconds = At(seconds, i), pushSpeed = At(push, i), blockCooldown = At(block, i),
                };
            }
            return levels;
        }

        private static T At<T>(T[] values, int index) => values == null ? default : values[Mathf.Min(index, values.Length - 1)];

        private static void Grow(RuneData rune, StatType stat, float reference, float bonusPerUnit) =>
            rune.scaling.Add(new StatScaling(stat, reference, bonusPerUnit));

        private static RuneData Rune(string fileName, string displayName, RuneCategory category, RuneBuild build, RuneBehaviour prefab,
            Color color, string description, RuneLevelStats[] levels, System.Action<RuneData> extra, params Vector4[] symbol) =>
            EnsureAsset<RuneData>($"{RunesDataFolder}/{fileName}.asset", r =>
            {
                FillSpecial(r, displayName, description, prefab, levels);
                r.category = category;
                r.build = build;
                r.color = color;
                r.symbol = symbol;
                extra?.Invoke(r);
            });

        private static void FillHero(CharacterData c, string displayName, string description, CharacterClass cls, RuneBuild build,
            ArtifactType priority, Color color, RuneData start, RuneData second)
        {
            c.displayName = displayName;
            c.description = description;
            c.characterClass = cls;
            c.build = build;
            c.defaultArtifactPriority = priority;
            c.color = color;
            c.startingRune = start;
            c.specialRunes = new List<RuneData> { start, second };
        }

        private static void AddSpecial(string characterPath, RuneData rune)
        {
            var character = AssetDatabase.LoadAssetAtPath<CharacterData>(characterPath);
            if (character == null || character.specialRunes.Contains(rune)) return;
            character.specialRunes.Add(rune);
            EditorUtility.SetDirty(character);
        }

        /// <summary>
        /// New characters are locked at the start (what unlocks them is not decided yet); the testing switch of the roster
        /// opens everyone and is turned on together with the first of them.
        /// </summary>
        private static void AddToRoster(params CharacterData[] characters)
        {
            var roster = AssetDatabase.LoadAssetAtPath<CharacterRoster>(RosterPath);
            if (roster == null) return;
            foreach (CharacterData character in characters)
            {
                if (roster.characters.Exists(entry => entry.character == character)) continue;
                roster.characters.Add(new CharacterRoster.Entry { character = character, unlockedAtStart = false });
                roster.everyoneUnlockedForTesting = true;
            }
            EditorUtility.SetDirty(roster);
        }

        /// <summary>Builds of the runes and characters that existed before builds; ones already set are left alone.</summary>
        private static void AssignOldBuilds()
        {
            SetBuild(BoltRuneDataPath, RuneBuild.Volley);
            SetBuild(LightningRuneDataPath, RuneBuild.Volley);
            SetBuild(SkyVolleyPath, RuneBuild.Volley);
            SetBuild(StormCallPath, RuneBuild.Volley);
            SetBuild(AuraRuneDataPath, RuneBuild.Guardian);
            SetBuild(SatellitesPath, RuneBuild.Guardian);
            SetBuild(StoneRingPath, RuneBuild.Guardian);
            SetBuild(FireballPath, RuneBuild.Field);
            SetHeroBuild(HighCharacterPath, RuneBuild.Volley);
            SetHeroBuild(LowCharacterPath, RuneBuild.Guardian);
        }

        private static void SetBuild(string path, RuneBuild build)
        {
            var rune = AssetDatabase.LoadAssetAtPath<RuneData>(path);
            if (rune == null || rune.build != RuneBuild.None) return;
            rune.build = build;
            EditorUtility.SetDirty(rune);
        }

        private static void SetHeroBuild(string path, RuneBuild build)
        {
            var hero = AssetDatabase.LoadAssetAtPath<CharacterData>(path);
            if (hero == null || hero.build != RuneBuild.None) return;
            hero.build = build;
            EditorUtility.SetDirty(hero);
        }

        /// <summary>Bosses and the biggest mobs resist slows, stuns and pushes.</summary>
        private static void TuneControlFactors()
        {
            foreach ((string name, float factor) in new[] { ("Boss_Middle", 0.25f), ("Boss_Low", 0.25f), ("Boss_High", 0.25f), ("Low_Hulk", 0.6f), ("High_Strong", 0.7f), ("Mid_Brute", 0.7f) })
            {
                MobData mob = LoadMob(name);
                if (mob == null || !Mathf.Approximately(mob.controlFactor, 1f)) continue;
                mob.controlFactor = factor;
                EditorUtility.SetDirty(mob);
            }
        }

        // ---------- Symbols ----------

        /// <summary>
        /// Prints the pairs of runes whose symbols are so alike that a careful drawing of one could be taken for the other
        /// (closer than BalanceConfig.runeDrawMaxDistance).
        /// </summary>
        [MenuItem("RunicRealm/Check Rune Symbols")]
        public static void CheckRuneSymbols()
        {
            var pool = AssetDatabase.LoadAssetAtPath<RunePool>(RunePoolPath);
            float limit = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalancePath).runeDrawMaxDistance;
            var alike = new StringBuilder();
            float closest = float.PositiveInfinity;
            string closestPair = "";
            for (int i = 0; i < pool.runes.Count; i++)
            {
                RuneData a = pool.runes[i];
                if (a.symbol == null || a.symbol.Length == 0) alike.AppendLine($"  {a.displayName}: no symbol");
                for (int j = i + 1; j < pool.runes.Count; j++)
                {
                    RuneData b = pool.runes[j];
                    float distance = RuneSymbolMatcher.Distance(Strokes(a), b.symbol);
                    if (distance < limit) alike.AppendLine($"  {a.displayName} / {b.displayName}: {distance:0.000}");
                    if (distance >= closest) continue;
                    closest = distance;
                    closestPair = $"{a.displayName} / {b.displayName}";
                }
            }

            string summary = $"[RuneSymbols] {pool.runes.Count} runes, the closest pair is {closestPair}: {closest:0.000} (limit {limit:0.000})";
            if (alike.Length == 0) Debug.Log(summary);
            else Debug.LogWarning($"{summary}. Too similar:\n{alike}");
        }

        private static List<List<Vector2>> Strokes(RuneData rune)
        {
            var strokes = new List<List<Vector2>>();
            foreach (Vector4 s in rune.symbol) strokes.Add(new List<Vector2> { new Vector2(s.x, s.y), new Vector2(s.z, s.w) });
            return strokes;
        }
    }
}
