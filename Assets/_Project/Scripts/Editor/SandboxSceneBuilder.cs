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
    public static class SandboxSceneBuilder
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
        private const string CharacterPath = CharactersFolder + "/TestCharacter.asset";
        private const string FloorPath = FloorsFolder + "/TestFloor.asset";
        private const string MobPrefabPath = MobPrefabsFolder + "/BasicMob.prefab";
        private const string MobDataPath = MobsDataFolder + "/TestMob.asset";
        private const string WaveConfigPath = WavesFolder + "/TestWaves.asset";
        private const string BalancePath = BalanceFolder + "/BalanceConfig.asset";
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
        private const string ScenePath = ScenesFolder + "/Sandbox.unity";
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
            EnsureFolder(ScenesFolder);

            // 2. Sprites (white; color is set on the SpriteRenderer)
            Sprite square = EnsureSprite(SquarePath, circle: false);
            Sprite circle = EnsureSprite(CirclePath, circle: true);
            EnsureSprite(TrianglePath, circle: false, triangle: true);

            // 3. Data (existing assets are not overwritten — their numbers may already be tuned)
            var character = EnsureAsset<CharacterData>(CharacterPath, c => c.displayName = "Тестовый персонаж");
            var floorData = EnsureAsset<FloorData>(FloorPath, null);
            Mob mobPrefab = EnsureMobPrefab(circle);
            var mobData = EnsureAsset<MobData>(MobDataPath, m => { m.displayName = "Test Mob"; m.prefab = mobPrefab; });

            // Waves and balance
            EnsureAsset<BalanceConfig>(BalancePath, null);
            var waveConfig = EnsureAsset<WaveConfig>(WaveConfigPath, w => FillTestWaves(w, mobData));
            if (floorData.waveConfig == null) { floorData.waveConfig = waveConfig; EditorUtility.SetDirty(floorData); }
            EnsureRewardPrefab(square);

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

            // Charms: five modifiers + the config (XP bar growth, chances); the config is filled once on creation
            EnsureAsset<CharmConfig>(CharmConfigPath, c => c.charms.AddRange(new[]
            {
                EnsureCharm("Damage", "Damage", "All runes deal more damage.", CharmType.Damage, CharmGroup.Major, 0.15f),
                EnsureCharm("Radius", "Radius", "All runes cover a bigger area.", CharmType.Radius, CharmGroup.Major, 0.15f),
                EnsureCharm("Range", "Range", "All runes reach farther.", CharmType.Range, CharmGroup.Major, 0.15f),
                EnsureCharm("Cooldown", "Cooldown", "All runes recharge faster.", CharmType.Cooldown, CharmGroup.Minor, 0.10f),
                EnsureCharm("CharmXp", "Charm XP", "Charm XP fills the bar faster.", CharmType.CharmXp, CharmGroup.Minor, 0.25f),
            }));

            // Link into assets that may already exist — only fill empty references, never overwrite tuned values
            if (character.startingRune == null) { character.startingRune = boltData; EditorUtility.SetDirty(character); }
            if (mobData.xpOrbPrefab == null) { mobData.xpOrbPrefab = xpOrb; EditorUtility.SetDirty(mobData); }

            AssetDatabase.SaveAssets();

            // 4. Scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // NewScene unloads objects from memory, so assets and sprites are reloaded from disk after it
            character = AssetDatabase.LoadAssetAtPath<CharacterData>(CharacterPath);
            var floor = AssetDatabase.LoadAssetAtPath<FloorData>(FloorPath);
            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalancePath);
            var runePool = AssetDatabase.LoadAssetAtPath<RunePool>(RunePoolPath);
            var charmConfig = AssetDatabase.LoadAssetAtPath<CharmConfig>(CharmConfigPath);
            var reward = AssetDatabase.LoadAssetAtPath<RuneReward>(RewardPrefabPath);
            square = AssetDatabase.LoadAssetAtPath<Sprite>(SquarePath);
            circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);

            CreateGlobalLight();
            var levelProgress = new GameObject("Level").AddComponent<LevelProgress>();
            GameObject player = CreatePlayer(character, circle, square, charmConfig);
            var playerHealth = player.GetComponent<Health>();
            WaveManager waves = CreateArena(floor, square, balance, reward, levelProgress, playerHealth);
            CreateCamera(player.transform);
            CreateUI(playerHealth, waves, runePool, floor, AssetDatabase.LoadAssetAtPath<Sprite>(TrianglePath), square);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[SandboxSceneBuilder] Done: {ScenePath}");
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

        private static WaveManager CreateArena(FloorData floor, Sprite square, BalanceConfig balance,
            RuneReward reward, LevelProgress levelProgress, Health player)
        {
            var go = new GameObject("Arena");
            var builder = go.AddComponent<ArenaBuilder>();
            SetField(builder, "floorData", floor);
            SetField(builder, "squareSprite", square);

            var waves = go.AddComponent<WaveManager>();
            SetField(waves, "floorData", floor);
            SetField(waves, "balance", balance);
            SetField(waves, "player", player);
            SetField(waves, "rewardPrefab", reward);
            SetField(waves, "levelProgress", levelProgress);
            return waves;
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
                var wave = new WaveDefinition { spawnInterval = 0.9f, tint = palette[i % palette.Length] };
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

        private static GameObject CreatePlayer(CharacterData character, Sprite circle, Sprite square, CharmConfig charmConfig)
        {
            var go = new GameObject("Player");
            go.tag = "Player"; // ContactDamage only hits objects with this tag

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circle;
            sr.color = new Color(0.4f, 0.8f, 1f);
            sr.sortingOrder = 10; // above the floor and markers

            go.AddComponent<CircleCollider2D>();

            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;

            go.AddComponent<Health>();
            go.AddComponent<DamageFlash>();

            var controller = go.AddComponent<PlayerController>();
            SetField(controller, "characterData", character);
            SetField(controller, "moveAction", FindMoveAction());

            var charms = go.AddComponent<CharmSystem>();
            SetField(charms, "config", charmConfig);
            go.AddComponent<CharmExperience>();
            var xpBar = go.AddComponent<UnitXpBar>();
            SetField(xpBar, "squareSprite", square);
            go.AddComponent<PickupCollector>();
            go.AddComponent<RuneSystem>();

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
                BoltLevel(cooldown: 1.0f, damage: 10f, count: 1),
                BoltLevel(cooldown: 0.9f, damage: 12f, count: 1),
                BoltLevel(cooldown: 0.8f, damage: 14f, count: 2),
                BoltLevel(cooldown: 0.7f, damage: 16f, count: 2),
                BoltLevel(cooldown: 0.6f, damage: 20f, count: 3),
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
                LightningLevel(cooldown: 1.8f, damage: 18f, count: 1),
                LightningLevel(cooldown: 1.6f, damage: 22f, count: 1),
                LightningLevel(cooldown: 1.4f, damage: 26f, count: 2),
                LightningLevel(cooldown: 1.2f, damage: 30f, count: 2),
                LightningLevel(cooldown: 1.0f, damage: 36f, count: 3),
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
                AuraLevel(damage: 5f, radius: 3.0f),
                AuraLevel(damage: 6f, radius: 3.5f),
                AuraLevel(damage: 8f, radius: 4.0f),
                AuraLevel(damage: 10f, radius: 4.5f),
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

        private static void CreateUI(Health player, WaveManager waves, RunePool pool, FloorData floor, Sprite arrowSprite, Sprite barSprite)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Canvas that scales with the screen resolution
            var canvasGo = new GameObject("UI Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            // HUD: HP text in the top-left corner
            Text hpText = CreateText("HP Text", canvasGo.transform, font, 40, TextAnchor.UpperLeft);
            var hpRect = hpText.rectTransform;
            hpRect.anchorMin = hpRect.anchorMax = hpRect.pivot = new Vector2(0f, 1f);
            hpRect.anchoredPosition = new Vector2(30f, -20f);
            hpRect.sizeDelta = new Vector2(600f, 60f);

            var hud = canvasGo.AddComponent<PlayerHud>();
            SetField(hud, "player", player);
            SetField(hud, "healthText", hpText);
            SetField(hud, "charmExperience", player.GetComponent<CharmExperience>());

            // Wave number at the top center
            Text waveText = CreateText("Wave Text", canvasGo.transform, font, 48, TextAnchor.UpperCenter);
            var waveRect = waveText.rectTransform;
            waveRect.anchorMin = waveRect.anchorMax = waveRect.pivot = new Vector2(0.5f, 1f);
            waveRect.anchoredPosition = new Vector2(0f, -20f);
            waveRect.sizeDelta = new Vector2(800f, 70f);

            var waveHud = canvasGo.AddComponent<WaveHud>();
            SetField(waveHud, "waveManager", waves);
            SetField(waveHud, "waveText", waveText);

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

            CreateRuneChoiceScreen(canvasGo, font, pool, floor);
            CreateCharmChoiceScreen(canvasGo, font, player.GetComponent<CharmExperience>(), player.GetComponent<CharmSystem>());

            CreatePauseMenu(canvasGo, font, player.GetComponent<RuneSystem>(), player.GetComponent<CharmSystem>());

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
            buttonRect.anchoredPosition = new Vector2(0f, -60f);
            buttonGo.GetComponent<Image>().color = new Color(0.45f, 0.35f, 0.3f);

            Text buttonText = CreateText("Text", buttonGo.transform, font, 44, TextAnchor.MiddleCenter);
            buttonText.text = "Заново";
            Stretch(buttonText.rectTransform);

            var gameOver = canvasGo.AddComponent<GameOverScreen>();
            SetField(gameOver, "player", player);
            SetField(gameOver, "panel", panel);
            SetField(gameOver, "restartButton", buttonGo.GetComponent<Button>());

            // EventSystem is needed for clicking UI; this input module works with the new Input System
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetAsLastSibling();
        }

        /// <summary>Full-screen panel with a title and 3 rune cards; hidden at start by RuneChoiceScreen.</summary>
        private static void CreateRuneChoiceScreen(GameObject canvasGo, Font font, RunePool pool, FloorData floor)
        {
            GameObject panel = CreateChoicePanel(canvasGo, font, "RuneChoice Panel", "Выбери руну", 3,
                new Color(0.3f, 0.26f, 0.34f), out Object[] slots);

            var screen = canvasGo.AddComponent<RuneChoiceScreen>();
            SetField(screen, "pool", pool);
            SetField(screen, "floor", floor);
            SetField(screen, "panel", panel);
            SetObjectArray(screen, "slots", slots);
        }

        /// <summary>Pause button in the top-right corner and the pause panel (runes and charms lists, Resume).</summary>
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

            Text title = CreateText("Title", panel.transform, font, 80, TextAnchor.MiddleCenter);
            title.text = "Пауза";
            title.rectTransform.anchoredPosition = new Vector2(0f, 460f);
            title.rectTransform.sizeDelta = new Vector2(1000f, 120f);

            Text runesText = CreateListText("Runes Text", panel.transform, font, new Vector2(-480f, 40f));
            Text charmsText = CreateListText("Charms Text", panel.transform, font, new Vector2(480f, 40f));

            var resumeGo = new GameObject("Resume Button", typeof(RectTransform), typeof(Image), typeof(Button));
            resumeGo.transform.SetParent(panel.transform, false);
            var resumeRect = resumeGo.GetComponent<RectTransform>();
            resumeRect.sizeDelta = new Vector2(420f, 100f);
            resumeRect.anchoredPosition = new Vector2(0f, -440f);
            resumeGo.GetComponent<Image>().color = new Color(0.3f, 0.5f, 0.35f);
            Text resumeLabel = CreateText("Text", resumeGo.transform, font, 48, TextAnchor.MiddleCenter);
            resumeLabel.text = "Продолжить";
            Stretch(resumeLabel.rectTransform);

            var menu = canvasGo.AddComponent<PauseMenu>();
            SetField(menu, "runes", runes);
            SetField(menu, "charms", charms);
            SetField(menu, "panel", panel);
            SetField(menu, "pauseButton", pauseGo.GetComponent<Button>());
            SetField(menu, "resumeButton", resumeGo.GetComponent<Button>());
            SetField(menu, "runesText", runesText);
            SetField(menu, "charmsText", charmsText);
        }

        /// <summary>A big left-aligned text block for the pause lists.</summary>
        private static Text CreateListText(string name, Transform parent, Font font, Vector2 position)
        {
            Text text = CreateText(name, parent, font, 30, TextAnchor.UpperLeft);
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.rectTransform.anchoredPosition = position;
            text.rectTransform.sizeDelta = new Vector2(860f, 760f);
            return text;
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

        private static void CreateCamera(Transform target)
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

        private static void AddSceneToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
