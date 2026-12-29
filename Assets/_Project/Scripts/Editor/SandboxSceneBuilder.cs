using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RunicRealm.EditorTools
{
    /// <summary>
    /// Builds the Sandbox test scene: folders, sprites, character and floor data, arena, player and camera.
    /// Run from the editor: menu RunicRealm → Build Sandbox Scene.
    /// Lives in an Editor folder, so it is not included in game builds.
    /// </summary>
    public static partial class SandboxSceneBuilder
    {
        private const string Root = "Assets/_Project";
        private const string SpritesFolder = Root + "/Art/Sprites";
        private const string CharactersFolder = Root + "/Data/Characters";
        private const string FloorsFolder = Root + "/Data/Floors";
        private const string MobsDataFolder = Root + "/Data/Mobs";
        private const string WavesFolder = Root + "/Data/Waves";
        private const string BalanceFolder = Root + "/Data/Balance";
        private const string MobPrefabsFolder = Root + "/Prefabs/Mobs";
        private const string RunesDataFolder = Root + "/Data/Runes";
        private const string RunePrefabsFolder = Root + "/Prefabs/Runes";
        private const string ProjectilePrefabsFolder = Root + "/Prefabs/Projectiles";
        private const string PickupPrefabsFolder = Root + "/Prefabs/Pickups";
        private const string ScenesFolder = Root + "/Scenes";

        private const string SquarePath = SpritesFolder + "/Square.png";
        private const string CirclePath = SpritesFolder + "/Circle.png";
        private const string TrianglePath = SpritesFolder + "/Triangle.png";
        private const string CharacterPath = CharactersFolder + "/TestCharacter.asset"; // Middle floor
        private const string LowCharacterPath = CharactersFolder + "/LowCharacter.asset";
        private const string HighCharacterPath = CharactersFolder + "/HighCharacter.asset";
        private const string FloorPath = FloorsFolder + "/TestFloor.asset"; // Middle floor
        private const string LowFloorPath = FloorsFolder + "/LowFloor.asset";
        private const string HighFloorPath = FloorsFolder + "/HighFloor.asset";
        private const string MirrorPrefabPath = PickupPrefabsFolder + "/Mirror.prefab";
        private const float FloorSpacing = 500f; // X distance between neighbouring floors
        private const string MobPrefabPath = MobPrefabsFolder + "/BasicMob.prefab";
        private const string MobDataPath = MobsDataFolder + "/TestMob.asset";
        private const string WaveConfigPath = WavesFolder + "/TestWaves.asset";
        private const string BalancePath = BalanceFolder + "/BalanceConfig.asset";
        private const string ZigzagMobPrefabPath = MobPrefabsFolder + "/ZigzagMob.prefab";
        private const string ShooterMobPrefabPath = MobPrefabsFolder + "/ShooterMob.prefab";
        private const string FlashMobPrefabPath = MobPrefabsFolder + "/FlashMob.prefab";
        private const string EnemyBulletPrefabPath = ProjectilePrefabsFolder + "/EnemyBullet.prefab";
        private const string TrailZonePrefabPath = ProjectilePrefabsFolder + "/TrailZone.prefab";
        private const string SpellZonePrefabPath = ProjectilePrefabsFolder + "/SpellZone.prefab";
        private const string CasterMobPrefabPath = MobPrefabsFolder + "/CasterMob.prefab";
        private const string FlankerMobPrefabPath = MobPrefabsFolder + "/FlankerMob.prefab";
        private const string RuneGiantPrefabPath = MobPrefabsFolder + "/RuneGiantMob.prefab";
        private const string SplitterPrefabPath = MobPrefabsFolder + "/SplitterMob.prefab";
        private const string RuneShardPrefabPath = ProjectilePrefabsFolder + "/RuneShard.prefab";
        private const string MidBossPrefabPath = MobPrefabsFolder + "/BossMiddle.prefab";
        private const string LowBossPrefabPath = MobPrefabsFolder + "/BossLow.prefab";
        private const string HighBossPrefabPath = MobPrefabsFolder + "/BossHigh.prefab";
        private const string LowWavesPath = WavesFolder + "/LowWaves.asset";
        private const string MidWavesPath = WavesFolder + "/MidWaves.asset";
        private const string HighWavesPath = WavesFolder + "/HighWaves.asset";
        private const string RewardPrefabPath = PickupPrefabsFolder + "/RuneReward.prefab";
        private const string XpOrbPrefabPath = PickupPrefabsFolder + "/XpOrb.prefab";
        private const string BoltProjectilePath = ProjectilePrefabsFolder + "/MagicBoltProjectile.prefab";
        private const string BoltRunePrefabPath = RunePrefabsFolder + "/MagicBoltRune.prefab";
        private const string BoltRuneDataPath = RunesDataFolder + "/MagicBolt.asset";
        private const string LightningVisualPath = ProjectilePrefabsFolder + "/LightningVisual.prefab";
        private const string LightningRunePrefabPath = RunePrefabsFolder + "/LightningRune.prefab";
        private const string LightningRuneDataPath = RunesDataFolder + "/Lightning.asset";
        private const string AuraRunePrefabPath = RunePrefabsFolder + "/DamageAuraRune.prefab";
        private const string AuraRuneDataPath = RunesDataFolder + "/DamageAura.asset";
        private const string RunePoolPath = RunesDataFolder + "/RunePool.asset";
        private const string CharmsFolder = Root + "/Data/Charms";
        private const string CharmConfigPath = CharmsFolder + "/CharmConfig.asset";
        private const string ArtifactsFolder = Root + "/Data/Artifacts";
        private const string ArtifactConfigPath = ArtifactsFolder + "/ArtifactConfig.asset";
        private const string ArtifactPrefabPath = PickupPrefabsFolder + "/Artifact.prefab";
        private const string ScenePath = ScenesFolder + "/Sandbox.unity";
        private const string SetupScenePath = ScenesFolder + "/LevelSetup.unity";
        private const string MenuScenePath = ScenesFolder + "/MainMenu.unity";
        private const string RosterPath = CharactersFolder + "/CharacterRoster.asset";
        private const string SkyVolleyPath = RunesDataFolder + "/Special_SkyVolley.asset";
        private const string StoneRingPath = RunesDataFolder + "/Special_StoneRing.asset";
        private const string FireballPath = RunesDataFolder + "/Fireball.asset";
        private const string SatellitesPath = RunesDataFolder + "/Satellites.asset";
        private const string FireballProjectilePath = ProjectilePrefabsFolder + "/Fireball.prefab";
        private const string FireballRunePrefabPath = RunePrefabsFolder + "/FireballRune.prefab";
        private const string SatellitesRunePrefabPath = RunePrefabsFolder + "/SatellitesRune.prefab";
        private const string StoneRingRunePrefabPath = RunePrefabsFolder + "/StoneRingRune.prefab";
        private const string StormCallPath = RunesDataFolder + "/Special_StormCall.asset";
        private const string InputActionsPath = "Assets/Settings/InputSystem_Actions.inputactions";

        private const int SpritePixels = 64; // sprite texture size; PPU = 64 → sprite is 1×1 unit

        [MenuItem("RunicRealm/Build Sandbox Scene")]
        public static void BuildFromMenu()
        {
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Sandbox", "The Sandbox scene already exists. Rebuild it?", "Yes", "Cancel"))
                return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        /// <summary>Entry point for command-line runs (Unity -batchmode -executeMethod ...).</summary>
        public static void BuildFromCommandLine() => Build();

        private static void Build()
        {
            // 1. Folders
            EnsureFolder(SpritesFolder);
            EnsureFolder(CharactersFolder);
            EnsureFolder(FloorsFolder);
            EnsureFolder(MobsDataFolder);
            EnsureFolder(WavesFolder);
            EnsureFolder(BalanceFolder);
            EnsureFolder(MobPrefabsFolder);
            EnsureFolder(RunesDataFolder);
            EnsureFolder(RunePrefabsFolder);
            EnsureFolder(ProjectilePrefabsFolder);
            EnsureFolder(PickupPrefabsFolder);
            EnsureFolder(CharmsFolder);
            EnsureFolder(ArtifactsFolder);
            EnsureFolder(ScenesFolder);

            // 2. Sprites (white; color is set on the SpriteRenderer)
            Sprite square = EnsureSprite(SquarePath, circle: false);
            Sprite circle = EnsureSprite(CirclePath, circle: true);
            EnsureSprite(TrianglePath, circle: false, triangle: true);

            // 3. Data (existing assets are not overwritten — their numbers may already be tuned)
            // Three floors, three characters (the Middle ones are the original test assets)
            var midCharacter = EnsureAsset<CharacterData>(CharacterPath, c => c.displayName = "Средний герой");
            var lowCharacter = EnsureAsset<CharacterData>(LowCharacterPath, c => c.displayName = "Нижний герой");
            var highCharacter = EnsureAsset<CharacterData>(HighCharacterPath, c => c.displayName = "Верхний герой");
            if (midCharacter.displayName == "Тестовый персонаж") { midCharacter.displayName = "Средний герой"; EditorUtility.SetDirty(midCharacter); }

            var midFloor = EnsureAsset<FloorData>(FloorPath, f => f.displayName = "Средний этаж");
            var lowFloor = EnsureAsset<FloorData>(LowFloorPath, f => f.displayName = "Низкий этаж");
            var highFloor = EnsureAsset<FloorData>(HighFloorPath, f => f.displayName = "Высокий этаж");
            if (midFloor.displayName == "New Floor") { midFloor.displayName = "Средний этаж"; EditorUtility.SetDirty(midFloor); }

            Mob mobPrefab = EnsureMobPrefab(circle);
            var mobData = EnsureAsset<MobData>(MobDataPath, m => { m.displayName = "Test Mob"; m.prefab = mobPrefab; });

            // Waves and balance
            EnsureAsset<BalanceConfig>(BalancePath, null);
            var legacyWaves = EnsureAsset<WaveConfig>(WaveConfigPath, w => FillTestWaves(w, mobData));
            EnsureRewardPrefab(square);
            EnsureMirrorPrefab(square);
            EnsureArtifactPrefab(square);
            EnsureArtifactConfig();

            // Runes and XP
            XpOrb xpOrb = EnsureXpOrbPrefab(circle);
            Projectile boltProjectile = EnsureBoltProjectilePrefab(circle);
            ProjectileRune boltRune = EnsureBoltRunePrefab(boltProjectile);
            var boltData = EnsureAsset<RuneData>(BoltRuneDataPath, r => FillMagicBolt(r, boltRune));

            LightningRune lightningRune = EnsureLightningRunePrefab(circle);
            var lightningData = EnsureAsset<RuneData>(LightningRuneDataPath, r => FillLightning(r, lightningRune));
            DamageAuraRune auraRune = EnsureAuraRunePrefab(circle);
            var auraData = EnsureAsset<RuneData>(AuraRuneDataPath, r => FillDamageAura(r, auraRune));

            // The pool is filled once, on creation: later you edit its list in the Inspector
            EnsureAsset<RunePool>(RunePoolPath, p => p.runes.AddRange(new[] { boltData, lightningData, auraData }));

            // Charms: six modifiers + the config (XP bar growth, chances); the config is filled once on creation
            EnsureAsset<CharmConfig>(CharmConfigPath, c => c.charms.AddRange(new[]
            {
                EnsureCharm("Damage", "Damage", "All runes deal more damage.", CharmType.Damage, CharmGroup.Major, 0.06f),
                EnsureCharm("Radius", "Radius", "All runes cover a bigger area.", CharmType.Radius, CharmGroup.Major, 0.06f),
                EnsureCharm("Range", "Range", "All runes reach farther.", CharmType.Range, CharmGroup.Major, 0.06f),
                EnsureCharm("Cooldown", "Cooldown", "All runes recharge faster.", CharmType.Cooldown, CharmGroup.Minor, 0.04f),
                EnsureCharm("CharmXp", "Charm XP", "Charm XP fills the bar faster.", CharmType.CharmXp, CharmGroup.Minor, 0.1f),
                EnsureCharm("Projectiles", "Extra Projectile", "One more projectile for the runes.", CharmType.Projectiles, CharmGroup.Rare, 1f),
            }));

            // Link into assets that may already exist — only fill empty references, never overwrite tuned values
            foreach (CharacterData character in new[] { lowCharacter, midCharacter, highCharacter })
            {
                if (character.startingRune == null) { character.startingRune = boltData; EditorUtility.SetDirty(character); }
            }
            if (mobData.xpOrbPrefab == null) { mobData.xpOrbPrefab = xpOrb; EditorUtility.SetDirty(mobData); }

            // Mobs and waves per floor (concepts in the design doc), with a boss after the last wave of every floor.
            // Existing assets are kept (their numbers may be tuned); the floors switch from the old shared
            // TestWaves to their own wave config only if they still point to it (or to nothing).
            EnemyProjectile enemyBullet = EnsureEnemyBulletPrefab(circle);
            TrailZone trailZone = EnsureTrailZonePrefab(circle);
            Mob zigzagPrefab = EnsureZigzagMobPrefab(circle);
            Mob shooterPrefab = EnsureShooterMobPrefab(circle);
            Mob flashPrefab = EnsureFlashMobPrefab(circle);

            HighMobs high = EnsureHighMobs(zigzagPrefab, shooterPrefab, flashPrefab, xpOrb, enemyBullet, trailZone);
            FloorMobs floorMobs = EnsureFloorMobs(circle, mobPrefab, shooterPrefab, xpOrb, enemyBullet, trailZone);

            EnsureNewMobs(floorMobs, high, circle, xpOrb, enemyBullet, trailZone);
            TuneNewFields();

            // Wave configs are filled only on creation; menu RunicRealm → Reset All Floor Waves refills them
            var lowWaves = EnsureAsset<WaveConfig>(LowWavesPath, w => FillLowWaves(w, floorMobs));
            var midWaves = EnsureAsset<WaveConfig>(MidWavesPath, w => FillMidWaves(w, floorMobs));
            var highWaves = EnsureAsset<WaveConfig>(HighWavesPath, w => FillHighWaves(w, high, floorMobs.highBoss));
            // Old stub configs have no boss: replace their waves with the real tables
            if (lowWaves.boss == null) { FillLowWaves(lowWaves, floorMobs); EditorUtility.SetDirty(lowWaves); }
            if (midWaves.boss == null) { FillMidWaves(midWaves, floorMobs); EditorUtility.SetDirty(midWaves); }
            if (highWaves.boss == null) { FillHighWaves(highWaves, high, floorMobs.highBoss); EditorUtility.SetDirty(highWaves); }
            AssignWaves(lowFloor, lowWaves, legacyWaves);
            AssignWaves(midFloor, midWaves, legacyWaves);
            AssignWaves(highFloor, highWaves, legacyWaves);

            // Floors: tier is the floor's identity and is always set; artifact bonus and description only when empty
            SetupFloor(lowFloor, FloorTier.Low, ArtifactType.Magic, "Уникальные мобы: заклинатели, гиганты, делящиеся.");
            SetupFloor(midFloor, FloorTier.Middle, ArtifactType.Survival, "Обычные мобы с хорошими статами.");
            SetupFloor(highFloor, FloorTier.High, ArtifactType.Agility, "Быстрые хрупкие мобы, пробивают уклонение и сопротивление.");

            // Starter characters (1 Upper, 1 Lower, 1 General) with their special runes; stub numbers are
            // written only into characters that have no class buff and no special runes yet
            var skyVolley = EnsureAsset<RuneData>(SkyVolleyPath, r => FillSkyVolley(r, boltRune));
            var stoneRing = EnsureAsset<RuneData>(StoneRingPath, r => FillStoneRing(r, auraRune));
            var stormCall = EnsureAsset<RuneData>(StormCallPath, r => FillStormCall(r, lightningRune));
            SetupUpperHero(highCharacter, skyVolley);
            SetupLowerHero(lowCharacter, stoneRing);
            SetupGeneralHero(midCharacter, stormCall);

            var pool = AssetDatabase.LoadAssetAtPath<RunePool>(RunePoolPath);
            foreach (RuneData special in new[] { skyVolley, stoneRing, stormCall })
            {
                if (!pool.runes.Contains(special)) { pool.runes.Add(special); EditorUtility.SetDirty(pool); }
            }

            EnsureNewRunes();

            EnsureAsset<CharacterRoster>(RosterPath, r =>
            {
                foreach (CharacterData c in new[] { highCharacter, lowCharacter, midCharacter })
                    r.characters.Add(new CharacterRoster.Entry { character = c, unlockedAtStart = true });
            });
            EnsureBuildContent();

            AssetDatabase.SaveAssets();

            // 4. Scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // NewScene unloads objects from memory, so assets and sprites are reloaded from disk after it
            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalancePath);
            var runePool = AssetDatabase.LoadAssetAtPath<RunePool>(RunePoolPath);
            var charmConfig = AssetDatabase.LoadAssetAtPath<CharmConfig>(CharmConfigPath);
            var reward = AssetDatabase.LoadAssetAtPath<RuneReward>(RewardPrefabPath);
            square = AssetDatabase.LoadAssetAtPath<Sprite>(SquarePath);
            circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);

            CreateGlobalLight();

            // The Level object: everything shared by the three floors (runes, charms, XP bar, wave counter)
            var level = new GameObject("Level");
            var levelProgress = level.AddComponent<LevelProgress>();
            SetField(levelProgress, "balance", balance);
            var charms = level.AddComponent<CharmSystem>();
            SetField(charms, "config", charmConfig);
            var experience = level.AddComponent<CharmExperience>();
            var runes = level.AddComponent<RuneSystem>();

            // Floors in the mirror's cycle order: Low, Middle, High (spread 500 units apart on X)
            var specs = new[]
            {
                new FloorSpec("Floor_Low", LowFloorPath, LowCharacterPath, -FloorSpacing,
                    new Color(0.5f, 0.55f, 1f), new Color(0.11f, 0.14f, 0.26f)),
                new FloorSpec("Floor_Middle", FloorPath, CharacterPath, 0f,
                    new Color(0.45f, 0.9f, 0.5f), new Color(0.18f, 0.2f, 0.24f)),
                new FloorSpec("Floor_High", HighFloorPath, HighCharacterPath, FloorSpacing,
                    new Color(1f, 0.75f, 0.35f), new Color(0.27f, 0.2f, 0.17f)),
            };

            var floors = new Floor[specs.Length];
            var players = new Health[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                floors[i] = CreateFloor(specs[i], square, circle, balance, reward, levelProgress, experience);
                players[i] = floors[i].Character.GetComponent<Health>();
            }

            // Puts the characters chosen on the preparation screen onto the floors (runs before everything else)
            var applier = level.AddComponent<LevelLoadoutApplier>();
            SetObjectArray(applier, "floors", floors);

            const int startIndex = 1; // the level starts on the Middle floor
            CameraFollow cameraFollow = CreateCamera(floors[startIndex].Character.transform);

            var floorManagerGo = new GameObject("FloorManager");
            var floorManager = floorManagerGo.AddComponent<FloorManager>();
            SetObjectArray(floorManager, "floors", floors);
            SetField(floorManager, "runes", runes);
            SetField(floorManager, "balance", balance);
            SetField(floorManager, "levelProgress", levelProgress);
            SetField(floorManager, "cameraFollow", cameraFollow);
            SetField(floorManager, "mirrorPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(MirrorPrefabPath));

            // Debug overlay with the mob strength of every floor (F3 shows / hides it)
            var overlay = level.AddComponent<BalanceDebugOverlay>();
            SetField(overlay, "floorManager", floorManager);
            SetField(overlay, "levelProgress", levelProgress);
            SetField(overlay, "balance", balance);

            CreateUI(floorManager, players, experience, charms, runes, runePool, balance, levelProgress,
                AssetDatabase.LoadAssetAtPath<Sprite>(TrianglePath), square);
            AddLevelRewards(balance);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            // The main menu and the preparation screen are their own scenes; the menu opens on launch
            FillBestiaryTexts();
            BuildSetupScene();
            BuildMenuScene();
            SetBuildScenes(MenuScenePath, SetupScenePath, ScenePath);
            EditorSceneManager.OpenScene(ScenePath);

            Debug.Log($"[SandboxSceneBuilder] Done: {MenuScenePath} (start here), {SetupScenePath} and {ScenePath}");
        }

        // ---------- Scene objects ----------

        private static void CreateGlobalLight()
        {
            // URP 2D lights Lit sprites with 2D lights; a global light gives the whole scene even lighting
            var go = new GameObject("Global Light 2D");
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
        }

        /// <summary>Where one floor stands and how it looks.</summary>
        private readonly struct FloorSpec
        {
            public readonly string name, floorPath, characterPath;
            public readonly float offsetX;
            public readonly Color playerColor, groundColor;

            public FloorSpec(string name, string floorPath, string characterPath, float offsetX,
                Color playerColor, Color groundColor)
            {
                this.name = name;
                this.floorPath = floorPath;
                this.characterPath = characterPath;
                this.offsetX = offsetX;
                this.playerColor = playerColor;
                this.groundColor = groundColor;
            }
        }

        /// <summary>
        /// One complete floor: the root with arena, wave manager and Floor component, plus its character.
        /// Mobs, pickups and projectiles are created under the root, so the floor can freeze them all.
        /// </summary>
        private static Floor CreateFloor(FloorSpec spec, Sprite square, Sprite circle, BalanceConfig balance,
            RuneReward reward, LevelProgress levelProgress, CharmExperience experience)
        {
            var floorData = AssetDatabase.LoadAssetAtPath<FloorData>(spec.floorPath);
            var characterData = AssetDatabase.LoadAssetAtPath<CharacterData>(spec.characterPath);

            var go = new GameObject(spec.name);
            go.transform.position = new Vector3(spec.offsetX, 0f, 0f);

            var builder = go.AddComponent<ArenaBuilder>();
            SetField(builder, "floorData", floorData);
            SetField(builder, "squareSprite", square);
            SetColor(builder, "groundColor", spec.groundColor);

            GameObject player = CreatePlayer(characterData, circle, square, spec.playerColor, experience);
            player.transform.SetParent(go.transform, false);

            var waves = go.AddComponent<WaveManager>();
            SetField(waves, "floorData", floorData);
            SetField(waves, "balance", balance);
            SetField(waves, "player", player.GetComponent<Health>());
            SetField(waves, "rewardPrefab", reward);
            SetField(waves, "levelProgress", levelProgress);

            var floor = go.AddComponent<Floor>();
            SetField(floor, "data", floorData);
            SetField(floor, "character", player.GetComponent<PlayerController>());
            SetField(floor, "waves", waves);
            AddArtifacts(floor, balance);
            return floor;
        }

        private static GameObject EnsureMirrorPrefab(Sprite square)
        {
            // An older build made the mirror as a plain sprite: rebuild it when it is not a pickup yet
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(MirrorPrefabPath);
            if (existing != null && existing.GetComponent<MirrorPickup>() != null) return existing;

            // A tall pale-blue pane lying on the ground; touching it picks it up
            var go = new GameObject("Mirror");
            go.transform.localScale = new Vector3(1.0f, 1.8f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = new Color(0.7f, 0.9f, 1f, 0.95f);
            sr.sortingOrder = 7;
            var collider = go.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(1.6f, 1.2f); // a bit larger than the visual, so it's easy to grab
            go.AddComponent<MirrorPickup>();
            return SavePrefab(go, MirrorPrefabPath);
        }

        /// <summary>10 test waves of the test mob, growing in size; colors alternate so overlaps are visible.</summary>
        private static void FillTestWaves(WaveConfig config, MobData mob)
        {
            Color[] palette =
            {
                new Color(0.9f, 0.3f, 0.3f),  // red
                new Color(1f, 0.55f, 0.2f),   // orange
                new Color(0.9f, 0.3f, 0.8f),  // magenta
                new Color(0.6f, 0.15f, 0.2f), // dark red
                new Color(0.65f, 0.4f, 1f),   // violet
            };

            config.waves = new WaveDefinition[10];
            for (int i = 0; i < config.waves.Length; i++)
            {
                var wave = new WaveDefinition { tint = palette[i % palette.Length] };
                wave.mobs.Add(new WaveEntry { mob = mob, count = 14 + 4 * i });
                config.waves[i] = wave;
            }
        }

        private static RuneReward EnsureRewardPrefab(Sprite square)
        {
            var existing = AssetDatabase.LoadAssetAtPath<RuneReward>(RewardPrefabPath);
            if (existing != null) return existing;

            var go = new GameObject("RuneReward");
            go.transform.localScale = Vector3.one * 0.7f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = new Color(0.75f, 0.5f, 1f);
            sr.sortingOrder = 7;
            var collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.8f; // a bit larger than the visual, so it's easy to grab
            go.AddComponent<RuneReward>();
            return SavePrefab(go, RewardPrefabPath).GetComponent<RuneReward>();
        }

        private static GameObject CreatePlayer(CharacterData character, Sprite circle, Sprite square, Color color,
            CharmExperience experience)
        {
            var go = new GameObject("Player");
            go.tag = "Player"; // ContactDamage only hits objects with this tag

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circle;
            sr.color = color;
            sr.sortingOrder = 10; // above the floor and markers

            go.AddComponent<CircleCollider2D>();

            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;

            go.AddComponent<Health>();
            go.AddComponent<CharacterStats>(); // final stats: base + class buff (+ artifacts later)
            go.AddComponent<StatusEffects>(); // slows, stuns and damage debuffs from mobs (High floor trails)
            go.AddComponent<DamageFlash>();

            var controller = go.AddComponent<PlayerController>();
            SetField(controller, "characterData", character);
            SetField(controller, "moveAction", FindMoveAction());

            // HP bar under the character; the charm XP is shown by the bar along the bottom of the screen
            var hpBar = go.AddComponent<UnitHealthBar>();
            SetField(hpBar, "squareSprite", square);

            // Pickups feed the level's shared charm XP
            var collector = go.AddComponent<PickupCollector>();
            SetField(collector, "experience", experience);

            return go;
        }

        private static void FillMagicBolt(RuneData rune, ProjectileRune prefab)
        {
            rune.displayName = "Magic Bolt";
            rune.description = "Fires a bolt at the nearest enemy.";
            rune.behaviourPrefab = prefab;
            rune.maxLevel = 5;
            rune.levels = new[]
            {
                BoltLevel(cooldown: 1.0f, damage: 12f, count: 1),
                BoltLevel(cooldown: 0.9f, damage: 17f, count: 1),
                BoltLevel(cooldown: 0.8f, damage: 23f, count: 2),
                BoltLevel(cooldown: 0.7f, damage: 32f, count: 2),
                BoltLevel(cooldown: 0.6f, damage: 45f, count: 3),
            };
        }

        private static RuneLevelStats BoltLevel(float cooldown, float damage, int count) => new RuneLevelStats
        {
            cooldown = cooldown,
            damage = damage,
            range = 10f,
            radius = 0f,
            projectileSpeed = 16f,
            projectileCount = count,
        };

        private static XpOrb EnsureXpOrbPrefab(Sprite circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<XpOrb>(XpOrbPrefabPath);
            if (existing != null) return existing;

            var go = new GameObject("XpOrb");
            go.transform.localScale = Vector3.one * 0.3f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circle;
            sr.color = new Color(0.4f, 1f, 0.6f);
            sr.sortingOrder = 6;
            go.AddComponent<XpOrb>();
            return SavePrefab(go, XpOrbPrefabPath).GetComponent<XpOrb>();
        }

        private static Projectile EnsureBoltProjectilePrefab(Sprite circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Projectile>(BoltProjectilePath);
            if (existing != null) return existing;

            var go = new GameObject("MagicBoltProjectile");
            go.transform.localScale = Vector3.one * 0.35f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circle;
            sr.color = new Color(1f, 0.9f, 0.3f);
            sr.sortingOrder = 8;
            var collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            go.AddComponent<Projectile>();
            return SavePrefab(go, BoltProjectilePath).GetComponent<Projectile>();
        }

        private static ProjectileRune EnsureBoltRunePrefab(Projectile projectile)
        {
            var existing = AssetDatabase.LoadAssetAtPath<ProjectileRune>(BoltRunePrefabPath);
            if (existing != null) return existing;

            var go = new GameObject("MagicBoltRune");
            var rune = go.AddComponent<ProjectileRune>();
            SetField(rune, "projectilePrefab", projectile);
            return SavePrefab(go, BoltRunePrefabPath).GetComponent<ProjectileRune>();
        }

        private static CharmData EnsureCharm(string fileName, string displayName, string description,
            CharmType type, CharmGroup group, float bonus)
        {
            return EnsureAsset<CharmData>($"{CharmsFolder}/{fileName}.asset", c =>
            {
                c.displayName = displayName;
                c.description = description;
                c.type = type;
                c.group = group;
                c.bonusPerPick = bonus;
            });
        }

        private static LightningRune EnsureLightningRunePrefab(Sprite circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<LightningRune>(LightningRunePrefabPath);
            if (existing != null) return existing;

            // The bolt visual: a thin bright line (its material is created in code)
            var visualGo = new GameObject("LightningVisual");
            var line = visualGo.AddComponent<LineRenderer>();
            line.startWidth = 0.3f;
            line.endWidth = 0.12f;
            line.startColor = new Color(0.75f, 0.9f, 1f);
            line.endColor = new Color(0.5f, 0.7f, 1f);
            line.numCapVertices = 4;
            line.sortingOrder = 9;
            visualGo.AddComponent<LightningVisual>();
            var visual = SavePrefab(visualGo, LightningVisualPath).GetComponent<LightningVisual>();

            var go = new GameObject("LightningRune");
            var rune = go.AddComponent<LightningRune>();
            SetField(rune, "visualPrefab", visual);
            return SavePrefab(go, LightningRunePrefabPath).GetComponent<LightningRune>();
        }

        private static DamageAuraRune EnsureAuraRunePrefab(Sprite circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<DamageAuraRune>(AuraRunePrefabPath);
            if (existing != null) return existing;

            var go = new GameObject("DamageAuraRune");
            var rune = go.AddComponent<DamageAuraRune>();

            // Translucent circle under the mobs; DamageAuraRune scales it to the aura diameter
            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = circle;
            sr.color = new Color(0.7f, 0.25f, 1f, 0.22f);
            sr.sortingOrder = 3;
            SetField(rune, "visual", visual.transform);

            return SavePrefab(go, AuraRunePrefabPath).GetComponent<DamageAuraRune>();
        }

        private static void FillLightning(RuneData rune, LightningRune prefab)
        {
            rune.displayName = "Lightning";
            rune.description = "Strikes random enemies with lightning.";
            rune.behaviourPrefab = prefab;
            rune.maxLevel = 5;
            rune.levels = new[]
            {
                LightningLevel(cooldown: 1.8f, damage: 22f, count: 1),
                LightningLevel(cooldown: 1.6f, damage: 30f, count: 1),
                LightningLevel(cooldown: 1.4f, damage: 42f, count: 2),
                LightningLevel(cooldown: 1.2f, damage: 58f, count: 2),
                LightningLevel(cooldown: 1.0f, damage: 80f, count: 3),
            };
        }

        private static RuneLevelStats LightningLevel(float cooldown, float damage, int count) => new RuneLevelStats
        {
            cooldown = cooldown,
            damage = damage,
            range = 14f,
            radius = 0f,
            projectileSpeed = 0f,
            projectileCount = count,
        };

        private static void FillDamageAura(RuneData rune, DamageAuraRune prefab)
        {
            rune.displayName = "Damage Aura";
            rune.description = "Constantly damages enemies around you.";
            rune.behaviourPrefab = prefab;
            rune.maxLevel = 5;
            rune.levels = new[]
            {
                AuraLevel(damage: 4f, radius: 2.5f),
                AuraLevel(damage: 6f, radius: 3.0f),
                AuraLevel(damage: 9f, radius: 3.5f),
                AuraLevel(damage: 13f, radius: 4.0f),
                AuraLevel(damage: 18f, radius: 4.5f),
            };
        }

        private static RuneLevelStats AuraLevel(float damage, float radius) => new RuneLevelStats
        {
            cooldown = 0.5f, // seconds between damage ticks
            damage = damage,
            range = 0f,
            radius = radius,
            projectileSpeed = 0f,
            projectileCount = 1,
        };

        /// <summary>Saves a temporary scene object as a prefab asset and removes the temporary object.</summary>
        private static GameObject SavePrefab(GameObject go, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void CreateUI(FloorManager floorManager, Health[] players, CharmExperience experience,
            CharmSystem charms, RuneSystem runes, RunePool pool, BalanceConfig balance, LevelProgress levelProgress,
            Sprite arrowSprite, Sprite barSprite)
        {
            Font font = UiKit.Font;

            // Canvas that scales with the screen resolution
            var canvasGo = new GameObject("UI Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            // Mirror preview: a light haze over the world (created first, so the HUD is drawn above it)
            var previewGroup = new GameObject("Mirror Preview", typeof(RectTransform));
            previewGroup.transform.SetParent(canvasGo.transform, false);
            Stretch(previewGroup.GetComponent<RectTransform>());

            var haze = new GameObject("Haze", typeof(RectTransform), typeof(Image));
            haze.transform.SetParent(previewGroup.transform, false);
            Stretch(haze.GetComponent<RectTransform>());
            var hazeImage = haze.GetComponent<Image>();
            hazeImage.color = new Color(0.85f, 0.92f, 1f, 0.4f);
            hazeImage.raycastTarget = false;

            Text previewText = CreateText("Preview Text", previewGroup.transform, font, 56, TextAnchor.MiddleCenter);
            previewText.rectTransform.anchorMin = previewText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            previewText.rectTransform.pivot = new Vector2(0.5f, 1f);
            previewText.rectTransform.anchoredPosition = new Vector2(0f, -170f);
            previewText.rectTransform.sizeDelta = new Vector2(1500f, 200f);
            previewText.color = new Color(0.1f, 0.12f, 0.2f);

            var timerBack = new GameObject("Timer Back", typeof(RectTransform), typeof(Image));
            timerBack.transform.SetParent(previewGroup.transform, false);
            var timerBackRect = timerBack.GetComponent<RectTransform>();
            timerBackRect.sizeDelta = new Vector2(700f, 36f);
            timerBackRect.anchoredPosition = new Vector2(0f, -330f);
            timerBack.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f);
            timerBack.GetComponent<Image>().raycastTarget = false;

            var timerFillGo = new GameObject("Timer Fill", typeof(RectTransform), typeof(Image));
            timerFillGo.transform.SetParent(timerBack.transform, false);
            Stretch(timerFillGo.GetComponent<RectTransform>());
            var timerFill = timerFillGo.GetComponent<Image>();
            timerFill.sprite = barSprite;
            timerFill.type = Image.Type.Filled;
            timerFill.fillMethod = Image.FillMethod.Horizontal;
            timerFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            timerFill.color = new Color(0.55f, 0.75f, 1f);
            timerFill.raycastTarget = false;

            // HUD: HP text in the top-left corner
            Text hpText = CreateText("HP Text", canvasGo.transform, font, 32, TextAnchor.UpperLeft);
            var hpRect = hpText.rectTransform;
            hpRect.anchorMin = hpRect.anchorMax = hpRect.pivot = new Vector2(0f, 1f);
            hpRect.anchoredPosition = new Vector2(30f, -20f);
            hpRect.sizeDelta = new Vector2(1100f, 90f); // two lines: character + class buff, then HP

            var hud = canvasGo.AddComponent<PlayerHud>();
            SetField(hud, "floorManager", floorManager);
            SetField(hud, "healthText", hpText);
            SetField(hud, "charmExperience", experience);

            // Wave number at the top center
            Text waveText = CreateText("Wave Text", canvasGo.transform, font, 48, TextAnchor.UpperCenter);
            var waveRect = waveText.rectTransform;
            waveRect.anchorMin = waveRect.anchorMax = waveRect.pivot = new Vector2(0.5f, 1f);
            waveRect.anchoredPosition = new Vector2(0f, -20f);
            waveRect.sizeDelta = new Vector2(800f, 70f);

            var waveHud = canvasGo.AddComponent<WaveHud>();
            SetField(waveHud, "floorManager", floorManager);
            SetField(waveHud, "waveText", waveText);

            // Transitions left (under the wave text) and the mirror prompt (above the XP bar)
            Text limitText = CreateText("Transitions Text", canvasGo.transform, font, 36, TextAnchor.UpperCenter);
            limitText.rectTransform.anchorMin = limitText.rectTransform.anchorMax = limitText.rectTransform.pivot = new Vector2(0.5f, 1f);
            limitText.rectTransform.anchoredPosition = new Vector2(0f, -90f);
            limitText.rectTransform.sizeDelta = new Vector2(800f, 50f);
            limitText.color = new Color(0.7f, 0.85f, 1f);

            Text promptText = CreateText("Mirror Prompt", canvasGo.transform, font, 44, TextAnchor.LowerCenter);
            promptText.rectTransform.anchorMin = promptText.rectTransform.anchorMax = promptText.rectTransform.pivot = new Vector2(0.5f, 0f);
            promptText.rectTransform.anchoredPosition = new Vector2(0f, 60f);
            promptText.rectTransform.sizeDelta = new Vector2(1400f, 70f);

            var transitionHud = canvasGo.AddComponent<FloorTransitionHud>();
            SetField(transitionHud, "floorManager", floorManager);
            SetField(transitionHud, "balance", balance);
            SetField(transitionHud, "limitText", limitText);
            SetField(transitionHud, "promptText", promptText);
            SetField(transitionHud, "previewGroup", previewGroup);
            SetField(transitionHud, "previewText", previewText);
            SetField(transitionHud, "timerFill", timerFill);

            // Charm XP bar along the bottom edge of the screen
            var barGo = new GameObject("Charm XP Bar", typeof(RectTransform), typeof(Image));
            barGo.transform.SetParent(canvasGo.transform, false);
            var barRect = barGo.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0f, 0f);
            barRect.anchorMax = new Vector2(1f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.offsetMin = Vector2.zero;
            barRect.offsetMax = new Vector2(0f, 28f);
            var barBack = barGo.GetComponent<Image>();
            barBack.color = new Color(0f, 0f, 0f, 0.6f);
            barBack.raycastTarget = false;

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(barGo.transform, false);
            Stretch(fillGo.GetComponent<RectTransform>());
            var fillImage = fillGo.GetComponent<Image>();
            fillImage.sprite = barSprite;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.color = new Color(0.4f, 1f, 0.6f);
            fillImage.raycastTarget = false;
            SetField(hud, "xpFill", fillImage);

            // Arrow template for the off-screen reward indicator (copied per reward at runtime)
            var arrowGo = new GameObject("Reward Arrow Template", typeof(RectTransform), typeof(Image));
            arrowGo.transform.SetParent(canvasGo.transform, false);
            arrowGo.GetComponent<RectTransform>().sizeDelta = new Vector2(70f, 70f);
            var arrowImage = arrowGo.GetComponent<Image>();
            arrowImage.sprite = arrowSprite;
            arrowImage.color = new Color(0.75f, 0.5f, 1f);
            arrowImage.raycastTarget = false;
            arrowGo.SetActive(false);

            var indicator = canvasGo.AddComponent<RewardIndicator>();
            SetField(indicator, "arrowTemplate", arrowImage);

            CreateRuneChoiceScreen(canvasGo, pool, runes, balance);
            CreateCharmChoiceScreen(canvasGo, font, experience, charms);

            CreatePauseMenu(canvasGo, font, runes, charms);

            // Defeat panel: full-screen dim background, title and Restart button
            var panel = new GameObject("GameOver Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasGo.transform, false);
            Stretch(panel.GetComponent<RectTransform>());
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);

            Text title = CreateText("Title", panel.transform, font, 96, TextAnchor.MiddleCenter);
            title.text = "Поражение";
            title.rectTransform.sizeDelta = new Vector2(1000f, 150f);
            title.rectTransform.anchoredPosition = new Vector2(0f, 100f);

            var buttonGo = new GameObject("Restart Button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonGo.transform.SetParent(panel.transform, false);
            var buttonRect = buttonGo.GetComponent<RectTransform>();
            buttonRect.sizeDelta = new Vector2(360f, 90f);
            buttonRect.anchoredPosition = new Vector2(-200f, -60f);
            buttonGo.GetComponent<Image>().color = new Color(0.45f, 0.35f, 0.3f);

            Text buttonText = CreateText("Text", buttonGo.transform, font, 44, TextAnchor.MiddleCenter);
            buttonText.text = "Заново";
            Stretch(buttonText.rectTransform);

            // Back to the preparation screen (choose other characters)
            var setupGo = new GameObject("Setup Button", typeof(RectTransform), typeof(Image), typeof(Button));
            setupGo.transform.SetParent(panel.transform, false);
            var setupRect = setupGo.GetComponent<RectTransform>();
            setupRect.sizeDelta = new Vector2(360f, 90f);
            setupRect.anchoredPosition = new Vector2(200f, -60f);
            setupGo.GetComponent<Image>().color = new Color(0.3f, 0.38f, 0.5f);
            Text setupText = CreateText("Text", setupGo.transform, font, 44, TextAnchor.MiddleCenter);
            setupText.text = "Подготовка";
            Stretch(setupText.rectTransform);

            var gameOver = canvasGo.AddComponent<GameOverScreen>();
            SetObjectArray(gameOver, "players", players);
            SetField(gameOver, "panel", panel);
            SetField(gameOver, "restartButton", buttonGo.GetComponent<Button>());
            SetField(gameOver, "setupButton", setupGo.GetComponent<Button>());
            SetField(gameOver, "titleText", title);
            SetField(gameOver, "levelProgress", levelProgress);

            // HP bar of the active floor's boss (builds its own UI)
            var bossBar = canvasGo.AddComponent<BossHealthBar>();
            SetField(bossBar, "floorManager", floorManager);

            // EventSystem is needed for clicking UI; this input module works with the new Input System
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetAsLastSibling();
        }

        /// <summary>Empty full-screen panel of the rune table; RuneChoiceScreen builds the stone and the cards in it.</summary>
        private static void CreateRuneChoiceScreen(GameObject canvasGo, RunePool pool, RuneSystem runes, BalanceConfig balance)
        {
            var panel = new GameObject("RuneChoice Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasGo.transform, false);
            Stretch(panel.GetComponent<RectTransform>());
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.8f);

            var screen = canvasGo.AddComponent<RuneChoiceScreen>();
            SetField(screen, "pool", pool);
            SetField(screen, "runes", runes);
            SetField(screen, "balance", balance);
            SetField(screen, "panel", panel);
        }

        /// <summary>Pause button in the top-right corner and the empty pause panel.</summary>
        private static void CreatePauseMenu(GameObject canvasGo, Font font, RuneSystem runes, CharmSystem charms)
        {
            // Corner button
            var pauseGo = new GameObject("Pause Button", typeof(RectTransform), typeof(Image), typeof(Button));
            pauseGo.transform.SetParent(canvasGo.transform, false);
            var pauseRect = pauseGo.GetComponent<RectTransform>();
            pauseRect.anchorMin = pauseRect.anchorMax = pauseRect.pivot = new Vector2(1f, 1f);
            pauseRect.anchoredPosition = new Vector2(-30f, -20f);
            pauseRect.sizeDelta = new Vector2(90f, 90f);
            pauseGo.GetComponent<Image>().color = new Color(0.25f, 0.25f, 0.3f, 0.85f);
            Text pauseLabel = CreateText("Text", pauseGo.transform, font, 48, TextAnchor.MiddleCenter);
            pauseLabel.text = "II";
            Stretch(pauseLabel.rectTransform);

            // Panel
            var panel = new GameObject("Pause Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasGo.transform, false);
            Stretch(panel.GetComponent<RectTransform>());
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);

            // PauseMenu fills the panel itself

            var menu = canvasGo.AddComponent<PauseMenu>();
            SetField(menu, "runes", runes);
            SetField(menu, "charms", charms);
            SetField(menu, "panel", panel);
            SetField(menu, "pauseButton", pauseGo.GetComponent<Button>());
        }

        private static void CreateCharmChoiceScreen(GameObject canvasGo, Font font, CharmExperience experience,
            CharmSystem charms)
        {
            GameObject panel = CreateChoicePanel(canvasGo, font, "CharmChoice Panel", "Выбери чар", 2,
                new Color(0.22f, 0.34f, 0.3f), out Object[] slots);

            var screen = canvasGo.AddComponent<CharmChoiceScreen>();
            SetField(screen, "experience", experience);
            SetField(screen, "charms", charms);
            SetField(screen, "panel", panel);
            SetObjectArray(screen, "slots", slots);
        }

        /// <summary>Full-screen dim panel with a title and a row of cards (RuneChoiceSlot).</summary>
        private static GameObject CreateChoicePanel(GameObject canvasGo, Font font, string name, string titleText,
            int cardCount, Color cardColor, out Object[] slots)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasGo.transform, false);
            Stretch(panel.GetComponent<RectTransform>());
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);

            Text title = CreateText("Title", panel.transform, font, 72, TextAnchor.MiddleCenter);
            title.text = titleText;
            title.rectTransform.anchoredPosition = new Vector2(0f, 400f);
            title.rectTransform.sizeDelta = new Vector2(1200f, 120f);

            slots = new Object[cardCount];
            for (int i = 0; i < cardCount; i++)
            {
                var card = new GameObject($"Card {i + 1}", typeof(RectTransform), typeof(Image), typeof(Button));
                card.transform.SetParent(panel.transform, false);
                var cardRect = card.GetComponent<RectTransform>();
                cardRect.sizeDelta = new Vector2(480f, 600f);
                cardRect.anchoredPosition = new Vector2((i - (cardCount - 1) / 2f) * 540f, -20f);
                card.GetComponent<Image>().color = cardColor;

                Text nameText = CreateText("Name", card.transform, font, 48, TextAnchor.UpperCenter);
                SetCardRect(nameText.rectTransform, top: 30f, height: 80f);

                Text levelText = CreateText("Level", card.transform, font, 38, TextAnchor.UpperCenter);
                levelText.color = new Color(1f, 0.85f, 0.4f);
                SetCardRect(levelText.rectTransform, top: 120f, height: 60f);

                Text descText = CreateText("Description", card.transform, font, 34, TextAnchor.UpperCenter);
                SetCardRect(descText.rectTransform, top: 210f, height: 340f);

                var slot = card.AddComponent<RuneChoiceSlot>();
                SetField(slot, "button", card.GetComponent<Button>());
                SetField(slot, "nameText", nameText);
                SetField(slot, "levelText", levelText);
                SetField(slot, "descriptionText", descText);
                slots[i] = slot;
            }
            return panel;
        }

        /// <summary>Stretches a card's text across its width, starting 'top' pixels from the top edge.</summary>
        private static void SetCardRect(RectTransform rect, float top, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -top);
            rect.sizeDelta = new Vector2(-40f, height);
        }

        private static Text CreateText(string name, Transform parent, Font font, int fontSize, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static Mob EnsureMobPrefab(Sprite circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mob>(MobPrefabPath);
            if (existing != null) return existing;

            // Build a temporary object, save it as a prefab, then remove the temporary object
            var go = new GameObject("BasicMob");

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circle;
            sr.color = new Color(0.9f, 0.3f, 0.3f);
            sr.sortingOrder = 5; // above the floor, below the player

            go.AddComponent<CircleCollider2D>();

            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;

            go.AddComponent<Health>();
            go.AddComponent<Mob>();
            go.AddComponent<ChaseMovement>();
            go.AddComponent<ContactDamage>();
            go.AddComponent<DamageFlash>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, MobPrefabPath);
            Object.DestroyImmediate(go);
            return prefab.GetComponent<Mob>();
        }

        private static CameraFollow CreateCamera(Transform target)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 0f, -10f);

            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 10f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.08f, 0.1f);
            go.AddComponent<UniversalAdditionalCameraData>();
            go.AddComponent<AudioListener>();

            var follow = go.AddComponent<CameraFollow>();
            SetField(follow, "target", target);
            return follow;
        }

        // ---------- Assets ----------

        private static InputActionReference FindMoveAction()
        {
            // The .inputactions importer creates an InputActionReference sub-asset for every action
            var reference = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)
                .OfType<InputActionReference>()
                .FirstOrDefault(r => r.action != null && r.action.name == "Move" &&
                                     r.action.actionMap != null && r.action.actionMap.name == "Player");

            if (reference == null)
                Debug.LogError($"[SandboxSceneBuilder] Action Player/Move not found in {InputActionsPath}");
            return reference;
        }

        private static T EnsureAsset<T>(string path, System.Action<T> init) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            var asset = ScriptableObject.CreateInstance<T>();
            init?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Sprite EnsureSprite(string path, bool circle, bool triangle = false)
        {
            if (!File.Exists(path))
            {
                File.WriteAllBytes(path, MakeTexturePng(circle, triangle));
                AssetDatabase.ImportAsset(path);
            }

            // Configure the import as a sprite
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = SpritePixels;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static byte[] MakeTexturePng(bool circle, bool triangle)
        {
            var tex = new Texture2D(SpritePixels, SpritePixels, TextureFormat.RGBA32, false);
            float radius = SpritePixels / 2f;
            var pixels = new Color32[SpritePixels * SpritePixels];

            for (int y = 0; y < SpritePixels; y++)
            {
                for (int x = 0; x < SpritePixels; x++)
                {
                    byte alpha = 255;
                    if (triangle)
                    {
                        // Arrow pointing up: apex at the top row, full width at the bottom
                        float halfWidth = (1f - (y + 0.5f) / SpritePixels) * radius;
                        alpha = (byte)(Mathf.Clamp01(halfWidth - Mathf.Abs(x + 0.5f - radius)) * 255f);
                    }
                    else if (circle)
                    {
                        // Anti-aliased edge: alpha fades out over the last pixel of the radius
                        float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
                        alpha = (byte)(Mathf.Clamp01(radius - dist) * 255f);
                    }
                    pixels[y * SpritePixels + x] = new Color32(255, 255, 255, alpha);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            return png;
        }

        // ---------- Mobs (behaviour components, data, waves) ----------

        // Size scale from the design doc (tiny → giant) as unit scales
        private const float SizeTiny = 0.5f, SizeSmall = 0.75f, SizeMedium = 1f, SizeLarge = 1.4f,
            SizeHuge = 1.9f, SizeHefty = 2.5f, SizeGiant = 3.2f;

        private class HighMobs
        {
            public MobData weak, swarm, medium, strong, shooter, superShooter;
            public MobData flashIce, flashFire, flashLightning, flashVoid, seer;
        }

        /// <summary>A mob object with everything common: sprite, collider, body, Health, Mob, contact attack.</summary>
        private static GameObject CreateMobBase(string name, Sprite circle)
        {
            var go = new GameObject(name);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circle;
            sr.color = Color.white; // MobData.color decides
            sr.sortingOrder = 5; // above the floor, below the player

            go.AddComponent<CircleCollider2D>();

            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;

            go.AddComponent<Health>();
            go.AddComponent<Mob>();
            go.AddComponent<ContactDamage>();
            go.AddComponent<DamageFlash>();
            return go;
        }

        private static Mob EnsureZigzagMobPrefab(Sprite circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mob>(ZigzagMobPrefabPath);
            if (existing != null) return existing;

            GameObject go = CreateMobBase("ZigzagMob", circle);
            go.AddComponent<ZigzagMovement>();
            return SavePrefab(go, ZigzagMobPrefabPath).GetComponent<Mob>();
        }

        private static Mob EnsureShooterMobPrefab(Sprite circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mob>(ShooterMobPrefabPath);
            if (existing != null) return existing;

            GameObject go = CreateMobBase("ShooterMob", circle);
            go.AddComponent<ChaseMovement>(); // straight lines toward the player
            go.AddComponent<ShooterAttack>();
            return SavePrefab(go, ShooterMobPrefabPath).GetComponent<Mob>();
        }

        private static Mob EnsureFlashMobPrefab(Sprite circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mob>(FlashMobPrefabPath);
            if (existing != null) return existing;

            GameObject go = CreateMobBase("FlashMob", circle);
            go.AddComponent<TrailEmitter>();
            go.AddComponent<DashMovement>(); // brings its own LineRenderer for the aim line
            return SavePrefab(go, FlashMobPrefabPath).GetComponent<Mob>();
        }

        private static EnemyProjectile EnsureEnemyBulletPrefab(Sprite circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<EnemyProjectile>(EnemyBulletPrefabPath);
            if (existing != null) return existing;

            var go = new GameObject("EnemyBullet");
            go.transform.localScale = Vector3.one * 0.35f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circle;
            sr.color = new Color(1f, 0.35f, 0.3f);
            sr.sortingOrder = 8;
            go.AddComponent<CircleCollider2D>().isTrigger = true;
            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            go.AddComponent<EnemyProjectile>();
            return SavePrefab(go, EnemyBulletPrefabPath).GetComponent<EnemyProjectile>();
        }

        private static TrailZone EnsureTrailZonePrefab(Sprite circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TrailZone>(TrailZonePrefabPath);
            if (existing != null) return existing;

            // A unit circle; TrailZone.Init scales it to the trail radius
            var go = new GameObject("TrailZone");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circle;
            sr.sortingOrder = 2; // on the ground, below mobs
            var collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.5f;
            go.AddComponent<TrailZone>();
            return SavePrefab(go, TrailZonePrefabPath).GetComponent<TrailZone>();
        }

        private static MobData EnsureMob(string fileName, Mob prefab, XpOrb orb, System.Action<MobData> fill)
        {
            return EnsureAsset<MobData>($"{MobsDataFolder}/{fileName}.asset", m =>
            {
                m.prefab = prefab;
                m.xpOrbPrefab = orb;
                fill(m);
            });
        }

        private static void FillStubMob(MobData m, string name, Color color, float size, float health, float damage,
            float speed, float xp)
        {
            m.displayName = name;
            m.color = color;
            m.size = size;
            m.maxHealth = health;
            m.contactDamage = damage;
            m.moveSpeed = speed;
            m.charmXp = xp;
        }

        /// <summary>The High floor mob table from the design doc. All of them pierce dodge and resistance.</summary>
        private static HighMobs EnsureHighMobs(Mob zigzag, Mob shooter, Mob flash, XpOrb orb,
            EnemyProjectile bullet, TrailZone zone)
        {
            // Speeds relative to each other; the player has 8 without stats
            const float mainSpeed = 8.5f;   // "fast"
            const float swarmSpeed = 9f;    // faster than the bare player
            const float shooterSpeed = 5.5f; // slower than the main mobs
            const float superSpeed = 4.5f;   // slower than the shooter
            const float swarmBulletSpeed = 10.5f; // shooter bullets: a bit faster than the swarm
            const float superBulletSpeed = 20.5f;      // super-shooter bullets: much faster

            var mobs = new HighMobs();

            // Main mobs: same behaviour, stats grow with the size. Medium zigzags: medium angle, medium legs.
            mobs.weak = EnsureMob("High_Weak", zigzag, orb, m => FillHigh(m, "High: Main (weak)", Color.white, SizeSmall,
                health: 15f, damage: 6f, speed: mainSpeed, xp: 1f, zigzag: Zig(35f, 0.9f)));
            mobs.medium = EnsureMob("High_Medium", zigzag, orb, m => FillHigh(m, "High: Main (medium)", Color.white, SizeMedium,
                health: 40f, damage: 11f, speed: mainSpeed, xp: 2f, zigzag: Zig(35f, 0.9f)));
            mobs.strong = EnsureMob("High_Strong", zigzag, orb, m => FillHigh(m, "High: Main (strong)", Color.white, SizeLarge,
                health: 90f, damage: 18f, speed: mainSpeed, xp: 4f, zigzag: Zig(35f, 0.9f)));

            // Crowd: tiny, faster than the player, small zigzags (short legs) with a medium angle
            mobs.swarm = EnsureMob("High_Swarm", zigzag, orb, m => FillHigh(m, "High: Swarm", Color.white, SizeTiny,
                health: 6f, damage: 3f, speed: swarmSpeed, xp: 0.3f, zigzag: Zig(30f, 0.35f)));

            // Shooters: slower, straight lines, aim at the current position
            mobs.shooter = EnsureMob("High_Shooter", shooter, orb, m =>
            {
                FillHigh(m, "High: Shooter", Color.white, SizeSmall, health: 15f, damage: 4f, speed: shooterSpeed, xp: 2f, zigzag: Zig(0f, 1f));
                m.shooter = new ShooterSettings
                {
                    projectilePrefab = bullet, fireInterval = 1.6f, bulletSpeed = swarmBulletSpeed,
                    bulletDamage = 8f, bulletLifetime = 3f, maxFireDistance = 15f,
                };
            });
            mobs.superShooter = EnsureMob("High_SuperShooter", shooter, orb, m =>
            {
                FillHigh(m, "High: Super shooter", Color.white, SizeMedium, health: 30f, damage: 6f, speed: superSpeed, xp: 4f, zigzag: Zig(0f, 1f));
                m.shooter = new ShooterSettings
                {
                    projectilePrefab = bullet, fireInterval = 2.2f, bulletSpeed = superBulletSpeed,
                    bulletDamage = 14f, bulletLifetime = 2f, maxFireDistance = 15f,
                };
            });

            // Flash: one mob per trail type. The mob itself is tinted by its trail color.
            var ice = new Color(0.5f, 0.8f, 1f);
            var fire = new Color(1f, 0.5f, 0.2f);
            var lightning = new Color(1f, 0.95f, 0.4f);
            var voidColor = new Color(0.65f, 0.3f, 0.95f);

            mobs.flashIce = EnsureMob("High_Flash_Ice", flash, orb, m => FillFlash(m, "High: Flash (ice)", ice,
                new TrailSettings { type = TrailType.Ice, zonePrefab = zone, color = Alpha(ice, 0.5f),
                    damagePerSecond = 4f, slowFactor = 0.5f, effectDuration = 0.3f }));
            mobs.flashFire = EnsureMob("High_Flash_Fire", flash, orb, m => FillFlash(m, "High: Flash (fire)", fire,
                new TrailSettings { type = TrailType.Fire, zonePrefab = zone, color = Alpha(fire, 0.5f),
                    damagePerSecond = 8f, effectDuration = 2f }));
            mobs.flashLightning = EnsureMob("High_Flash_Lightning", flash, orb, m => FillFlash(m, "High: Flash (lightning)", lightning,
                new TrailSettings { type = TrailType.Lightning, zonePrefab = zone, color = Alpha(lightning, 0.5f),
                    instantDamage = 15f, stunSeconds = 1f }));
            mobs.flashVoid = EnsureMob("High_Flash_Void", flash, orb, m => FillFlash(m, "High: Flash (void)", voidColor,
                new TrailSettings { type = TrailType.Void, zonePrefab = zone, color = Alpha(voidColor, 0.5f),
                    slowFactor = 0.6f, damageMultiplier = 0.6f, effectDuration = 3f }));
            return mobs;
        }

        private static ZigzagSettings Zig(float angle, float leg) => new ZigzagSettings { angleDegrees = angle, legSeconds = leg };
        private static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        private static void FillHigh(MobData m, string name, Color color, float size, float health, float damage,
            float speed, float xp, ZigzagSettings zigzag)
        {
            FillStubMob(m, name, color, size, health, damage, speed, xp);
            m.ignoresDodge = true;       // the High floor pierces dodge and resistance
            m.ignoresResistance = true;
            m.zigzag = zigzag;
        }

        private static void FillFlash(MobData m, string name, Color color, TrailSettings trail)
        {
            FillHigh(m, name, color, SizeSmall, health: 25f, damage: 12f, speed: 0f, xp: 3f, zigzag: Zig(0f, 1f));
            m.trail = trail;
            m.dash = new DashSettings { aimColor = Alpha(color, 0.75f) };
        }

        private static void AssignWaves(FloorData floor, WaveConfig own, WaveConfig legacy)
        {
            if (floor.waveConfig != null && floor.waveConfig != legacy) return; // already customized
            floor.waveConfig = own;
            EditorUtility.SetDirty(floor);
        }

        /// <summary>Alternating light / dim tints: old and new waves stay distinguishable, the mob hue is kept.</summary>
        private static Color WaveTint(int index) => index % 2 == 0 ? Color.white : new Color(0.65f, 0.65f, 0.72f);

        /// <summary>10 waves of one stub mob, growing in count.</summary>
        private static void FillStubWaves(WaveConfig config, MobData mob, int baseCount, int perWave)
        {
            config.waves = new WaveDefinition[10];
            for (int i = 0; i < config.waves.Length; i++)
            {
                var wave = new WaveDefinition { tint = WaveTint(i) };
                wave.mobs.Add(new WaveEntry { mob = mob, count = baseCount + perWave * i });
                config.waves[i] = wave;
            }
        }

        // ---------- Floor mobs, bosses and waves ----------

        /// <summary>Mobs of the Middle and Low floors and the three bosses.</summary>
        private class FloorMobs
        {
            public MobData midGrunt, midBrute, midArcher, midFlanker, lowGiant, lowHulk, lowMage;
            public MobData lowSplitter, runeGiantIce, runeGiantFire, runeGiantLightning, runeGiantVoid;
            public MobData midInterceptor, midTrapper, lowMason;
            public MobData midBoss, lowBoss, highBoss;
        }

        private static MobData LoadMob(string name) => AssetDatabase.LoadAssetAtPath<MobData>($"{MobsDataFolder}/{name}.asset");

        /// <summary>
        /// Menu: refills the wave configs of all three floors (waves and boss) from the tables below.
        /// Build Sandbox Scene never overwrites an existing wave config, so run this after it when the tables change.
        /// </summary>
        [MenuItem("RunicRealm/Reset All Floor Waves")]
        public static void ResetAllWaves()
        {
            HighMobs high = LoadHighMobs();
            FloorMobs floor = LoadFloorMobs();
            var lowWaves = AssetDatabase.LoadAssetAtPath<WaveConfig>(LowWavesPath);
            var midWaves = AssetDatabase.LoadAssetAtPath<WaveConfig>(MidWavesPath);
            var highWaves = AssetDatabase.LoadAssetAtPath<WaveConfig>(HighWavesPath);
            if (high == null || floor == null || lowWaves == null || midWaves == null || highWaves == null)
            {
                Debug.LogError("[SandboxSceneBuilder] Mobs or wave configs not found. Run Add New Mobs And Balance (or Build Sandbox Scene) first.");
                return;
            }

            FillLowWaves(lowWaves, floor);
            FillMidWaves(midWaves, floor);
            FillHighWaves(highWaves, high, floor.highBoss);
            foreach (WaveConfig config in new[] { lowWaves, midWaves, highWaves }) EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Debug.Log("[SandboxSceneBuilder] Waves and bosses of all floors refilled");
        }

        private static HighMobs LoadHighMobs()
        {
            var h = new HighMobs
            {
                weak = LoadMob("High_Weak"), swarm = LoadMob("High_Swarm"), medium = LoadMob("High_Medium"),
                strong = LoadMob("High_Strong"), shooter = LoadMob("High_Shooter"), superShooter = LoadMob("High_SuperShooter"),
                flashIce = LoadMob("High_Flash_Ice"), flashFire = LoadMob("High_Flash_Fire"),
                flashLightning = LoadMob("High_Flash_Lightning"), flashVoid = LoadMob("High_Flash_Void"),
                seer = LoadMob(SeerName),
            };
            bool complete = h.weak && h.swarm && h.medium && h.strong && h.shooter && h.superShooter
                            && h.flashIce && h.flashFire && h.flashLightning && h.flashVoid && h.seer;
            return complete ? h : null;
        }

        private static FloorMobs LoadFloorMobs()
        {
            var f = new FloorMobs
            {
                midGrunt = LoadMob("Mid_Grunt"), midBrute = LoadMob("Mid_Brute"), midArcher = LoadMob("Mid_Archer"),
                midFlanker = LoadMob("Mid_Flanker"), midInterceptor = LoadMob(InterceptorName), midTrapper = LoadMob(TrapperName),
                lowSplitter = LoadMob("Low_Splitter"), lowMason = LoadMob(MasonName),
                runeGiantIce = LoadMob("Low_RuneGiant_Ice"), runeGiantFire = LoadMob("Low_RuneGiant_Fire"),
                runeGiantLightning = LoadMob("Low_RuneGiant_Lightning"), runeGiantVoid = LoadMob("Low_RuneGiant_Void"),
                lowGiant = LoadMob("Low_Giant"), lowHulk = LoadMob("Low_Hulk"), lowMage = LoadMob("Low_Mage"),
                midBoss = LoadMob("Boss_Middle"), lowBoss = LoadMob("Boss_Low"), highBoss = LoadMob("Boss_High"),
            };
            bool complete = f.midGrunt && f.midBrute && f.midArcher && f.midFlanker && f.midInterceptor && f.midTrapper
                            && f.lowMason && f.lowSplitter
                            && f.runeGiantIce && f.runeGiantFire && f.runeGiantLightning && f.runeGiantVoid && f.lowGiant && f.lowHulk && f.lowMage
                            && f.midBoss && f.lowBoss && f.highBoss;
            return complete ? f : null;
        }

        private static Mob EnsureCasterMobPrefab(Sprite circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mob>(CasterMobPrefabPath);
            if (existing != null) return existing;

            GameObject go = CreateMobBase("CasterMob", circle);
            go.AddComponent<ChaseMovement>(); // keeps its distance (MobData.keepDistance)
            go.AddComponent<SpellCasterAttack>();
            return SavePrefab(go, CasterMobPrefabPath).GetComponent<Mob>();
        }

        private static Mob EnsureSplitterPrefab(Sprite circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mob>(SplitterPrefabPath);
            if (existing != null) return existing;

            GameObject go = CreateMobBase("SplitterMob", circle);
            go.AddComponent<ChaseMovement>();
            go.AddComponent<DeathSplit>();
            return SavePrefab(go, SplitterPrefabPath).GetComponent<Mob>();
        }

        private static Mob EnsureRuneGiantPrefab(Sprite circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mob>(RuneGiantPrefabPath);
            if (existing != null) return existing;

            GameObject go = CreateMobBase("RuneGiantMob", circle);
            go.AddComponent<ChaseMovement>();
            go.AddComponent<DeathRune>(); // the rune flies out on death
            return SavePrefab(go, RuneGiantPrefabPath).GetComponent<Mob>();
        }

        /// <summary>A small spinning diamond (rotated square) plus a ground circle marking where it lands.</summary>
        private static RuneShard EnsureRuneShardPrefab(Sprite square, Sprite circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<RuneShard>(RuneShardPrefabPath);
            if (existing != null) return existing;

            var go = new GameObject("RuneShard");
            go.transform.localScale = Vector3.one * 0.55f;
            go.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.sortingOrder = 9; // above mobs: it flies

            var marker = new GameObject("Marker");
            marker.transform.SetParent(go.transform, false);
            var markerSr = marker.AddComponent<SpriteRenderer>();
            markerSr.sprite = circle;
            markerSr.sortingOrder = 1;

            var shard = go.AddComponent<RuneShard>();
            SetField(shard, "marker", marker.transform);
            return SavePrefab(go, RuneShardPrefabPath).GetComponent<RuneShard>();
        }

        private static Mob EnsureFlankerMobPrefab(Sprite circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mob>(FlankerMobPrefabPath);
            if (existing != null) return existing;

            GameObject go = CreateMobBase("FlankerMob", circle); // the base already has ContactDamage (FlankMovement listens to its hits)
            go.AddComponent<FlankMovement>();
            return SavePrefab(go, FlankerMobPrefabPath).GetComponent<Mob>();
        }

        private static SpellZone EnsureSpellZonePrefab(Sprite circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<SpellZone>(SpellZonePrefabPath);
            if (existing != null) return existing;

            // A faint unit circle (the area) with a brighter inner circle that grows until the hit
            var go = new GameObject("SpellZone");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circle;
            sr.sortingOrder = 1; // on the ground, below trails and mobs

            var fill = new GameObject("Fill");
            fill.transform.SetParent(go.transform, false);
            var fillSr = fill.AddComponent<SpriteRenderer>();
            fillSr.sprite = circle;
            fillSr.sortingOrder = 2;

            var zone = go.AddComponent<SpellZone>();
            SetField(zone, "fill", fill.transform);
            return SavePrefab(go, SpellZonePrefabPath).GetComponent<SpellZone>();
        }

        /// <summary>A boss prefab: a heavy mob (not pushed around by its crowd) with the given behaviour components.</summary>
        private static Mob EnsureBossPrefab(string path, string name, Sprite circle, params System.Type[] components)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mob>(path);
            if (existing != null) return existing;

            GameObject go = CreateMobBase(name, circle);
            go.GetComponent<Rigidbody2D>().mass = 50f;
            foreach (System.Type type in components) go.AddComponent(type);
            return SavePrefab(go, path).GetComponent<Mob>();
        }

        /// <summary>
        /// Middle floor: MANY mobs of medium and large size, a few archers. Low floor: big hard-hitting mobs
        /// and mages. Plus the three bosses. Numbers are stubs to tune in the MobData assets.
        /// </summary>
        private static FloorMobs EnsureFloorMobs(Sprite circle, Mob basicPrefab, Mob shooterPrefab, XpOrb orb,
            EnemyProjectile bullet, TrailZone trailZone)
        {
            Mob casterPrefab = EnsureCasterMobPrefab(circle);
            SpellZone spellZone = EnsureSpellZonePrefab(circle);
            Mob midBossPrefab = EnsureBossPrefab(MidBossPrefabPath, "BossMiddle", circle, typeof(ChaseMovement), typeof(ShooterAttack));
            Mob lowBossPrefab = EnsureBossPrefab(LowBossPrefabPath, "BossLow", circle, typeof(ChaseMovement), typeof(SpellCasterAttack));
            Mob highBossPrefab = EnsureBossPrefab(HighBossPrefabPath, "BossHigh", circle,
                typeof(TrailEmitter), typeof(DashMovement), typeof(ShooterAttack));

            var f = new FloorMobs();

            // Middle: crowds of medium and large mobs
            f.midGrunt = EnsureMob("Mid_Grunt", basicPrefab, orb, m => FillStubMob(m, "Middle: Grunt",
                new Color(0.55f, 0.95f, 0.6f), SizeMedium, health: 30f, damage: 8f, speed: 5.5f, xp: 1f));
            f.midBrute = EnsureMob("Mid_Brute", basicPrefab, orb, m => FillStubMob(m, "Middle: Brute",
                new Color(0.35f, 0.75f, 0.45f), SizeLarge, health: 80f, damage: 14f, speed: 4.8f, xp: 2.5f));
            f.midArcher = EnsureMob("Mid_Archer", shooterPrefab, orb, m =>
            {
                FillStubMob(m, "Middle: Archer", new Color(0.8f, 1f, 0.55f), SizeMedium, health: 25f, damage: 5f, speed: 5f, xp: 2f);
                m.keepDistance = 8f;
                m.shooter = new ShooterSettings { projectilePrefab = bullet, fireInterval = 2.2f, bulletSpeed = 10.5f, bulletDamage = 7f, bulletLifetime = 3f };
            });

            // Flanker: fast, avoids the crowd, goes around the player and attacks from the other side
            Mob flankerPrefab = EnsureFlankerMobPrefab(circle);
            f.midFlanker = EnsureMob("Mid_Flanker", flankerPrefab, orb, m =>
            {
                FillStubMob(m, "Middle: Flanker", new Color(1f, 0.85f, 0.4f), SizeMedium, health: 35f, damage: 12f, speed: 10f, xp: 2.5f);
                m.contactInterval = 0.5f;
                m.flank = new FlankSettings();
            });

            // Low: big and hard-hitting, plus mages
            f.lowGiant = EnsureMob("Low_Giant", basicPrefab, orb, m => FillStubMob(m, "Low: Giant",
                new Color(0.55f, 0.5f, 0.95f), SizeHuge, health: 90f, damage: 22f, speed: 3.8f, xp: 3f));
            f.lowHulk = EnsureMob("Low_Hulk", basicPrefab, orb, m => FillStubMob(m, "Low: Hulk",
                new Color(0.4f, 0.35f, 0.8f), SizeHefty, health: 200f, damage: 38f, speed: 3.2f, xp: 6f));
            f.lowMage = EnsureMob("Low_Mage", casterPrefab, orb, m =>
            {
                FillStubMob(m, "Low: Mage", new Color(0.85f, 0.45f, 1f), SizeMedium, health: 30f, damage: 5f, speed: 4.5f, xp: 2.5f);
                m.keepDistance = 9f;
                m.spell = new SpellSettings { zonePrefab = spellZone, castInterval = 3.5f, warningSeconds = 1.2f, radius = 2f, damage = 20f };
            });

            // Splitter: huge → 3 medium → 2 small each
            Mob splitterPrefab = EnsureSplitterPrefab(circle);
            var slime = new Color(0.35f, 0.8f, 0.8f);
            MobData splitSmall = EnsureMob("Low_Splitter_Small", basicPrefab, orb, m => FillStubMob(m, "Low: Splitter (small)",
                slime, SizeSmall, health: 12f, damage: 8f, speed: 5.5f, xp: 0.5f));
            MobData splitMedium = EnsureMob("Low_Splitter_Medium", splitterPrefab, orb, m =>
            {
                FillStubMob(m, "Low: Splitter (medium)", slime, SizeMedium, health: 30f, damage: 13f, speed: 4.8f, xp: 1f);
                m.split = new SplitSettings { piece = splitSmall, count = 2, scatter = 0.6f };
            });
            f.lowSplitter = EnsureMob("Low_Splitter", splitterPrefab, orb, m =>
            {
                FillStubMob(m, "Low: Splitter", slime, SizeHuge, health: 80f, damage: 20f, speed: 4f, xp: 2f);
                m.split = new SplitSettings { piece = splitMedium, count = 3, scatter = 1f };
            });

            // Rune giants: a giant with a rune inside; on death the rune flies past the player and leaves a round
            // zone with a Flash trail effect. One asset per effect type, tinted like the Flash of that type.
            Mob runeGiantPrefab = EnsureRuneGiantPrefab(circle);
            RuneShard shard = EnsureRuneShardPrefab(AssetDatabase.LoadAssetAtPath<Sprite>(SquarePath), circle);
            var ice = new Color(0.5f, 0.8f, 1f);
            var fire = new Color(1f, 0.5f, 0.2f);
            var lightning = new Color(1f, 0.95f, 0.4f);
            var voidColor = new Color(0.65f, 0.3f, 0.95f);
            f.runeGiantIce = EnsureMob("Low_RuneGiant_Ice", runeGiantPrefab, orb, m => FillRuneGiant(m, "Low: Rune giant (ice)", ice, shard,
                new TrailSettings { type = TrailType.Ice, damagePerSecond = 5f, slowFactor = 0.5f, effectDuration = 0.3f }, trailZone));
            f.runeGiantFire = EnsureMob("Low_RuneGiant_Fire", runeGiantPrefab, orb, m => FillRuneGiant(m, "Low: Rune giant (fire)", fire, shard,
                new TrailSettings { type = TrailType.Fire, damagePerSecond = 9f, effectDuration = 2f }, trailZone));
            f.runeGiantLightning = EnsureMob("Low_RuneGiant_Lightning", runeGiantPrefab, orb, m => FillRuneGiant(m, "Low: Rune giant (lightning)", lightning, shard,
                new TrailSettings { type = TrailType.Lightning, instantDamage = 18f, stunSeconds = 1f }, trailZone));
            f.runeGiantVoid = EnsureMob("Low_RuneGiant_Void", runeGiantPrefab, orb, m => FillRuneGiant(m, "Low: Rune giant (void)", voidColor, shard,
                new TrailSettings { type = TrailType.Void, slowFactor = 0.6f, damageMultiplier = 0.6f, effectDuration = 3f }, trailZone));

            // Bosses: giant, lots of HP, the floor's theme turned up
            f.midBoss = EnsureMob("Boss_Middle", midBossPrefab, orb, m =>
            {
                FillStubMob(m, "Командир орды", new Color(0.25f, 0.85f, 0.4f), SizeGiant, health: 600f, damage: 25f, speed: 4f, xp: 40f);
                m.shooter = new ShooterSettings { projectilePrefab = bullet, fireInterval = 3f, bulletSpeed = 8f, bulletDamage = 10f,
                    bulletLifetime = 4f, maxFireDistance = 18f, bulletsPerShot = 12, spreadDegrees = 360f };
            });
            f.lowBoss = EnsureMob("Boss_Low", lowBossPrefab, orb, m =>
            {
                FillStubMob(m, "Архимаг-колосс", new Color(0.6f, 0.3f, 0.95f), SizeGiant, health: 800f, damage: 40f, speed: 2.5f, xp: 40f);
                m.spell = new SpellSettings { zonePrefab = spellZone, castInterval = 2.8f, warningSeconds = 1.4f, radius = 2.4f,
                    damage = 30f, circlesPerCast = 5, scatter = 4f, maxCastDistance = 20f, color = new Color(0.9f, 0.3f, 0.6f, 0.35f) };
            });
            f.highBoss = EnsureMob("Boss_High", highBossPrefab, orb, m =>
            {
                var storm = new Color(1f, 0.85f, 0.3f);
                FillHigh(m, "Повелитель бури", storm, SizeHuge, health: 450f, damage: 20f, speed: 0f, xp: 40f, zigzag: Zig(0f, 1f));
                m.dash = new DashSettings { dashInterval = 3f, aimSeconds = 1.2f, aimLockSeconds = 0.3f, dashSpeed = 30f, overshoot = 4f,
                    aimLineWidth = 0.25f, aimColor = Alpha(storm, 0.75f) };
                m.trail = new TrailSettings { type = TrailType.Lightning, zonePrefab = trailZone, color = Alpha(storm, 0.5f),
                    radius = 1.1f, instantDamage = 20f, stunSeconds = 1f };
                m.shooter = new ShooterSettings { projectilePrefab = bullet, fireInterval = 1.2f, bulletSpeed = 16f, bulletDamage = 9f,
                    bulletLifetime = 2f, maxFireDistance = 16f, bulletsPerShot = 5, spreadDegrees = 50f };
            });
            EnsureBossPhases(f, bullet, spellZone);
            return f;
        }

        // ---------- Boss phases ----------

        /// <summary>Adds the two attack phases to the existing bosses without rebuilding anything (safe to run twice).</summary>
        [MenuItem("RunicRealm/Add Boss Phases")]
        public static void AddBossPhases()
        {
            EnsureBossPhases(LoadFloorMobs(),
                AssetDatabase.LoadAssetAtPath<EnemyProjectile>(EnemyBulletPrefabPath),
                AssetDatabase.LoadAssetAtPath<SpellZone>(SpellZonePrefabPath));
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Template for every boss: phase 1 = the attack it already has, phase 2 (half HP) = redder, stronger and with
        /// a second kind of attack. Written only into bosses without phases, so tuned numbers stay.
        /// </summary>
        private static void EnsureBossPhases(FloorMobs f, EnemyProjectile bullet, SpellZone spellZone)
        {
            foreach (string path in new[] { MidBossPrefabPath, LowBossPrefabPath, HighBossPrefabPath }) EnsureBossComponents(path);

            SetPhases(f.midBoss, 1.3f,
                new ShooterSettings { projectilePrefab = bullet, fireInterval = 2.2f, bulletSpeed = 9f, bulletDamage = 10f,
                    bulletLifetime = 4f, maxFireDistance = 18f, bulletsPerShot = 16, spreadDegrees = 360f },
                new SpellSettings { zonePrefab = spellZone, castInterval = 4f, warningSeconds = 1.3f, radius = 2.2f, damage = 20f,
                    circlesPerCast = 3, scatter = 4f, maxCastDistance = 20f, color = new Color(0.3f, 0.9f, 0.4f, 0.35f) });

            SetPhases(f.lowBoss, 1.3f,
                new ShooterSettings { projectilePrefab = bullet, fireInterval = 3.5f, bulletSpeed = 7f, bulletDamage = 15f,
                    bulletLifetime = 4f, maxFireDistance = 18f, bulletsPerShot = 10, spreadDegrees = 360f },
                new SpellSettings { zonePrefab = spellZone, castInterval = 2.2f, warningSeconds = 1.3f, radius = 2.4f, damage = 30f,
                    circlesPerCast = 7, scatter = 5f, maxCastDistance = 20f, color = new Color(0.9f, 0.3f, 0.6f, 0.35f) });

            SetPhases(f.highBoss, 1f,
                new ShooterSettings { projectilePrefab = bullet, fireInterval = 1.5f, bulletSpeed = 14f, bulletDamage = 9f,
                    bulletLifetime = 2f, maxFireDistance = 16f, bulletsPerShot = 12, spreadDegrees = 360f },
                new SpellSettings { zonePrefab = spellZone, castInterval = 3f, warningSeconds = 1f, radius = 1.8f, damage = 15f,
                    circlesPerCast = 2, scatter = 3f, maxCastDistance = 20f, color = new Color(1f, 0.85f, 0.3f, 0.35f) });
        }

        private static void SetPhases(MobData boss, float secondPhaseSpeed, ShooterSettings shooter, SpellSettings spell)
        {
            if (boss == null || boss.phases.Count > 0) return;
            boss.phases.Add(new BossPhase { startsAtHealth = 1f, shooter = boss.shooter, spell = boss.spell });
            boss.phases.Add(new BossPhase { startsAtHealth = 0.5f, moveSpeedMultiplier = secondPhaseSpeed,
                tint = new Color(1f, 0.6f, 0.6f), shooter = shooter, spell = spell });
            EditorUtility.SetDirty(boss);
        }

        /// <summary>Every boss prefab can use both attacks and phases; which attack is on is decided by the phase data.</summary>
        private static void EnsureBossComponents(string prefabPath)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            bool changed = false;
            foreach (System.Type type in new[] { typeof(ShooterAttack), typeof(SpellCasterAttack), typeof(BossPhases) })
            {
                if (root.GetComponent(type) != null) continue;
                root.AddComponent(type);
                changed = true;
            }
            if (changed) PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void FillRuneGiant(MobData m, string name, Color color, RuneShard shard, TrailSettings zone, TrailZone zonePrefab)
        {
            FillStubMob(m, name, Color.Lerp(new Color(0.55f, 0.5f, 0.95f), color, 0.5f), SizeHuge,
                health: 110f, damage: 22f, speed: 3.6f, xp: 4f);
            zone.zonePrefab = zonePrefab;
            zone.color = Alpha(color, 0.5f);
            zone.radius = 2.5f;
            zone.lifetime = 3f;
            m.deathRune = new DeathRuneSettings { shardPrefab = shard, flightSeconds = 1f, overshoot = 2f, zone = zone };
        }

        private static void AddWave(List<WaveDefinition> waves, params (MobData mob, int count)[] mobs)
        {
            var wave = new WaveDefinition { tint = WaveTint(waves.Count) };
            foreach ((MobData mob, int count) in mobs)
            {
                if (count > 0) wave.mobs.Add(new WaveEntry { mob = mob, count = count });
            }
            waves.Add(wave);
        }

        private static void SetBoss(WaveConfig config, MobData boss, params (MobData mob, int count)[] escort)
        {
            config.boss = boss;
            config.bossEscort = new List<WaveEntry>();
            foreach ((MobData mob, int count) in escort) config.bossEscort.Add(new WaveEntry { mob = mob, count = count });
        }

        /// <summary>
        /// Middle floor: big crowds — grunts 14 → 41 (weak, die in a few hits), brutes 2 → 11 (elites), archers from wave 1 (2 → 6),
        /// flankers (3 → 5) from the side opposite the crowd; against running in circles: interceptors from wave 4, trappers from wave 5.
        /// </summary>
        private static void FillMidWaves(WaveConfig config, FloorMobs f)
        {
            var waves = new List<WaveDefinition>();
            for (int i = 0; i < 10; i++)
                AddWave(waves, (f.midGrunt, 14 + 3 * i), (f.midBrute, 2 + i), (f.midArcher, 2 + i / 2),
                    (f.midFlanker, (12 + i) / 4), (f.midInterceptor, i >= 3 ? i / 3 + 1 : 0), (f.midTrapper, i >= 4 ? i / 4 : 0));
            config.waves = waves.ToArray();
            SetSpawnPace(config);
            SetBoss(config, f.midBoss, (f.midGrunt, 24), (f.midBrute, 6), (f.midArcher, 4), (f.midFlanker, 4), (f.midInterceptor, 3));
        }

        /// <summary>
        /// Low floor: few mobs, but huge and tanky. Giants 4 → 10, mages from wave 1 (3 → 6), splitters 1 → 3,
        /// one rune giant type per wave in turn (1 → 3) plus a second type from wave 6, hulks from wave 4 (1 → 3).
    /// Masons from wave 3 (1 → 2) block the running route with stone walls.
        /// </summary>
        private static void FillLowWaves(WaveConfig config, FloorMobs f)
        {
            MobData[] runeGiants = { f.runeGiantIce, f.runeGiantFire, f.runeGiantLightning, f.runeGiantVoid };
            var waves = new List<WaveDefinition>();
            for (int i = 0; i < 10; i++)
            {
                AddWave(waves, (f.lowGiant, 4 + 2 * i / 3), (f.lowMage, 3 + i / 3), (f.lowSplitter, 1 + i / 4), (f.lowHulk, i / 3),
                    (runeGiants[i % 4], 1 + i / 4), (runeGiants[(i + 2) % 4], i >= 5 ? 1 : 0), (f.lowMason, i >= 2 ? 1 + (i - 2) / 4 : 0));
            }
            config.waves = waves.ToArray();
            SetSpawnPace(config);
            config.wavesPerExtraGroupMob = 5; // groups of huge mobs grow slower
            SetBoss(config, f.lowBoss, (f.lowGiant, 5), (f.lowMage, 4), (f.lowHulk, 1), (f.lowMason, 1),
                (f.runeGiantIce, 1), (f.runeGiantFire, 1), (f.runeGiantLightning, 1), (f.runeGiantVoid, 1));
        }

        /// <summary>
        /// High floor: fast, agile and a lot of ranged attacks. Shooters, a crowd and Flashes already in wave 1,
        /// all four trail types and the super shooter by wave 3; later waves add numbers and bigger mobs.
    /// Seers from wave 3 (1 → 4) shoot ahead of a running player.
        /// </summary>
        private static void FillHighWaves(WaveConfig config, HighMobs h, MobData boss)
        {
            var waves = new List<WaveDefinition>();
            AddWave(waves, (h.weak, 6), (h.swarm, 8), (h.shooter, 3), (h.flashIce, 1), (h.flashFire, 1));
            AddWave(waves, (h.weak, 8), (h.swarm, 14), (h.shooter, 4), (h.flashLightning, 1), (h.flashVoid, 1));
            AddWave(waves, (h.weak, 6), (h.medium, 4), (h.swarm, 18), (h.shooter, 4), (h.superShooter, 2), (h.flashIce, 1), (h.flashLightning, 1));
            AddWave(waves, (h.medium, 6), (h.swarm, 22), (h.shooter, 5), (h.superShooter, 3), (h.flashFire, 1), (h.flashVoid, 1));
            AddWave(waves, (h.medium, 8), (h.strong, 2), (h.shooter, 7), (h.superShooter, 3), (h.swarm, 30), (h.flashIce, 1), (h.flashFire, 1), (h.flashLightning, 1));
            AddWave(waves, (h.medium, 8), (h.strong, 3), (h.shooter, 6), (h.superShooter, 4), (h.swarm, 30), (h.flashLightning, 2), (h.flashVoid, 1));
            AddWave(waves, (h.medium, 8), (h.strong, 5), (h.shooter, 8), (h.superShooter, 4), (h.swarm, 40), (h.flashIce, 1), (h.flashVoid, 2));
            AddWave(waves, (h.strong, 8), (h.shooter, 8), (h.superShooter, 6), (h.swarm, 30), (h.flashIce, 1), (h.flashFire, 1), (h.flashLightning, 1), (h.flashVoid, 1));
            AddWave(waves, (h.strong, 10), (h.shooter, 8), (h.superShooter, 7), (h.swarm, 50), (h.flashIce, 2), (h.flashFire, 2), (h.flashLightning, 2), (h.flashVoid, 2));
            AddWave(waves, (h.strong, 10), (h.shooter, 10), (h.superShooter, 8), (h.swarm, 60), (h.flashIce, 2), (h.flashFire, 2), (h.flashLightning, 2), (h.flashVoid, 2));
            // Seers from wave 3: 1, 1, 2, 2, 3, 3, 4, 4
            for (int i = 2; i < waves.Count; i++) waves[i].mobs.Add(new WaveEntry { mob = h.seer, count = i / 2 });
            config.waves = waves.ToArray();
            SetSpawnPace(config);
            SetBoss(config, boss, (h.swarm, 30), (h.weak, 8), (h.shooter, 4), (h.seer, 2), (h.flashVoid, 1), (h.flashFire, 1));
        }

        // ---------- Utilities ----------

        /// <summary>Writes a value into a private [SerializeField] field the same way the Inspector does.</summary>
        private static void SetField(Object target, string fieldName, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop == null)
            {
                Debug.LogError($"[SandboxSceneBuilder] {target.GetType().Name} has no field {fieldName}");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Writes a color into a private [SerializeField] Color field.</summary>
        private static void SetColor(Object target, string fieldName, Color value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop == null)
            {
                Debug.LogError($"[SandboxSceneBuilder] {target.GetType().Name} has no field {fieldName}");
                return;
            }
            prop.colorValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Writes an array of object references into a serialized array field.</summary>
        private static void SetObjectArray(Object target, string fieldName, Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop == null)
            {
                Debug.LogError($"[SandboxSceneBuilder] {target.GetType().Name} has no field {fieldName}");
                return;
            }
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Puts the given scenes first in the build, in this order (the first one opens on launch).</summary>
        private static void SetBuildScenes(params string[] paths)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => !paths.Contains(s.path)).ToList();
            scenes.InsertRange(0, paths.Select(p => new EditorBuildSettingsScene(p, true)));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ---------- Saves and level rewards ----------

        /// <summary>Adds the melting of artifacts after a victory to the existing Sandbox scene (safe to run twice).</summary>
        [MenuItem("RunicRealm/Add Level Rewards To Sandbox Scene")]
        public static void AddLevelRewardsToScene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Scene scene = EditorSceneManager.OpenScene(ScenePath);
            AddLevelRewards(AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalancePath));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>LevelRewards on the Level object of the open scene, linked to the victory screen.</summary>
        private static void AddLevelRewards(BalanceConfig balance)
        {
            var progress = Object.FindAnyObjectByType<LevelProgress>();
            if (!progress.TryGetComponent(out LevelRewards rewards)) rewards = progress.gameObject.AddComponent<LevelRewards>();
            SetField(rewards, "balance", balance);
            SetField(rewards, "levelProgress", progress);
            SetObjectArray(rewards, "floors", Object.FindObjectsByType<Floor>(FindObjectsInactive.Exclude)
                .OrderBy(f => f.Data.tier).ToArray<Object>());
            SetField(Object.FindAnyObjectByType<GameOverScreen>(), "levelRewards", rewards);
        }

        [MenuItem("RunicRealm/Saves/Open Save Folder")]
        public static void OpenSaveFolder() => EditorUtility.RevealInFinder(SaveSystem.FilePath);

        [MenuItem("RunicRealm/Saves/Delete Save")]
        public static void DeleteSave()
        {
            if (EditorUtility.DisplayDialog("Delete save", "Delete all progress: unlocked characters, permanent stats, completed levels?",
                    "Delete", "Cancel"))
                SaveSystem.DeleteAll();
        }

        // ---------- Artifacts ----------

        /// <summary>Adds artifacts to the existing Sandbox scene without rebuilding it (safe to run twice).</summary>
        [MenuItem("RunicRealm/Add Artifacts To Sandbox Scene")]
        public static void AddArtifactsToScene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureFolder(ArtifactsFolder);
            EnsureArtifactPrefab(AssetDatabase.LoadAssetAtPath<Sprite>(SquarePath));
            EnsureArtifactConfig();
            AssetDatabase.SaveAssets();

            Scene scene = EditorSceneManager.OpenScene(ScenePath);
            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalancePath);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.TryGetComponent(out Floor floor)) AddArtifacts(floor, balance);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>The floor's spawner and the component that keeps its character's artifacts.</summary>
        private static void AddArtifacts(Floor floor, BalanceConfig balance)
        {
            if (!floor.Character.TryGetComponent(out CharacterArtifacts _))
                floor.Character.gameObject.AddComponent<CharacterArtifacts>();

            if (!floor.TryGetComponent(out ArtifactSpawner spawner)) spawner = floor.gameObject.AddComponent<ArtifactSpawner>();
            SetField(spawner, "config", AssetDatabase.LoadAssetAtPath<ArtifactConfig>(ArtifactConfigPath));
            SetField(spawner, "balance", balance);
            SetField(spawner, "pickupPrefab", AssetDatabase.LoadAssetAtPath<ArtifactPickup>(ArtifactPrefabPath));
        }

        private static void EnsureArtifactPrefab(Sprite square)
        {
            if (AssetDatabase.LoadAssetAtPath<ArtifactPickup>(ArtifactPrefabPath) != null) return;

            // A diamond: a square turned by 45°, recolored by rarity when it appears
            var go = new GameObject("Artifact");
            go.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            go.transform.localScale = Vector3.one * 0.9f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.sortingOrder = 7;
            var collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.8f; // a bit larger than the visual, so it's easy to grab
            SetField(go.AddComponent<ArtifactPickup>(), "sprite", sr);
            SavePrefab(go, ArtifactPrefabPath);
        }

        /// <summary>The config with one stub artifact per stat; filled once, on creation.</summary>
        private static void EnsureArtifactConfig() => EnsureAsset<ArtifactConfig>(ArtifactConfigPath, c => c.artifacts.AddRange(new[]
        {
            EnsureArtifact("MoveSpeed", "Крыло ветра", ArtifactType.Agility, Pct(StatType.MoveSpeed, 0.04f), 0.07f, 0.12f),
            EnsureArtifact("Dodge", "Плащ тени", ArtifactType.Agility, Flat(StatType.DodgeChance, 0.02f), 0.035f, 0.06f),
            EnsureArtifact("PickupRadius", "Магнитный камень", ArtifactType.Agility, Pct(StatType.PickupRadius, 0.12f), 0.2f, 0.35f),

            EnsureArtifact("MaxHealth", "Сердце великана", ArtifactType.Survival, Pct(StatType.MaxHealth, 0.08f), 0.14f, 0.24f),
            EnsureArtifact("HealthRegen", "Живой корень", ArtifactType.Survival, Flat(StatType.HealthRegen, 0.3f), 0.5f, 0.9f),
            EnsureArtifact("Resistance", "Каменная кожа", ArtifactType.Survival, Flat(StatType.DamageResistance, 0.02f), 0.035f, 0.06f),

            // About as strong as charms
            EnsureArtifact("Damage", "Осколок силы", ArtifactType.Magic, Pct(StatType.Damage, 0.06f), 0.1f, 0.18f),
            EnsureArtifact("Cooldown", "Песочные часы", ArtifactType.Magic, Pct(StatType.Cooldown, -0.04f), -0.07f, -0.12f),
            EnsureArtifact("AreaRadius", "Кольцо волн", ArtifactType.Magic, Pct(StatType.AreaRadius, 0.06f), 0.1f, 0.18f),
            EnsureArtifact("Range", "Око дали", ArtifactType.Magic, Pct(StatType.Range, 0.06f), 0.1f, 0.18f),

            // Luck has no artifact yet: what it does is an open question in the design doc
            EnsureArtifact("CharmXp", "Книга чар", ArtifactType.Efficiency, Pct(StatType.CharmXpGain, 0.1f), 0.17f, 0.3f),
            EnsureArtifact("ArtifactRate", "Компас искателя", ArtifactType.Efficiency, Pct(StatType.ArtifactSpawnRate, 0.1f), 0.17f, 0.3f),
        }));

        private static ArtifactData EnsureArtifact(string fileName, string displayName, ArtifactType type,
            StatModifier common, float rare, float epic) =>
            EnsureAsset<ArtifactData>($"{ArtifactsFolder}/{fileName}.asset", a =>
            {
                a.displayName = displayName;
                a.type = type;
                a.stat = common.stat;
                a.kind = common.kind;
                a.commonValue = common.value;
                a.rareValue = rare;
                a.epicValue = epic;
            });

        // ---------- Characters and the preparation screen ----------

        [MenuItem("RunicRealm/Build Level Setup Scene")]
        public static void BuildSetupSceneFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildSetupScene();
            SetBuildScenes(MenuScenePath, SetupScenePath, ScenePath);
        }

        /// <summary>Only the main menu scene and the bestiary texts; the other scenes are not touched.</summary>
        [MenuItem("RunicRealm/Build Main Menu Scene")]
        public static void BuildMenuSceneFromMenu()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            FillBestiaryTexts();
            BuildMenuScene();
            SetBuildScenes(MenuScenePath, SetupScenePath, ScenePath);
        }

        private static void BuildSetupScene() => BuildScreenScene<LevelSetupScreen>(SetupScenePath);
        private static void BuildMenuScene() => BuildScreenScene<MainMenuScreen>(MenuScenePath);

        /// <summary>Names and descriptions of the mobs. Replaces only the old working names and empty descriptions.</summary>
        private static void FillBestiaryTexts()
        {
            var texts = new Dictionary<string, (string name, string description)>
            {
                ["High_Weak"] = ("Вихревик", "Быстрый и хрупкий. Виляет на бегу, поэтому в него трудно попасть."),
                ["High_Medium"] = ("Вихревик-боец", "Крупнее и крепче обычного вихревика, но такой же быстрый."),
                ["High_Strong"] = ("Вихревик-вожак", "Самый сильный из вихревиков."),
                ["High_Swarm"] = ("Искра", "Слабая поодиночке, но приходит большими толпами и обгоняет героя."),
                ["High_Shooter"] = ("Стрелок бури", "Держит героя на прицеле и выпускает быстрые пули."),
                ["High_SuperShooter"] = ("Снайпер бури", "Медленный, но его пули почти невозможно обогнать."),
                ["High_Flash_Ice"] = ("Ледяной Флеш", "Замирает, прицеливается и пролетает сквозь героя. Линия показывает, куда он полетит."),
                ["High_Flash_Fire"] = ("Огненный Флеш", "Замирает, прицеливается и пролетает сквозь героя. Линия показывает, куда он полетит."),
                ["High_Flash_Lightning"] = ("Молниевый Флеш", "Замирает, прицеливается и пролетает сквозь героя. Линия показывает, куда он полетит."),
                ["High_Flash_Void"] = ("Пустотный Флеш", "Замирает, прицеливается и пролетает сквозь героя. Линия показывает, куда он полетит."),
                ["Mid_Grunt"] = ("Рядовой орды", "Основа орды. Опасен числом."),
                ["Mid_Brute"] = ("Громила", "Большой и живучий, идёт вместе с рядовыми."),
                ["Mid_Archer"] = ("Лучник", "Не подходит близко и стреляет из-за спин остальных."),
                ["Mid_Flanker"] = ("Обходчик", "Не лезет в толпу, а заходит с той стороны, где героя не ждут."),
                ["Low_Giant"] = ("Гигант", "Медленный, но бьёт очень больно."),
                ["Low_Hulk"] = ("Исполин", "Почти стена. Лучше держаться от него подальше."),
                ["Low_Mage"] = ("Маг глубин", "Рисует под героем круги. У круга есть время, чтобы из него выйти."),
                ["Low_Splitter"] = ("Делящийся", "После смерти распадается на части, а те делятся ещё раз."),
                ["Low_Splitter_Medium"] = ("Делящийся (средний)", "Осколок большого делящегося."),
                ["Low_Splitter_Small"] = ("Делящийся (маленький)", "Последний осколок, дальше не делится."),
                ["Low_RuneGiant_Ice"] = ("Рунный гигант льда", "Носит в себе руну. Когда он погибает, она летит к герою."),
                ["Low_RuneGiant_Fire"] = ("Рунный гигант огня", "Носит в себе руну. Когда он погибает, она летит к герою."),
                ["Low_RuneGiant_Lightning"] = ("Рунный гигант молнии", "Носит в себе руну. Когда он погибает, она летит к герою."),
                ["Low_RuneGiant_Void"] = ("Рунный гигант пустоты", "Носит в себе руну. Когда он погибает, она летит к герою."),
                ["Boss_Middle"] = ("Командир орды", "Ведёт за собой всю орду Среднего этажа."),
                ["Boss_Low"] = ("Архимаг-колосс", "Хозяин Низкого этажа, засыпает поле боя заклинаниями."),
                ["Boss_High"] = ("Повелитель бури", "Носится по Высокому этажу молнией и стреляет на лету."),
            };

            foreach (KeyValuePair<string, (string name, string description)> entry in texts)
            {
                MobData mob = LoadMob(entry.Key);
                if (mob == null) continue;
                bool workingName = new[] { "High: ", "Middle: ", "Low: " }.Any(prefix => mob.displayName.StartsWith(prefix));
                if (workingName) mob.displayName = entry.Value.name;
                if (string.IsNullOrEmpty(mob.description)) mob.description = entry.Value.description;
                EditorUtility.SetDirty(mob);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>A menu scene: camera, canvas with the screen component (it builds its UI itself), EventSystem.</summary>
        private static void BuildScreenScene<T>(string path) where T : MonoBehaviour
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.08f, 0.1f);
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var canvasGo = new GameObject("UI Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var screen = canvasGo.AddComponent<T>();
            SetField(screen, "roster", AssetDatabase.LoadAssetAtPath<CharacterRoster>(RosterPath));
            SetObjectArray(screen, "floors", new Object[]
            {
                AssetDatabase.LoadAssetAtPath<FloorData>(LowFloorPath),
                AssetDatabase.LoadAssetAtPath<FloorData>(FloorPath),
                AssetDatabase.LoadAssetAtPath<FloorData>(HighFloorPath),
            });
            SetField(screen, "balance", AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalancePath));
            if (screen is MainMenuScreen) SetField(screen, "runePool", AssetDatabase.LoadAssetAtPath<RunePool>(RunePoolPath));

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            EditorSceneManager.SaveScene(scene, path);
        }

        private static void SetupFloor(FloorData floor, FloorTier tier, ArtifactType bonus, string description)
        {
            floor.tier = tier;
            if (floor.bonusArtifactType == ArtifactType.None) floor.bonusArtifactType = bonus;
            if (string.IsNullOrEmpty(floor.description)) floor.description = description;
            EditorUtility.SetDirty(floor);
        }

        /// <summary>True for a character that was never set up (old asset or just created).</summary>
        private static bool NeedsSetup(CharacterData c) =>
            (c.classBuff == null || c.classBuff.Count == 0) && (c.specialRunes == null || c.specialRunes.Count == 0);

        private static StatModifier Pct(StatType stat, float value) => new StatModifier(stat, StatModifierKind.Percent, value);
        private static StatModifier Flat(StatType stat, float value) => new StatModifier(stat, StatModifierKind.Flat, value);

        /// <summary>Upper: fast and fragile, strong on the High floor.</summary>
        private static void SetupUpperHero(CharacterData c, RuneData special)
        {
            if (!NeedsSetup(c)) return;
            c.displayName = "Верхний герой";
            c.description = "Быстрый и хрупкий. Силён на Высоком этаже.";
            c.characterClass = CharacterClass.Upper;
            c.color = new Color(1f, 0.75f, 0.35f);
            c.baseStats = new CharacterBaseStats { maxHealth = 80f, moveSpeed = 9f, dodgeChance = 0.15f, damageResistance = 0.05f, damage = 1.1f };
            c.classBuff = new System.Collections.Generic.List<StatModifier>
                { Pct(StatType.MoveSpeed, 0.2f), Pct(StatType.Damage, 0.2f), Flat(StatType.DodgeChance, 0.1f) };
            c.defaultArtifactPriority = ArtifactType.Agility;
            c.specialRunes = new System.Collections.Generic.List<RuneData> { special };
            EditorUtility.SetDirty(c);
        }

        /// <summary>Lower: slow and tanky, strong on the Low floor.</summary>
        private static void SetupLowerHero(CharacterData c, RuneData special)
        {
            if (!NeedsSetup(c)) return;
            c.displayName = "Нижний герой";
            c.description = "Медленный и живучий. Силён на Низком этаже.";
            c.characterClass = CharacterClass.Lower;
            c.color = new Color(0.5f, 0.55f, 1f);
            c.baseStats = new CharacterBaseStats { maxHealth = 130f, moveSpeed = 7f, dodgeChance = 0.05f, damageResistance = 0.2f, areaRadius = 1.1f };
            c.classBuff = new System.Collections.Generic.List<StatModifier>
                { Pct(StatType.MaxHealth, 0.25f), Flat(StatType.DamageResistance, 0.1f), Pct(StatType.AreaRadius, 0.2f) };
            c.defaultArtifactPriority = ArtifactType.Survival;
            c.specialRunes = new System.Collections.Generic.List<RuneData> { special };
            EditorUtility.SetDirty(c);
        }

        /// <summary>General: average, a small buff on every floor.</summary>
        private static void SetupGeneralHero(CharacterData c, RuneData special)
        {
            if (!NeedsSetup(c)) return;
            c.displayName = "Общий герой";
            c.description = "Средний во всём. Небольшой баф на любом этаже.";
            c.characterClass = CharacterClass.General;
            c.color = new Color(0.45f, 0.9f, 0.5f);
            c.baseStats = new CharacterBaseStats { maxHealth = 100f, moveSpeed = 8f, dodgeChance = 0.1f, damageResistance = 0.1f };
            c.classBuff = new System.Collections.Generic.List<StatModifier>
                { Pct(StatType.MaxHealth, 0.08f), Pct(StatType.MoveSpeed, 0.08f), Pct(StatType.Damage, 0.08f) };
            c.defaultArtifactPriority = ArtifactType.Magic;
            c.specialRunes = new System.Collections.Generic.List<RuneData> { special };
            EditorUtility.SetDirty(c);
        }

        private static void FillSpecial(RuneData rune, string name, string description, RuneBehaviour prefab, RuneLevelStats[] levels)
        {
            rune.displayName = name;
            rune.description = description;
            rune.category = RuneCategory.CharacterSpecial;
            rune.behaviourPrefab = prefab;
            rune.maxLevel = levels.Length;
            rune.levels = levels;
        }

        private static RuneLevelStats Level(float cooldown, float damage, float range, float radius, float speed, int count) =>
            new RuneLevelStats { cooldown = cooldown, damage = damage, range = range, radius = radius, projectileSpeed = speed, projectileCount = count };

        private static void FillSkyVolley(RuneData rune, ProjectileRune prefab) => FillSpecial(rune, "Sky Volley",
            "Особая руна Верхнего героя: залп быстрых снарядов.", prefab, new[]
            {
                Level(1.4f, 7f, 12f, 0f, 22f, 3), Level(1.3f, 10f, 12f, 0f, 22f, 4), Level(1.2f, 15f, 13f, 0f, 24f, 4),
                Level(1.0f, 21f, 13f, 0f, 24f, 5), Level(0.9f, 30f, 14f, 0f, 26f, 6),
            });

        private static void FillStoneRing(RuneData rune, DamageAuraRune prefab) => FillSpecial(rune, "Stone Ring",
            StoneRingText, prefab, new[]
            {
                Level(1.5f, 15f, 0f, 3.5f, 0f, 1), Level(1.5f, 22f, 0f, 4f, 0f, 1), Level(1.5f, 31f, 0f, 4.5f, 0f, 1),
                Level(1.5f, 44f, 0f, 5f, 0f, 1), Level(1.5f, 60f, 0f, 5.5f, 0f, 1),
            });

        private const string StoneRingText =
            "Особая руна Нижнего героя: раз в полторы секунды каменное кольцо вокруг героя бьёт всех, кто внутри.";

        // ---------- Fireball, Satellites, Stone Ring blows, colors and symbols ----------

        /// <summary>
        /// Adds the Fireball and Satellites runes, turns Stone Ring into rare strong blows, gives every rune its color and
        /// symbol and links the rune list to the main menu. Safe to run twice: tuned numbers are not overwritten.
        /// </summary>
        [MenuItem("RunicRealm/Add New Runes")]
        public static void AddNewRunes()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureNewRunes();

            Scene scene = EditorSceneManager.OpenScene(MenuScenePath);
            SetField(Object.FindAnyObjectByType<MainMenuScreen>(), "runePool", AssetDatabase.LoadAssetAtPath<RunePool>(RunePoolPath));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void EnsureNewRunes()
        {
            var circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
            AreaStrikeRune fireballPrefab = EnsureFireballPrefab(circle);
            OrbitRune satellitesPrefab = EnsureSatellitesPrefab();

            var fireball = EnsureAsset<RuneData>(FireballPath, r => FillCommon(r, "Fireball",
                "Бросает фаерболы в случайных врагов. В месте падения фаербол взрывается и ранит всех вокруг.", fireballPrefab, new[]
                {
                    Level(2.4f, 16f, 11f, 2f, 14f, 1), Level(2.2f, 24f, 11f, 2.2f, 14f, 1), Level(2f, 34f, 12f, 2.4f, 15f, 2),
                    Level(1.8f, 48f, 12f, 2.6f, 15f, 2), Level(1.6f, 68f, 13f, 2.8f, 16f, 3),
                }));
            var satellites = EnsureAsset<RuneData>(SatellitesPath, r => FillCommon(r, "Satellites",
                "Спутники кружат вплотную к герою. Столкнувшись с врагом, спутник ранит его и поднимает барьер: " +
                "тот отталкивает врагов и останавливает пули.", satellitesPrefab, new[]
                {
                    Orbit(0.7f, 8f, 1.5f, 7f, 2, 0.6f, 9f), Orbit(0.7f, 12f, 1.5f, 7.5f, 2, 0.75f, 10f),
                    Orbit(0.6f, 18f, 1.6f, 8f, 3, 0.75f, 10f), Orbit(0.6f, 27f, 1.6f, 8.5f, 3, 0.9f, 11f),
                    Orbit(0.5f, 40f, 1.7f, 9f, 4, 1f, 12f),
                }));

            var pool = AssetDatabase.LoadAssetAtPath<RunePool>(RunePoolPath);
            foreach (RuneData rune in new[] { fireball, satellites })
            {
                if (!pool.runes.Contains(rune)) pool.runes.Add(rune);
            }
            EditorUtility.SetDirty(pool);

            UpgradeStoneRing();
            SetLook(BoltRuneDataPath, new Color(1f, 0.85f, 0.3f), "Выпускает магический снаряд в ближайшего врага.",
                Line(0f, 0.75f, 0f, -0.75f), Line(0f, 0.75f, 0.4f, 0.3f), Line(0f, 0.75f, -0.4f, 0.3f), Line(-0.35f, -0.3f, 0.35f, -0.3f));
            SetLook(LightningRuneDataPath, new Color(0.45f, 0.75f, 1f), "Бьёт молнией по случайным врагам.",
                Line(0.3f, 0.75f, -0.35f, 0.05f), Line(-0.35f, 0.05f, 0.35f, 0.05f), Line(0.35f, 0.05f, -0.3f, -0.75f));
            SetLook(AuraRuneDataPath, new Color(0.75f, 0.35f, 1f), "Постоянно ранит врагов вокруг героя.",
                Line(0f, 0.75f, 0.7f, 0f), Line(0.7f, 0f, 0f, -0.75f), Line(0f, -0.75f, -0.7f, 0f), Line(-0.7f, 0f, 0f, 0.75f), Line(0f, 0.25f, 0f, -0.25f));
            SetLook(FireballPath, new Color(1f, 0.42f, 0.12f), null,
                // The alchemical sign of fire: a triangle pointing up, with a flame rising from its base
                Line(-0.7f, -0.6f, 0f, 0.75f), Line(0f, 0.75f, 0.7f, -0.6f), Line(0.7f, -0.6f, -0.7f, -0.6f), Line(0f, -0.6f, 0f, 0.15f));
            SetLook(SatellitesPath, new Color(0.3f, 0.95f, 0.85f), null,
                Line(-0.7f, 0.1f, -0.35f, 0.7f), Line(0.7f, -0.1f, 0.35f, -0.7f), Line(-0.25f, 0f, 0f, 0.25f), Line(0f, 0.25f, 0.25f, 0f), Line(0.25f, 0f, 0f, -0.25f), Line(0f, -0.25f, -0.25f, 0f));
            SetLook(SkyVolleyPath, new Color(1f, 0.6f, 0.75f), null,
                Line(0f, 0.75f, 0f, -0.6f), Line(-0.5f, 0.4f, -0.5f, -0.6f), Line(0.5f, 0.4f, 0.5f, -0.6f), Line(0f, 0.75f, -0.25f, 0.45f), Line(0f, 0.75f, 0.25f, 0.45f));
            SetLook(StoneRingPath, new Color(0.85f, 0.68f, 0.45f), null,
                Line(-0.4f, 0.7f, 0.4f, 0.7f), Line(0.4f, 0.7f, 0.75f, 0f), Line(0.75f, 0f, 0.4f, -0.7f), Line(0.4f, -0.7f, -0.4f, -0.7f), Line(-0.4f, -0.7f, -0.75f, 0f), Line(-0.75f, 0f, -0.4f, 0.7f));
            SetLook(StormCallPath, new Color(0.6f, 0.6f, 1f), null,
                Line(-0.65f, 0.7f, 0.65f, 0.7f), Line(0.15f, 0.7f, -0.3f, 0f), Line(-0.3f, 0f, 0.3f, 0f), Line(0.3f, 0f, -0.15f, -0.75f));

            TranslateCharms();
            AssetDatabase.SaveAssets();
        }

        private static AreaStrikeRune EnsureFireballPrefab(Sprite circle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AreaStrikeRune>(FireballRunePrefabPath);
            if (existing != null) return existing;

            var ball = new GameObject("Fireball");
            ball.transform.localScale = Vector3.one * 0.8f;
            var sr = ball.AddComponent<SpriteRenderer>();
            sr.sprite = circle;
            sr.color = new Color(1f, 0.5f, 0.2f);
            sr.sortingOrder = 13; // flies above mobs and characters
            ball.AddComponent<AreaProjectile>();
            var projectile = SavePrefab(ball, FireballProjectilePath).GetComponent<AreaProjectile>();

            var go = new GameObject("FireballRune");
            SetField(go.AddComponent<AreaStrikeRune>(), "projectilePrefab", projectile);
            return SavePrefab(go, FireballRunePrefabPath).GetComponent<AreaStrikeRune>();
        }

        private static OrbitRune EnsureSatellitesPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<OrbitRune>(SatellitesRunePrefabPath);
            if (existing != null) return existing;
            var go = new GameObject("SatellitesRune");
            go.AddComponent<OrbitRune>(); // draws its satellites itself
            return SavePrefab(go, SatellitesRunePrefabPath).GetComponent<OrbitRune>();
        }

        /// <summary>One strong blow every 1.5 seconds instead of frequent weak ticks; the damage per second stays about the same.</summary>
        private static void UpgradeStoneRing()
        {
            var rune = AssetDatabase.LoadAssetAtPath<RuneData>(StoneRingPath);
            var prefab = AssetDatabase.LoadAssetAtPath<DamageAuraRune>(StoneRingRunePrefabPath);
            if (prefab == null)
            {
                // A copy of the aura prefab with the blows turned on
                GameObject go = PrefabUtility.LoadPrefabContents(AuraRunePrefabPath);
                var so = new SerializedObject(go.GetComponent<DamageAuraRune>());
                so.FindProperty("shockwave").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                prefab = PrefabUtility.SaveAsPrefabAsset(go, StoneRingRunePrefabPath).GetComponent<DamageAuraRune>();
                PrefabUtility.UnloadPrefabContents(go);
            }

            if (rune.behaviourPrefab == prefab) return;
            FillStoneRing(rune, prefab);
            EditorUtility.SetDirty(rune);
        }

        /// <summary>Color and symbol of a rune that has no symbol yet; the text replaces only an old English one.</summary>
        private static void SetLook(string path, Color color, string russianText, params Vector4[] symbol)
        {
            var rune = AssetDatabase.LoadAssetAtPath<RuneData>(path);
            if (rune.symbol != null && rune.symbol.Length > 0) return;
            rune.color = color;
            rune.symbol = symbol;
            if (russianText != null && IsEnglish(rune.description)) rune.description = russianText;
            EditorUtility.SetDirty(rune);
        }

        private static void TranslateCharms()
        {
            foreach (CharmData charm in AssetDatabase.LoadAssetAtPath<CharmConfig>(CharmConfigPath).charms)
            {
                if (charm == null || !IsEnglish(charm.description)) continue;
                switch (charm.type)
                {
                    case CharmType.Damage: charm.description = "Все руны наносят больше урона."; break;
                    case CharmType.Radius: charm.description = "Все руны действуют на большей площади."; break;
                    case CharmType.Range: charm.description = "Все руны достают дальше."; break;
                    case CharmType.Cooldown: charm.description = "Все руны перезаряжаются быстрее."; break;
                    case CharmType.CharmXp: charm.description = "Шкала чар заполняется быстрее."; break;
                    case CharmType.Projectiles: charm.description = "Самый редкий чар. Руны выпускают на один снаряд, молнию или спутник больше."; break;
                }
                EditorUtility.SetDirty(charm);
            }
        }

        private static bool IsEnglish(string text) => string.IsNullOrEmpty(text) || text.All(c => c < 128);
        private static Vector4 Line(float x1, float y1, float x2, float y2) => new Vector4(x1, y1, x2, y2);

        private static void FillCommon(RuneData rune, string name, string description, RuneBehaviour prefab, RuneLevelStats[] levels)
        {
            FillSpecial(rune, name, description, prefab, levels);
            rune.category = RuneCategory.Common;
        }

        private static RuneLevelStats Orbit(float hitInterval, float damage, float radius, float speed, int count, float barrierSeconds, float push)
        {
            RuneLevelStats level = Level(hitInterval, damage, 0f, radius, speed, count);
            level.effectSeconds = barrierSeconds;
            level.pushSpeed = push;
            return level;
        }

        private static void FillStormCall(RuneData rune, LightningRune prefab) => FillSpecial(rune, "Storm Call",
            "Особая руна Общего героя: мощные молнии по нескольким целям.", prefab, new[]
            {
                Level(2.5f, 25f, 16f, 0f, 0f, 2), Level(2.3f, 37f, 16f, 0f, 0f, 2), Level(2.1f, 55f, 17f, 0f, 0f, 3),
                Level(1.8f, 80f, 17f, 0f, 0f, 3), Level(1.5f, 115f, 18f, 0f, 0f, 4),
            });
    }
}
