using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RunicRealm.EditorTools
{
    /// <summary>
    /// The five levels of the campaign: their assets and the wave tables of every floor.
    /// Menu RunicRealm → Build Campaign creates what is missing; Reset Campaign Waves refills the waves from the tables.
    /// </summary>
    public static partial class SandboxSceneBuilder
    {
        private const string LevelsFolder = Root + "/Data/Levels";
        private const string CampaignPath = Root + "/Resources/Campaign.asset";
        private const int CampaignWaves = 10;

        /// <summary>One line of a wave table: the mob comes from a wave on, its number grows evenly up to the last wave.</summary>
        private readonly struct MobLine
        {
            private readonly MobData mob;
            private readonly int from, first, last;

            public MobLine(MobData mob, int from, int first, int last)
            {
                this.mob = mob;
                this.from = from;
                this.first = first;
                this.last = last;
            }

            public (MobData mob, int count) At(int wave) =>
                (mob, wave < from ? 0 : Mathf.RoundToInt(Mathf.Lerp(first, last, (wave - from) / (float)(CampaignWaves - from))));
        }

        /// <summary>Creates the levels, their waves and the campaign. Existing assets stay as they are (safe to run twice).</summary>
        [MenuItem("RunicRealm/Build Campaign")]
        public static void BuildCampaign() => WriteCampaign(refillWaves: false);

        [MenuItem("RunicRealm/Reset Campaign Waves")]
        public static void ResetCampaignWaves()
        {
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Campaign waves",
                    "This overwrites the waves of all campaign levels with the tables from the code. Continue?", "Yes", "Cancel")) return;
            WriteCampaign(refillWaves: true);
        }

        private static void WriteCampaign(bool refillWaves)
        {
            HighMobs h = LoadHighMobs();
            FloorMobs f = LoadFloorMobs();
            if (h == null || f == null)
            {
                Debug.LogError("[SandboxSceneBuilder] Mobs not found. Run Build Sandbox Scene first.");
                return;
            }
            EnsureFolder(LevelsFolder);

            var levels = new List<LevelData>
            {
                EnsureLevel(1, 1.05f, 1f, "Мастерская", "Простые противники: толпа, великаны и стрелки. Здесь учатся чертить руны.", refillWaves,
                    low => FillWorkshopLow(low, f), mid => FillWorkshopMid(mid, f), high => FillWorkshopHigh(high, h, f)),
                EnsureLevel(2, 1.2f, 1.25f, "Затопленный карьер", "Лёд и ловушки: вода сковывает шаг, капканщики отрезают путь, стрелков больше.", refillWaves,
                    low => FillQuarryLow(low, f), mid => FillQuarryMid(mid, f), high => FillQuarryHigh(high, h, f)),
                EnsureLevel(3, 1.4f, 1.5f, "Плавильня", "Огонь и осколки: делящиеся противники, огненные гиганты и вспышки.", refillWaves,
                    low => FillSmelterLow(low, f), mid => FillSmelterMid(mid, f), high => FillSmelterHigh(high, h, f)),
                EnsureLevel(4, 1.55f, 1.75f, "Грозовой шпиль", "Молнии и снайперы: загонщики бегут наперерез, вспышки бьют со всех сторон.", refillWaves,
                    low => FillSpireLow(low, f), mid => FillSpireMid(mid, f), high => FillSpireHigh(high, h, f)),
                EnsureLevel(5, 1.7f, 2f, "Сердце горы", "Здесь собрались все, кого ты уже встречал, и они сильнее прежнего.", refillWaves,
                    low => FillHeartLow(low, f), mid => FillHeartMid(mid, f), high => FillHeartHigh(high, h, f)),
            };

            EnsureAsset<CampaignData>(CampaignPath, c => c.levels.AddRange(levels));
            AssetDatabase.SaveAssets();
            Debug.Log($"[SandboxSceneBuilder] Campaign is in place: {levels.Count} levels");
        }

        private static LevelData EnsureLevel(int number, float mobStrength, float shardMultiplier, string title, string description, bool refillWaves,
            System.Action<WaveConfig> low, System.Action<WaveConfig> middle, System.Action<WaveConfig> high)
        {
            WaveConfig lowWaves = EnsureLevelWaves(number, "Low", low, refillWaves);
            WaveConfig middleWaves = EnsureLevelWaves(number, "Middle", middle, refillWaves);
            WaveConfig highWaves = EnsureLevelWaves(number, "High", high, refillWaves);
            return EnsureAsset<LevelData>($"{LevelsFolder}/Level_{number}.asset", level =>
            {
                level.id = "level_" + number;
                level.displayName = title;
                level.description = description;
                level.mobStrength = mobStrength;
                level.shardMultiplier = shardMultiplier;
                level.lowWaves = lowWaves;
                level.middleWaves = middleWaves;
                level.highWaves = highWaves;
            });
        }

        private static WaveConfig EnsureLevelWaves(int number, string floor, System.Action<WaveConfig> fill, bool refill)
        {
            string path = $"{WavesFolder}/Level{number}_{floor}.asset";
            var config = AssetDatabase.LoadAssetAtPath<WaveConfig>(path);
            if (config == null) return EnsureAsset(path, fill);
            if (refill)
            {
                fill(config);
                EditorUtility.SetDirty(config);
            }
            return config;
        }

        /// <summary>Fills 10 waves from the lines. The first line is the basic mob of the floor: it opens every wave.</summary>
        private static void FillWaves(WaveConfig config, params MobLine[] lines)
        {
            var waves = new List<WaveDefinition>();
            for (int wave = 1; wave <= CampaignWaves; wave++)
            {
                var mobs = new (MobData mob, int count)[lines.Length];
                for (int i = 0; i < lines.Length; i++) mobs[i] = lines[i].At(wave);
                AddWave(waves, mobs);
            }
            config.waves = waves.ToArray();
            SetSpawnPace(config);
        }

        private static void FillLow(WaveConfig config, params MobLine[] lines)
        {
            FillWaves(config, lines);
            config.wavesPerExtraGroupMob = 5; // groups of huge mobs grow slower
        }

        // ---------- Level 1: plain mobs, one special kind per floor (mage, flanker, shooter) ----------

        private static void FillWorkshopLow(WaveConfig c, FloorMobs f)
        {
            FillLow(c, new MobLine(f.lowGiant, 1, 5, 13), new MobLine(f.lowMage, 1, 2, 6), new MobLine(f.lowHulk, 5, 1, 4));
            SetBoss(c, f.lowBoss, (f.lowGiant, 7), (f.lowMage, 4), (f.lowHulk, 1));
        }

        private static void FillWorkshopMid(WaveConfig c, FloorMobs f)
        {
            FillWaves(c, new MobLine(f.midGrunt, 1, 14, 42), new MobLine(f.midBrute, 2, 2, 10), new MobLine(f.midArcher, 2, 1, 4),
                new MobLine(f.midFlanker, 3, 2, 6));
            SetBoss(c, f.midBoss, (f.midGrunt, 26), (f.midBrute, 6), (f.midArcher, 3), (f.midFlanker, 3));
        }

        private static void FillWorkshopHigh(WaveConfig c, HighMobs h, FloorMobs f)
        {
            FillWaves(c, new MobLine(h.weak, 1, 8, 12), new MobLine(h.swarm, 1, 8, 50), new MobLine(h.medium, 3, 3, 10), new MobLine(h.strong, 5, 2, 9),
                new MobLine(h.shooter, 1, 2, 10));
            SetBoss(c, f.highBoss, (h.swarm, 26), (h.weak, 10), (h.shooter, 5));
        }

        // ---------- Level 2: ice, traps and more archers ----------

        private static void FillQuarryLow(WaveConfig c, FloorMobs f)
        {
            FillLow(c, new MobLine(f.lowGiant, 1, 4, 10), new MobLine(f.lowMage, 1, 3, 6), new MobLine(f.runeGiantIce, 1, 1, 4),
                new MobLine(f.lowMason, 3, 1, 2), new MobLine(f.lowHulk, 5, 1, 3));
            SetBoss(c, f.lowBoss, (f.lowGiant, 5), (f.lowMage, 4), (f.runeGiantIce, 3), (f.lowMason, 1), (f.lowHulk, 1));
        }

        private static void FillQuarryMid(WaveConfig c, FloorMobs f)
        {
            FillWaves(c, new MobLine(f.midGrunt, 1, 14, 38), new MobLine(f.midBrute, 2, 2, 10), new MobLine(f.midArcher, 1, 3, 9),
                new MobLine(f.midTrapper, 3, 1, 4), new MobLine(f.midFlanker, 5, 2, 4));
            SetBoss(c, f.midBoss, (f.midGrunt, 24), (f.midBrute, 6), (f.midArcher, 5), (f.midTrapper, 2));
        }

        private static void FillQuarryHigh(WaveConfig c, HighMobs h, FloorMobs f)
        {
            FillWaves(c, new MobLine(h.weak, 1, 7, 10), new MobLine(h.swarm, 1, 8, 46), new MobLine(h.medium, 3, 3, 9), new MobLine(h.strong, 5, 2, 9),
                new MobLine(h.shooter, 1, 3, 13), new MobLine(h.flashIce, 2, 1, 4), new MobLine(h.seer, 4, 1, 3));
            SetBoss(c, f.highBoss, (h.swarm, 26), (h.weak, 8), (h.shooter, 6), (h.flashIce, 2));
        }

        // ---------- Level 3: fire, splitters and rune giants ----------

        private static void FillSmelterLow(WaveConfig c, FloorMobs f)
        {
            FillLow(c, new MobLine(f.lowGiant, 1, 3, 8), new MobLine(f.lowSplitter, 1, 1, 5), new MobLine(f.runeGiantFire, 1, 1, 4),
                new MobLine(f.lowMage, 1, 2, 5), new MobLine(f.runeGiantLightning, 5, 1, 2), new MobLine(f.lowHulk, 5, 1, 3));
            SetBoss(c, f.lowBoss, (f.lowGiant, 4), (f.lowMage, 4), (f.lowSplitter, 2), (f.runeGiantFire, 3), (f.lowHulk, 1));
        }

        private static void FillSmelterMid(WaveConfig c, FloorMobs f)
        {
            FillWaves(c, new MobLine(f.midGrunt, 1, 14, 36), new MobLine(f.midBrute, 1, 2, 13), new MobLine(f.midArcher, 1, 2, 6),
                new MobLine(f.midFlanker, 2, 2, 5), new MobLine(f.midInterceptor, 5, 1, 3));
            SetBoss(c, f.midBoss, (f.midGrunt, 22), (f.midBrute, 8), (f.midArcher, 4), (f.midFlanker, 4));
        }

        private static void FillSmelterHigh(WaveConfig c, HighMobs h, FloorMobs f)
        {
            FillWaves(c, new MobLine(h.weak, 1, 7, 8), new MobLine(h.swarm, 1, 8, 50), new MobLine(h.medium, 2, 3, 9), new MobLine(h.strong, 4, 2, 10),
                new MobLine(h.shooter, 1, 3, 9), new MobLine(h.superShooter, 5, 1, 4), new MobLine(h.flashFire, 1, 1, 6), new MobLine(h.seer, 4, 1, 3));
            SetBoss(c, f.highBoss, (h.swarm, 28), (h.medium, 5), (h.shooter, 4), (h.flashFire, 3));
        }

        // ---------- Level 4: lightning, snipers and interceptors ----------

        private static void FillSpireLow(WaveConfig c, FloorMobs f)
        {
            FillLow(c, new MobLine(f.lowGiant, 1, 4, 9), new MobLine(f.lowMage, 1, 3, 9), new MobLine(f.runeGiantLightning, 1, 1, 4),
                new MobLine(f.lowMason, 3, 1, 3), new MobLine(f.lowSplitter, 4, 1, 3), new MobLine(f.lowHulk, 5, 1, 3));
            SetBoss(c, f.lowBoss, (f.lowGiant, 5), (f.lowMage, 5), (f.runeGiantLightning, 3), (f.lowMason, 2), (f.lowHulk, 1));
        }

        private static void FillSpireMid(WaveConfig c, FloorMobs f)
        {
            FillWaves(c, new MobLine(f.midGrunt, 1, 14, 36), new MobLine(f.midBrute, 1, 2, 11), new MobLine(f.midArcher, 1, 3, 7),
                new MobLine(f.midInterceptor, 2, 1, 7), new MobLine(f.midFlanker, 3, 3, 6), new MobLine(f.midTrapper, 6, 1, 2));
            SetBoss(c, f.midBoss, (f.midGrunt, 24), (f.midBrute, 6), (f.midArcher, 4), (f.midInterceptor, 5), (f.midFlanker, 3));
        }

        private static void FillSpireHigh(WaveConfig c, HighMobs h, FloorMobs f)
        {
            FillWaves(c, new MobLine(h.medium, 1, 5, 9), new MobLine(h.swarm, 1, 10, 52), new MobLine(h.strong, 4, 2, 10), new MobLine(h.shooter, 1, 3, 7),
                new MobLine(h.superShooter, 2, 1, 10), new MobLine(h.flashLightning, 1, 1, 5), new MobLine(h.flashVoid, 3, 1, 3), new MobLine(h.seer, 3, 1, 4));
            SetBoss(c, f.highBoss, (h.swarm, 28), (h.medium, 5), (h.superShooter, 4), (h.flashLightning, 2), (h.flashVoid, 1), (h.seer, 2));
        }

        // ---------- Level 5: everyone at once ----------

        private static void FillHeartLow(WaveConfig c, FloorMobs f)
        {
            FillLow(c, new MobLine(f.lowGiant, 1, 4, 9), new MobLine(f.lowMage, 1, 3, 7), new MobLine(f.lowSplitter, 1, 1, 4),
                new MobLine(f.runeGiantFire, 1, 1, 3), new MobLine(f.runeGiantIce, 2, 1, 2), new MobLine(f.runeGiantLightning, 4, 1, 2),
                new MobLine(f.runeGiantVoid, 5, 1, 2), new MobLine(f.lowMason, 3, 1, 2), new MobLine(f.lowHulk, 3, 1, 4));
            SetBoss(c, f.lowBoss, (f.lowGiant, 5), (f.lowMage, 5), (f.lowHulk, 2), (f.lowMason, 1), (f.lowSplitter, 1),
                (f.runeGiantIce, 1), (f.runeGiantFire, 1), (f.runeGiantLightning, 1), (f.runeGiantVoid, 1));
        }

        private static void FillHeartMid(WaveConfig c, FloorMobs f)
        {
            FillWaves(c, new MobLine(f.midGrunt, 1, 15, 42), new MobLine(f.midBrute, 1, 2, 13), new MobLine(f.midArcher, 1, 3, 7),
                new MobLine(f.midFlanker, 1, 2, 6), new MobLine(f.midInterceptor, 2, 1, 5), new MobLine(f.midTrapper, 3, 1, 3));
            SetBoss(c, f.midBoss, (f.midGrunt, 26), (f.midBrute, 8), (f.midArcher, 4), (f.midFlanker, 4), (f.midInterceptor, 4), (f.midTrapper, 2));
        }

        private static void FillHeartHigh(WaveConfig c, HighMobs h, FloorMobs f)
        {
            FillWaves(c, new MobLine(h.medium, 1, 6, 10), new MobLine(h.swarm, 1, 10, 60), new MobLine(h.strong, 3, 2, 12), new MobLine(h.shooter, 1, 3, 10),
                new MobLine(h.superShooter, 2, 1, 8), new MobLine(h.flashIce, 1, 1, 2), new MobLine(h.flashFire, 1, 1, 2),
                new MobLine(h.flashLightning, 3, 1, 2), new MobLine(h.flashVoid, 3, 1, 2), new MobLine(h.seer, 3, 1, 4));
            SetBoss(c, f.highBoss, (h.swarm, 32), (h.strong, 4), (h.shooter, 4), (h.superShooter, 2), (h.seer, 3), (h.flashVoid, 1), (h.flashFire, 1));
        }
    }
}
