using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RunicRealm.EditorTools
{
    /// <summary>
    /// Ultra runes: 7 for any floor, one for each floor, one for every character, plus the altar and the system in the
    /// Sandbox scene. Existing assets are never overwritten, so the numbers can be tuned in the Inspector.
    /// </summary>
    public static partial class SandboxSceneBuilder
    {
        private const string UltraRunesFolder = Root + "/Data/UltraRunes";
        private const string AltarPrefabPath = PickupPrefabsFolder + "/UltraAltar.prefab";

        // Wanted strength: damage against a crowd / the sum of the runes that disappear
        private static readonly Vector2 UltraCrowdRatio = new Vector2(1.3f, 1.9f);
        private const float UltraOneMobRatio = 0.9f; // against one mob (a boss) it must not become a loss

        [MenuItem("RunicRealm/Add Ultra Runes")]
        public static void AddUltraRunes()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureUltraRunes();
            CheckUltraRunes();

            Scene scene = EditorSceneManager.OpenScene(ScenePath);
            AddUltraSystem();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[SandboxSceneBuilder] Ultra runes are in place");
        }

        /// <summary>UltraRuneSystem on the Level object of the open scene.</summary>
        private static void AddUltraSystem()
        {
            var runes = Object.FindAnyObjectByType<RuneSystem>();
            if (!runes.TryGetComponent(out UltraRuneSystem system)) system = runes.gameObject.AddComponent<UltraRuneSystem>();
            SetField(system, "pool", AssetDatabase.LoadAssetAtPath<RunePool>(RunePoolPath));
            SetField(system, "runes", runes);
            SetField(system, "balance", AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalancePath));
            SetField(system, "levelProgress", Object.FindAnyObjectByType<LevelProgress>());
            SetField(system, "floorManager", Object.FindAnyObjectByType<FloorManager>());
            SetField(system, "altarPrefab", AssetDatabase.LoadAssetAtPath<UltraAltar>(AltarPrefabPath));
        }

        private static void EnsureUltraRunes()
        {
            EnsureFolder(UltraRunesFolder);
            EnsureAltarPrefab();
            BuildPrefabs p = EnsureBuildPrefabs();
            var lightning = AssetDatabase.LoadAssetAtPath<LightningRune>(LightningRunePrefabPath);
            var stoneRing = AssetDatabase.LoadAssetAtPath<DamageAuraRune>(StoneRingRunePrefabPath);
            var whirl = RunePrefab<SlashRune>("WhirlRune", so => { Run(so); so.FindProperty("arcDegrees").floatValue = 360f; });

            const RuneCategory common = RuneCategory.Common, floorRune = RuneCategory.FloorUnique, special = RuneCategory.CharacterSpecial;
            var ultras = new List<UltraRuneData>
            {
                // Any floor: two finished common runes of one build
                Ultra("Ultra_Tempest", "Tempest", common, RuneBuild.Volley, p.chain, new Color(0.5f, 0.75f, 1f),
                    "Буря молний: каждая глушит врага и летит к следующему.",
                    One(1.1f, 140f, range: 14f, radius: 6f, count: 7),
                    r => r.effects.stunSeconds = 0.25f,
                    Recipe("Lightning", 5, "ChainLightning", 5),
                    Line(-0.7f, 0.7f, 0.7f, 0.7f), Line(0.1f, 0.7f, -0.3f, 0.1f), Line(-0.3f, 0.1f, 0.3f, 0.1f), Line(0.3f, 0.1f, -0.1f, -0.75f), Line(-0.7f, 0.7f, -0.7f, 0.1f), Line(0.7f, 0.7f, 0.7f, 0.1f)),
                Ultra("Ultra_Inferno", "Inferno", common, RuneBuild.Field, p.acid, new Color(1f, 0.3f, 0.08f),
                    "Огненный дождь: взрывы оставляют горящую землю, враги горят и после выхода.",
                    One(1.8f, 88f, range: 14f, radius: 3.2f, speed: 16f, count: 3),
                    r => { r.effects.burnShare = 0.4f; r.effects.burnSeconds = 2f; },
                    Recipe("Fireball", 5, "LavaPool", 5),
                    Line(-0.7f, -0.7f, 0f, 0.3f), Line(0f, 0.3f, 0.7f, -0.7f), Line(0.7f, -0.7f, -0.7f, -0.7f), Line(0f, 0.3f, 0f, 0.8f), Line(-0.5f, 0.2f, -0.5f, 0.7f), Line(0.5f, 0.2f, 0.5f, 0.7f)),
                Ultra("Ultra_AbsoluteZero", "Absolute Zero", common, RuneBuild.Guardian, p.aura, new Color(0.6f, 0.9f, 1f),
                    "Ледяной круг: враги внутри едва ползут и быстро теряют HP.",
                    One(0.5f, 25f, radius: 5.5f),
                    r => { r.effects.slow = 0.55f; r.effects.slowSeconds = 1f; Grow(r, StatType.MaxHealth, 100f, 0.006f); },
                    Recipe("DamageAura", 5, "FrostAura", 5),
                    Line(0f, 0.75f, 0f, -0.75f), Line(-0.65f, 0.38f, 0.65f, -0.38f), Line(-0.65f, -0.38f, 0.65f, 0.38f), Line(-0.25f, 0.75f, 0.25f, 0.75f), Line(-0.25f, -0.75f, 0.25f, -0.75f)),
                Ultra("Ultra_Bastion", "Bastion", common, RuneBuild.Guardian, p.shield, new Color(0.7f, 0.85f, 0.8f),
                    "Огромный щит. Разбитый, он взрывается и отбрасывает толпу. Повышает HP и сопротивление.",
                    One(5f, 170f, radius: 5f),
                    r =>
                    {
                        r.effects.push = 3f;
                        Grow(r, StatType.MaxHealth, 100f, 0.01f);
                        r.passivePerLevel.Add(Pct(StatType.MaxHealth, 0.15f));
                        r.passivePerLevel.Add(Flat(StatType.DamageResistance, 0.1f));
                    },
                    Recipe("RuneShield", 5, "Thorns", 5),
                    Line(-0.7f, -0.75f, -0.7f, 0.75f), Line(0.7f, -0.75f, 0.7f, 0.75f), Line(-0.7f, 0.35f, 0.7f, 0.35f), Line(0f, 0.35f, 0f, -0.75f)),
                Ultra("Ultra_DragonLance", "Dragon Lance", common, RuneBuild.Duelist, p.thrust, new Color(1f, 0.8f, 0.45f),
                    "Длинное копьё пронзает всех на пути и часто бьёт критом. Заряжается от бега.",
                    One(0.9f, 130f, range: 8f, radius: 0.9f, count: 2),
                    r => { r.effects.critChance = 0.3f; r.effects.critMultiplier = 3f; Grow(r, StatType.MoveSpeed, NormalRunSpeed, 0.14f); },
                    Recipe("SpearThrust", 5, "BladeBoomerang", 5),
                    Line(-0.75f, -0.75f, 0.75f, 0.75f), Line(0.75f, 0.75f, 0.75f, 0.15f), Line(0.75f, 0.75f, 0.15f, 0.75f), Line(-0.65f, 0f, 0f, -0.65f)),
                Ultra("Ultra_SpiritLegion", "Spirit Legion", common, RuneBuild.Volley, p.familiar, new Color(0.7f, 1f, 0.85f),
                    "Шесть духов летают рядом с героем и без остановки стреляют по врагам.",
                    One(0.7f, 72f, range: 13f, speed: 18f, count: 6),
                    null,
                    Recipe("MagicBolt", 5, "SpiritLantern", 5),
                    Line(-0.7f, 0.7f, -0.7f, -0.2f), Line(0f, 0.7f, 0f, -0.2f), Line(0.7f, 0.7f, 0.7f, -0.2f), Line(-0.7f, -0.2f, 0f, -0.75f), Line(0.7f, -0.2f, 0f, -0.75f)),
                Ultra("Ultra_SoulReaper", "Soul Reaper", common, RuneBuild.Guardian, p.aura, new Color(0.6f, 0.95f, 0.5f),
                    "Аура смерти: проклятые враги слабеют, а герой лечится их жизнью.",
                    One(0.5f, 17f, radius: 5.5f),
                    r =>
                    {
                        r.effects.vulnerability = 0.3f;
                        r.effects.vulnerabilitySeconds = 1.5f;
                        r.effects.lifesteal = 0.05f;
                        r.effects.lifestealMaxPerSecond = 0.035f;
                        Grow(r, StatType.MaxHealth, 100f, 0.006f);
                    },
                    Recipe("Mid_Harvest", 5, "Low_Curse", 5),
                    Line(-0.5f, -0.75f, 0.2f, 0.75f), Line(0.2f, 0.75f, -0.6f, 0.5f), Line(-0.6f, 0.5f, -0.75f, 0.1f), Line(0.2f, 0.75f, 0.7f, 0.55f), Line(0.1f, -0.6f, 0.7f, -0.6f)),

                // One floor only; the second and third rune need a lower level: they are found only there
                Ultra("Ultra_Hurricane", "Hurricane", floorRune, RuneBuild.Duelist, p.homing, new Color(0.6f, 1f, 0.95f),
                    "Рой лезвий сам находит врагов со всех сторон. Герой бегает быстрее.",
                    One(0.8f, 44f, range: 16f, speed: 22f, count: 10),
                    r => { r.floor = Floor(HighFloorPath); Grow(r, StatType.MoveSpeed, NormalRunSpeed, 0.12f); r.passivePerLevel.Add(Pct(StatType.MoveSpeed, 0.12f)); },
                    Recipe("High_WindBlades", 5, "High_Tailwind", 3, "High_ThunderStep", 3),
                    Line(-0.75f, 0.05f, -0.25f, 0.4f), Line(-0.25f, 0.4f, 0.25f, 0.05f), Line(0.25f, 0.05f, 0.75f, 0.4f), Line(-0.75f, -0.4f, -0.25f, -0.05f), Line(-0.25f, -0.05f, 0.25f, -0.4f), Line(0.25f, -0.4f, 0.75f, -0.05f)),
                Ultra("Ultra_Singularity", "Singularity", floorRune, RuneBuild.Field, p.zone, new Color(0.65f, 0.25f, 1f),
                    "Две огромные воронки стягивают толпу и перемалывают её.",
                    One(5f, 22f, range: 12f, radius: 4.5f, count: 2, seconds: 4f, push: 11f),
                    r => r.floor = Floor(FloorPath),
                    Recipe("Mid_BlackHole", 5, "Mid_Earthquake", 4),
                    Line(0.7f, 0.7f, -0.7f, 0.7f), Line(-0.7f, 0.7f, -0.7f, -0.7f), Line(-0.7f, -0.7f, 0.7f, -0.7f), Line(0.7f, -0.7f, 0.7f, 0.1f), Line(0.7f, 0.1f, -0.1f, 0.1f)),
                Ultra("Ultra_Cataclysm", "Cataclysm", floorRune, RuneBuild.Duelist, p.hammer, new Color(1f, 0.5f, 0.25f),
                    "Два молота раскалывают землю под самыми живучими врагами, глушат и добивают раненых.",
                    One(2f, 260f, range: 13f, radius: 2.6f, count: 2),
                    r => { r.floor = Floor(LowFloorPath); r.effects.maxHealthShare = 0.06f; r.effects.executeBelow = 0.15f; r.effects.stunSeconds = 0.6f; },
                    Recipe("Low_TitanHammer", 5, "Low_RuneMines", 3, "Low_StoneWall", 3),
                    Line(-0.6f, 0.75f, 0.6f, 0.75f), Line(-0.6f, 0.75f, -0.6f, 0.3f), Line(0.6f, 0.75f, 0.6f, 0.3f), Line(-0.6f, 0.3f, 0.6f, 0.3f), Line(0f, 0.3f, 0f, -0.4f), Line(0f, -0.4f, -0.6f, -0.75f), Line(0f, -0.4f, 0.6f, -0.75f)),

                // Characters: the starting rune at level 5 and the second special one at level 3, so they are the first ones within reach
                Ultra("Ultra_StarLances", "Star Lances", special, RuneBuild.Volley, p.killShot, new Color(1f, 0.75f, 0.85f),
                    "Пять звёздных копий летят в самых живучих врагов и пробивают толпу насквозь.",
                    One(0.9f, 42f, range: 16f, speed: 30f, count: 5),
                    null,
                    Recipe("Special_SkyVolley", 5, "Special_Starfall", 3),
                    Line(0f, 0.75f, 0.47f, -0.65f), Line(0.47f, -0.65f, -0.75f, 0.2f), Line(-0.75f, 0.2f, 0.75f, 0.2f), Line(0.75f, 0.2f, -0.47f, -0.65f), Line(-0.47f, -0.65f, 0f, 0.75f)),
                Ultra("Ultra_MountainWrath", "Mountain Wrath", special, RuneBuild.Guardian, stoneRing, new Color(0.9f, 0.6f, 0.35f),
                    "Гора бьёт из-под ног: широкое каменное кольцо глушит и отбрасывает всех вокруг.",
                    One(1.5f, 90f, radius: 5.8f),
                    r => { r.effects.stunSeconds = 0.4f; r.effects.push = 0.8f; Grow(r, StatType.MaxHealth, 100f, 0.007f); },
                    Recipe("Special_StoneRing", 5, "Special_Boulder", 3),
                    Line(-0.75f, -0.6f, -0.25f, 0.6f), Line(-0.25f, 0.6f, 0.1f, -0.1f), Line(0.1f, -0.1f, 0.35f, 0.4f), Line(0.35f, 0.4f, 0.75f, -0.6f)),
                Ultra("Ultra_Judgement", "Judgement", special, RuneBuild.None, lightning, new Color(0.75f, 0.75f, 1f),
                    "Небо карает: молнии взрываются под врагами и замедляют их. Повышает урон всех рун.",
                    One(1.5f, 120f, range: 18f, radius: 1.6f, count: 4),
                    r => { r.effects.slow = 0.3f; r.effects.slowSeconds = 1f; r.passivePerLevel.Add(Pct(StatType.Damage, 0.1f)); },
                    Recipe("Special_StormCall", 5, "Special_StormCloud", 3),
                    Line(-0.75f, 0.35f, 0f, 0.75f), Line(0f, 0.75f, 0.75f, 0.35f), Line(0.75f, 0.35f, -0.75f, 0.35f), Line(0f, 0.35f, -0.3f, -0.15f), Line(-0.3f, -0.15f, 0.3f, -0.15f), Line(0.3f, -0.15f, 0f, -0.75f)),
                Ultra("Ultra_ThousandCuts", "Thousand Cuts", special, RuneBuild.Duelist, whirl, new Color(0.45f, 1f, 0.8f),
                    "Вихрь клинков рубит всех вокруг и добивает раненых. Чем быстрее бег, тем чаще удары.",
                    One(0.7f, 88f, range: 3.4f, count: 1),
                    r => { r.effects.critChance = 0.35f; r.effects.critMultiplier = 2.75f; r.effects.executeBelow = 0.15f; Grow(r, StatType.MoveSpeed, NormalRunSpeed, 0.15f); },
                    Recipe("Special_PhantomSlash", 5, "Special_KillShot", 3),
                    Line(-0.75f, -0.5f, -0.1f, 0.75f), Line(-0.4f, -0.7f, 0.4f, 0.7f), Line(0.1f, -0.75f, 0.75f, 0.5f)),
                Ultra("Ultra_CrimsonHeart", "Crimson Heart", special, RuneBuild.Guardian, p.burst, new Color(1f, 0.15f, 0.3f),
                    "Багровое сердце бьётся, ранит толпу и лечит героя. Сильно повышает HP.",
                    One(1f, 44f, radius: 5f),
                    r =>
                    {
                        r.effects.lifesteal = 0.06f;
                        r.effects.lifestealMaxPerSecond = 0.04f;
                        r.effects.push = 0.5f;
                        Grow(r, StatType.MaxHealth, 100f, 0.01f);
                        r.passivePerLevel.Add(Pct(StatType.MaxHealth, 0.2f));
                    },
                    Recipe("Special_BloodRing", 5, "Special_TitanHeart", 3),
                    Line(0f, 0.3f, -0.35f, 0.7f), Line(-0.35f, 0.7f, -0.7f, 0.3f), Line(-0.7f, 0.3f, 0f, -0.75f), Line(0f, -0.75f, 0.7f, 0.3f), Line(0.7f, 0.3f, 0.35f, 0.7f), Line(0.35f, 0.7f, 0f, 0.3f)),
                Ultra("Ultra_SpiritHost", "Spirit Host", special, RuneBuild.Volley, p.swarm, new Color(0.8f, 0.55f, 1f),
                    "Десять духов разлетаются во все стороны, находят врагов и глушат их.",
                    One(1f, 38f, range: 16f, speed: 13f, count: 10),
                    r => r.effects.stunSeconds = 0.25f,
                    Recipe("Special_WispSwarm", 5, "Special_SpiritGuard", 3),
                    Line(0f, 0.4f, 0.4f, 0f), Line(0.4f, 0f, 0f, -0.4f), Line(0f, -0.4f, -0.4f, 0f), Line(-0.4f, 0f, 0f, 0.4f), Line(0f, 0.4f, 0f, 0.8f), Line(0f, -0.4f, 0f, -0.8f), Line(0.4f, 0f, 0.8f, 0f), Line(-0.4f, 0f, -0.8f, 0f)),
                Ultra("Ultra_GreatPlague", "Great Plague", special, RuneBuild.Field, p.acid, new Color(0.55f, 0.9f, 0.15f),
                    "Чума в колбах: лужи ослабляют врагов и отравляют надолго. Повышает радиус рун и опыт чар.",
                    One(1.8f, 50f, range: 13f, radius: 3f, speed: 14f, count: 3),
                    r =>
                    {
                        r.element = RuneElement.Poison;
                        r.effects.vulnerability = 0.25f;
                        r.effects.vulnerabilitySeconds = 2f;
                        r.effects.burnShare = 0.4f;
                        r.effects.burnSeconds = 3f;
                        r.passivePerLevel.Add(Pct(StatType.AreaRadius, 0.1f));
                        r.passivePerLevel.Add(Pct(StatType.CharmXpGain, 0.1f));
                    },
                    Recipe("Special_AcidFlask", 5, "Special_ToxicMist", 3),
                    Line(0f, 0f, 0f, 0.75f), Line(0f, 0f, -0.65f, -0.4f), Line(0f, 0f, 0.65f, -0.4f), Line(-0.35f, 0.75f, 0.35f, 0.75f), Line(-0.75f, -0.1f, -0.5f, -0.75f), Line(0.75f, -0.1f, 0.5f, -0.75f)),
            };

            var pool = AssetDatabase.LoadAssetAtPath<RunePool>(RunePoolPath);
            foreach (UltraRuneData ultra in ultras)
            {
                if (!pool.ultraRunes.Contains(ultra)) pool.ultraRunes.Add(ultra);
            }
            EditorUtility.SetDirty(pool);
            EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalancePath)); // writes the new altar numbers into the asset

            AddSpecialUltra(HighCharacterPath, "Ultra_StarLances");
            AddSpecialUltra(LowCharacterPath, "Ultra_MountainWrath");
            AddSpecialUltra(CharacterPath, "Ultra_Judgement");
            AddSpecialUltra(WindHeroPath, "Ultra_ThousandCuts");
            AddSpecialUltra(BloodHeroPath, "Ultra_CrimsonHeart");
            AddSpecialUltra(SpiritHeroPath, "Ultra_SpiritHost");
            AddSpecialUltra(AlchemistPath, "Ultra_GreatPlague");
            AssetDatabase.SaveAssets();
        }

        private static void EnsureAltarPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<UltraAltar>(AltarPrefabPath) != null) return;
            var go = new GameObject("UltraAltar"); // draws itself
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 1f;
            go.AddComponent<UltraAltar>();
            SavePrefab(go, AltarPrefabPath);
        }

        private static void AddSpecialUltra(string characterPath, string ultraName)
        {
            var character = AssetDatabase.LoadAssetAtPath<CharacterData>(characterPath);
            var ultra = AssetDatabase.LoadAssetAtPath<UltraRuneData>($"{UltraRunesFolder}/{ultraName}.asset");
            if (character == null || character.specialUltraRunes.Contains(ultra)) return;
            character.specialUltraRunes.Add(ultra);
            EditorUtility.SetDirty(character);
        }

        private static UltraRuneData Ultra(string fileName, string displayName, RuneCategory category, RuneBuild build, RuneBehaviour prefab,
            Color color, string description, RuneLevelStats stats, System.Action<RuneData> extra, List<RuneIngredient> recipe, params Vector4[] symbol) =>
            EnsureAsset<UltraRuneData>($"{UltraRunesFolder}/{fileName}.asset", r =>
            {
                FillSpecial(r, displayName, description, prefab, new[] { stats });
                r.category = category;
                r.build = build;
                r.color = color;
                r.symbol = symbol;
                r.recipe = recipe;
                extra?.Invoke(r);
            });

        /// <summary>The only level of an ultra rune.</summary>
        private static RuneLevelStats One(float cooldown, float damage, float range = 0f, float radius = 0f, float speed = 0f, int count = 0,
            float seconds = 0f, float push = 0f) =>
            new RuneLevelStats
            {
                cooldown = cooldown, damage = damage, range = range, radius = radius, projectileSpeed = speed,
                projectileCount = count, effectSeconds = seconds, pushSpeed = push,
            };

        private static List<RuneIngredient> Recipe(string first, int firstLevel, string second, int secondLevel, string third = null, int thirdLevel = 0)
        {
            var recipe = new List<RuneIngredient> { Ingredient(first, firstLevel), Ingredient(second, secondLevel) };
            if (third != null) recipe.Add(Ingredient(third, thirdLevel));
            return recipe;
        }

        private static RuneIngredient Ingredient(string fileName, int level) =>
            new RuneIngredient(AssetDatabase.LoadAssetAtPath<RuneData>($"{RunesDataFolder}/{fileName}.asset"), level);

        private static FloorData Floor(string path) => AssetDatabase.LoadAssetAtPath<FloorData>(path);

        // ---------- Check ----------

        /// <summary>
        /// Prints every ultra rune next to the runes it replaces (damage per second), mistakes in the recipes and symbols that
        /// look alike or are hard to draw. Changes nothing.
        /// </summary>
        [MenuItem("RunicRealm/Check Ultra Runes")]
        public static void CheckUltraRunes()
        {
            var pool = AssetDatabase.LoadAssetAtPath<RunePool>(RunePoolPath);
            var balance = AssetDatabase.LoadAssetAtPath<BalanceConfig>(BalancePath);
            var random = new System.Random(12345);
            var text = new StringBuilder();
            int problems = 0;
            foreach (UltraRuneData ultra in pool.ultraRunes)
            {
                Vector2 before = Vector2.zero;
                var notes = new List<string>();
                if (ultra.recipe.Count < 2 || ultra.recipe.Count > 3) notes.Add($"{ultra.recipe.Count} runes in the recipe");
                foreach (RuneIngredient i in ultra.recipe)
                {
                    if (i.rune == null || !pool.runes.Contains(i.rune)) notes.Add("a rune of the recipe is missing in the pool");
                    else if (i.level < 1 || i.level > i.rune.MaxLevel) notes.Add($"{i.rune.displayName} cannot have level {i.level}");
                    else if (!(i.rune.behaviourPrefab is ShieldRune)) before += DamagePerSecond(i.rune, i.level);
                }

                string numbers = "shield, not compared";
                if (!(ultra.behaviourPrefab is ShieldRune) && before.x > 0f && before.y > 0f)
                {
                    Vector2 after = DamagePerSecond(ultra, 1);
                    float crowd = after.y / before.y, one = after.x / before.x;
                    if (crowd < UltraCrowdRatio.x || crowd > UltraCrowdRatio.y) notes.Add("strength against a crowd");
                    if (one < UltraOneMobRatio) notes.Add("too weak against one mob");
                    numbers = $"one mob {before.x:0} → {after.x:0} (×{one:0.00}), crowd {before.y:0} → {after.y:0} (×{crowd:0.00})";
                }

                float closest = float.PositiveInfinity;
                string closestName = "";
                foreach (UltraRuneData other in pool.ultraRunes)
                {
                    if (other == ultra) continue;
                    float distance = RuneSymbolMatcher.Distance(Strokes(ultra), other.symbol);
                    if (distance >= closest) continue;
                    closest = distance;
                    closestName = other.displayName;
                }
                if (closest < balance.runeDrawMaxDistance) notes.Add($"looks like {closestName}");

                const int tries = 20;
                int accepted = 0;
                var offered = new List<RuneData> { ultra };
                for (int i = 0; i < tries; i++)
                    if (RuneSymbolMatcher.Recognize(HandDrawing(ultra.symbol, random), offered, balance, out _) == 0) accepted++;
                if (accepted < tries * 0.9f) notes.Add("hard to draw");

                problems += notes.Count;
                text.AppendLine($"  {ultra.displayName} = {RuneTexts.Recipe(ultra)}: {numbers}; closest symbol {closestName} {closest:0.000}, drawing accepted {100f * accepted / tries:0}%"
                    + (notes.Count > 0 ? $"  <-- {string.Join(", ", notes)}" : ""));
            }
            string report = $"[UltraRunes] {pool.ultraRunes.Count} ultra runes, problems: {problems}\n{text}";
            if (problems == 0) Debug.Log(report);
            else Debug.LogWarning(report);
        }
    }
}
