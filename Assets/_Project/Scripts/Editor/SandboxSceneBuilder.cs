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
        private const string SpawnersFolder = Root + "/Data/Spawners";
        private const string MobPrefabsFolder = Root + "/Prefabs/Mobs";
        private const string RunesDataFolder = Root + "/Data/Runes";
        private const string RunePrefabsFolder = Root + "/Prefabs/Runes";
        private const string ProjectilePrefabsFolder = Root + "/Prefabs/Projectiles";
        private const string PickupPrefabsFolder = Root + "/Prefabs/Pickups";
        private const string ScenesFolder = Root + "/Scenes";

        private const string SquarePath = SpritesFolder + "/Square.png";
        private const string CirclePath = SpritesFolder + "/Circle.png";
        private const string CharacterPath = CharactersFolder + "/TestCharacter.asset";
        private const string FloorPath = FloorsFolder + "/TestFloor.asset";
        private const string MobPrefabPath = MobPrefabsFolder + "/BasicMob.prefab";
        private const string MobDataPath = MobsDataFolder + "/TestMob.asset";
        private const string SpawnerPath = SpawnersFolder + "/TestSpawner.asset";
        private const string XpOrbPrefabPath = PickupPrefabsFolder + "/XpOrb.prefab";
        private const string BoltProjectilePath = ProjectilePrefabsFolder + "/MagicBoltProjectile.prefab";
        private const string BoltRunePrefabPath = RunePrefabsFolder + "/MagicBoltRune.prefab";
        private const string BoltRuneDataPath = RunesDataFolder + "/MagicBolt.asset";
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
            EnsureFolder(SpawnersFolder);
            EnsureFolder(MobPrefabsFolder);
            EnsureFolder(RunesDataFolder);
            EnsureFolder(RunePrefabsFolder);
            EnsureFolder(ProjectilePrefabsFolder);
            EnsureFolder(PickupPrefabsFolder);
            EnsureFolder(ScenesFolder);

            // 2. Sprites (white; color is set on the SpriteRenderer)
            Sprite square = EnsureSprite(SquarePath, circle: false);
            Sprite circle = EnsureSprite(CirclePath, circle: true);

            // 3. Data (existing assets are not overwritten — their numbers may already be tuned)
            var character = EnsureAsset<CharacterData>(CharacterPath, c => c.displayName = "Тестовый персонаж");
            EnsureAsset<FloorData>(FloorPath, null);
            Mob mobPrefab = EnsureMobPrefab(circle);
            var mobData = EnsureAsset<MobData>(MobDataPath, m => { m.displayName = "Test Mob"; m.prefab = mobPrefab; });
            EnsureAsset<SpawnerConfig>(SpawnerPath, s => s.mob = mobData);

            // Runes and XP
            XpOrb xpOrb = EnsureXpOrbPrefab(circle);
            Projectile boltProjectile = EnsureBoltProjectilePrefab(circle);
            ProjectileRune boltRune = EnsureBoltRunePrefab(boltProjectile);
            var boltData = EnsureAsset<RuneData>(BoltRuneDataPath, r => FillMagicBolt(r, boltRune));

            // Link into assets that may already exist — only fill empty references, never overwrite tuned values
            if (character.startingRune == null) { character.startingRune = boltData; EditorUtility.SetDirty(character); }
            if (mobData.xpOrbPrefab == null) { mobData.xpOrbPrefab = xpOrb; EditorUtility.SetDirty(mobData); }

            AssetDatabase.SaveAssets();

            // 4. Scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // NewScene unloads objects from memory, so assets and sprites are reloaded from disk after it
            character = AssetDatabase.LoadAssetAtPath<CharacterData>(CharacterPath);
            var floor = AssetDatabase.LoadAssetAtPath<FloorData>(FloorPath);
            var spawner = AssetDatabase.LoadAssetAtPath<SpawnerConfig>(SpawnerPath);
            square = AssetDatabase.LoadAssetAtPath<Sprite>(SquarePath);
            circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);

            CreateGlobalLight();
            GameObject player = CreatePlayer(character, circle);
            var playerHealth = player.GetComponent<Health>();
            CreateArena(floor, square, spawner, playerHealth);
            CreateCamera(player.transform);
            CreateUI(playerHealth);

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

        private static void CreateArena(FloorData floor, Sprite square, SpawnerConfig spawnerConfig, Health player)
        {
            var go = new GameObject("Arena");
            var builder = go.AddComponent<ArenaBuilder>();
            SetField(builder, "floorData", floor);
            SetField(builder, "squareSprite", square);

            var spawner = go.AddComponent<MobSpawner>();
            SetField(spawner, "config", spawnerConfig);
            SetField(spawner, "floorData", floor);
            SetField(spawner, "player", player);
        }

        private static GameObject CreatePlayer(CharacterData character, Sprite circle)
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

            go.AddComponent<CharmExperience>();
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

        /// <summary>Saves a temporary scene object as a prefab asset and removes the temporary object.</summary>
        private static GameObject SavePrefab(GameObject go, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void CreateUI(Health player)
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

            // Charm XP text right below HP
            Text xpText = CreateText("XP Text", canvasGo.transform, font, 40, TextAnchor.UpperLeft);
            var xpRect = xpText.rectTransform;
            xpRect.anchorMin = xpRect.anchorMax = xpRect.pivot = new Vector2(0f, 1f);
            xpRect.anchoredPosition = new Vector2(30f, -75f);
            xpRect.sizeDelta = new Vector2(600f, 60f);

            var hud = canvasGo.AddComponent<PlayerHud>();
            SetField(hud, "player", player);
            SetField(hud, "healthText", hpText);
            SetField(hud, "charmExperience", player.GetComponent<CharmExperience>());
            SetField(hud, "xpText", xpText);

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

        private static Sprite EnsureSprite(string path, bool circle)
        {
            if (!File.Exists(path))
            {
                File.WriteAllBytes(path, MakeTexturePng(circle));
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

        private static byte[] MakeTexturePng(bool circle)
        {
            var tex = new Texture2D(SpritePixels, SpritePixels, TextureFormat.RGBA32, false);
            float radius = SpritePixels / 2f;
            var pixels = new Color32[SpritePixels * SpritePixels];

            for (int y = 0; y < SpritePixels; y++)
            {
                for (int x = 0; x < SpritePixels; x++)
                {
                    byte alpha = 255;
                    if (circle)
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
