using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RunicRealm.EditorTools
{
    /// <summary>
    /// Mobs that punish running in circles (interceptor, trapper, seer, mason), the crowd / HP growth settings of
    /// all mobs, and the menu item that applies them together with the balance numbers to the existing assets.
    /// </summary>
    public static partial class SandboxSceneBuilder
    {
        private const string InterceptorName = "Mid_Interceptor";
        private const string TrapperName = "Mid_Trapper";
        private const string SeerName = "High_Seer";
        private const string MasonName = "Low_Mason";
        private const string TrapperPrefabPath = MobPrefabsFolder + "/TrapperMob.prefab";
        private const string MasonPrefabPath = MobPrefabsFolder + "/MasonMob.prefab";
        private const string PillarPrefabPath = ProjectilePrefabsFolder + "/StonePillar.prefab";

        /// <summary>
        /// Menu: adds the new mobs to the existing project and writes the new balance. Overwrites the growth numbers of
        /// BalanceConfig, the damage of every rune level and the waves of all floors; everything else stays.
        /// </summary>
        [MenuItem("RunicRealm/Add New Mobs And Balance")]
        public static void AddNewMobsAndBalance()
        {
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("New mobs and balance",
                    "This overwrites the growth numbers in BalanceConfig, the damage of the runes and the waves of all floors. Continue?",
                    "Yes", "Cancel")) return;

            var circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
            EnsureNewMobs(new FloorMobs(), new HighMobs(), circle,
                AssetDatabase.LoadAssetAtPath<XpOrb>(XpOrbPrefabPath),
                AssetDatabase.LoadAssetAtPath<EnemyProjectile>(EnemyBulletPrefabPath),
                AssetDatabase.LoadAssetAtPath<TrailZone>(TrailZonePrefabPath));
            TuneNewFields();
            WriteBalance();
            ResetAllWaves();
            AssetDatabase.SaveAssets();
            Debug.Log("[SandboxSceneBuilder] New mobs, balance and waves are in place");
        }

        private static void EnsureNewMobs(FloorMobs f, HighMobs h, Sprite circle, XpOrb orb, EnemyProjectile bullet, TrailZone trailZone)
        {
            var basicPrefab = AssetDatabase.LoadAssetAtPath<Mob>(MobPrefabPath);
            var shooterPrefab = AssetDatabase.LoadAssetAtPath<Mob>(ShooterMobPrefabPath);
            Mob trapperPrefab = EnsureMobPrefabWith(TrapperPrefabPath, "TrapperMob", circle, typeof(ChaseMovement), typeof(RuneThrower));
            Mob masonPrefab = EnsureMobPrefabWith(MasonPrefabPath, "MasonMob", circle, typeof(ChaseMovement), typeof(WallCaster));
            var shard = AssetDatabase.LoadAssetAtPath<RuneShard>(RuneShardPrefabPath);
            StonePillar pillar = EnsurePillarPrefab(circle);

            // Interceptor: a bit slower than the hero (can be shaken off), but always runs to where the hero is going
            f.midInterceptor = EnsureMob(InterceptorName, basicPrefab, orb, m =>
            {
                FillStubMob(m, "Загонщик", new Color(1f, 0.55f, 0.35f), SizeMedium, health: 45f, damage: 9f, speed: 7.4f, xp: 3f);
                m.description = "Не бежит следом, а перекрывает путь. Резко смени направление, и он промахнётся.";
                m.crowd = new CrowdSettings { encircleRadius = 0f, commitDistance = 2f, leadSeconds = 1.5f, leadRandomness = 0.25f };
            });

            // Trapper: keeps away and leaves long-lasting slowing zones on the hero's route
            f.midTrapper = EnsureMob(TrapperName, trapperPrefab, orb, m =>
            {
                var frost = new Color(0.45f, 0.9f, 0.85f);
                FillStubMob(m, "Капканщик", frost, SizeMedium, health: 40f, damage: 5f, speed: 5f, xp: 3f);
                m.description = "Бросает ледяные ловушки туда, куда бежит герой. Они долго лежат: второй раз тем же кругом не пройти.";
                m.keepDistance = 9f;
                m.thrower = new ThrowSettings
                {
                    shardPrefab = shard, throwInterval = 5f, maxDistance = 14f, leadSeconds = 1.4f, flightSeconds = 1f,
                    zone = new TrailSettings { type = TrailType.Ice, zonePrefab = trailZone, color = Alpha(frost, 0.45f),
                        radius = 1.8f, lifetime = 7f, damagePerSecond = 3f, slowFactor = 0.55f, effectDuration = 0.4f },
                };
            });

            // Seer: a fan of bullets at the place the hero is running to
            h.seer = EnsureMob(SeerName, shooterPrefab, orb, m =>
            {
                FillHigh(m, "Провидец бури", new Color(0.95f, 0.6f, 1f), SizeMedium, health: 30f, damage: 6f, speed: 5.5f, xp: 4f, zigzag: Zig(0f, 1f));
                m.description = "Стреляет с упреждением: пули летят туда, где герой окажется, если не свернёт.";
                m.keepDistance = 9f;
                m.shooter = new ShooterSettings { projectilePrefab = bullet, fireInterval = 2.6f, bulletSpeed = 12f, bulletDamage = 8f,
                    bulletLifetime = 2.5f, maxFireDistance = 15f, bulletsPerShot = 3, spreadDegrees = 24f, leadFactor = 1f };
            });

            // Mason: raises a wall across the hero's way
            f.lowMason = EnsureMob(MasonName, masonPrefab, orb, m =>
            {
                FillStubMob(m, "Каменщик", new Color(0.75f, 0.65f, 0.55f), SizeLarge, health: 80f, damage: 15f, speed: 4f, xp: 4f);
                m.description = "Поднимает каменную стену на пути бегущего героя. Стена не ранит, но останавливает.";
                m.keepDistance = 8f;
                m.wall = new WallSettings { pillarPrefab = pillar };
            });
        }

        private static Mob EnsureMobPrefabWith(string path, string name, Sprite circle, params System.Type[] components)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mob>(path);
            if (existing != null) return existing;

            GameObject go = CreateMobBase(name, circle);
            foreach (System.Type type in components) go.AddComponent(type);
            return SavePrefab(go, path).GetComponent<Mob>();
        }

        private static StonePillar EnsurePillarPrefab(Sprite circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<StonePillar>(PillarPrefabPath);
            if (existing != null) return existing;

            // A solid collider without a Rigidbody2D: an obstacle that also stops mob bullets, like the barriers
            var go = new GameObject("StonePillar");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circle;
            sr.sortingOrder = 4; // above the ground effects, below mobs
            go.AddComponent<CircleCollider2D>().radius = 0.5f;
            go.AddComponent<StonePillar>();
            return SavePrefab(go, PillarPrefabPath).GetComponent<StonePillar>();
        }

        // ---------- Settings added to the mobs that already existed ----------

        /// <summary>HP growth by role: weak mobs always die in a few hits, elites and bosses carry the difficulty.</summary>
        private static readonly Dictionary<string, float> HealthGrowth = new Dictionary<string, float>
        {
            ["Mid_Grunt"] = 0.5f, ["Mid_Archer"] = 0.5f, ["Mid_Flanker"] = 0.6f, ["Mid_Brute"] = 0.9f,
            [InterceptorName] = 0.6f, [TrapperName] = 0.6f,
            ["High_Swarm"] = 0.5f, ["High_Weak"] = 0.5f, ["High_Shooter"] = 0.5f, ["High_Medium"] = 0.6f, ["High_SuperShooter"] = 0.6f,
            ["High_Strong"] = 0.9f, ["High_Flash_Ice"] = 0.6f, ["High_Flash_Fire"] = 0.6f, ["High_Flash_Lightning"] = 0.6f,
            ["High_Flash_Void"] = 0.6f, [SeerName] = 0.6f,
            ["Low_Mage"] = 0.5f, ["Low_Giant"] = 0.75f, ["Low_Splitter"] = 0.75f, ["Low_Hulk"] = 0.9f, [MasonName] = 0.75f,
            ["Low_RuneGiant_Ice"] = 0.8f, ["Low_RuneGiant_Fire"] = 0.8f, ["Low_RuneGiant_Lightning"] = 0.8f, ["Low_RuneGiant_Void"] = 0.8f,
            ["Boss_Middle"] = 1.1f, ["Boss_Low"] = 1.1f, ["Boss_High"] = 1.1f,
        };

        /// <summary>Fills HP growth, boss movement and the mage's second circle; mobs with a tuned healthGrowth are left alone.</summary>
        private static void TuneNewFields()
        {
            foreach (KeyValuePair<string, float> entry in HealthGrowth)
            {
                MobData mob = LoadMob(entry.Key);
                if (mob == null || !Mathf.Approximately(mob.healthGrowth, MobData.DefaultHealthGrowth)) continue;
                mob.healthGrowth = entry.Value;

                // A boss walks straight at the player: it is the center of the fight, not a part of the crowd
                if (entry.Key.StartsWith("Boss_"))
                    mob.crowd = new CrowdSettings { encircleRadius = 0f, leadSeconds = 0f, separationStrength = 0f };

                // The swarm is faster than the hero: a tight ring of it would leave no way out
                if (entry.Key == "High_Swarm")
                    mob.crowd = new CrowdSettings { encircleRadius = 4f, leadSeconds = 0.2f };

                // One circle under the player never hits a running one: the second lands ahead of them
                if (entry.Key == "Low_Mage")
                {
                    mob.spell.circlesPerCast = 2;
                    mob.spell.extraLeadSeconds = mob.spell.warningSeconds;
                    mob.spell.scatter = 0.8f;
                }
                EditorUtility.SetDirty(mob);
            }
        }

        // ---------- Balance numbers ----------

        private static void WriteBalance()
        {
            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalancePath);
            var fresh = ScriptableObject.CreateInstance<BalanceConfig>(); // the defaults in the class are the new numbers
            balance.mobStrengthPerFloorWave = fresh.mobStrengthPerFloorWave;
            balance.mobStrengthPerLevelWave = fresh.mobStrengthPerLevelWave;
            balance.mobHealthMultiplier = fresh.mobHealthMultiplier;
            balance.mobHealthStrengthExponent = fresh.mobHealthStrengthExponent;
            balance.mobDamageStrengthExponent = fresh.mobDamageStrengthExponent;
            balance.playerPowerPerWave = fresh.playerPowerPerWave;
            balance.floorExclusiveBonus = fresh.floorExclusiveBonus;
            balance.bossStrengthMultiplier = fresh.bossStrengthMultiplier;
            Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(balance);

            // Every level is now a real step: about ×1.45 damage per level instead of ×1.2
            SetDamage(BoltRuneDataPath, 10f, 15f, 22f, 32f, 45f);
            SetDamage(LightningRuneDataPath, 18f, 26f, 38f, 55f, 78f);
            SetDamage(AuraRuneDataPath, 4f, 6f, 9f, 13f, 18f);
            SetDamage(FireballPath, 16f, 24f, 34f, 48f, 68f);
            SetDamage(SatellitesPath, 8f, 12f, 18f, 26f, 36f);
            SetDamage(SkyVolleyPath, 7f, 10f, 15f, 21f, 30f);
            SetDamage(StoneRingPath, 15f, 22f, 33f, 50f, 75f);
            SetDamage(StormCallPath, 25f, 37f, 55f, 80f, 115f);
        }

        private static void SetDamage(string path, params float[] damage)
        {
            var rune = AssetDatabase.LoadAssetAtPath<RuneData>(path);
            for (int i = 0; i < damage.Length && i < rune.levels.Length; i++)
            {
                RuneLevelStats level = rune.levels[i];
                level.damage = damage[i];
                rune.levels[i] = level;
            }
            EditorUtility.SetDirty(rune);
        }

        /// <summary>Weak mobs die faster now, so groups come faster too.</summary>
        private static void SetSpawnPace(WaveConfig config)
        {
            config.groupInterval = 2.4f;
            config.groupIntervalPerWave = 0.15f;
            config.groupIntervalMin = 1.1f;
        }
    }
}
