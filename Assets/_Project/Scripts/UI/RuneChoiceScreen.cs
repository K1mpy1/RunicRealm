using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Rune table, shown when a wave reward is picked up. In the center is a stone; around it are the
    /// offered runes (new ones and level-ups, rolled by RunePool). The player carves the symbol of one of
    /// them on the stone with the mouse and presses "Carve" (or Enter). The drawing is compared only
    /// with the offered runes (RuneSymbolMatcher); the closest one is taken if it is close enough
    /// (BalanceConfig.runeDrawMaxDistance). Otherwise the rune fails: nothing is given, but charm XP is
    /// boosted for a while. The altar of ultra runes uses the same stone (OpenAltar): one try, no bonus for a failure,
    /// and it can be left without drawing. Pauses the whole game (Time.timeScale = 0) while open; builds its UI in code.
    /// </summary>
    public class RuneChoiceScreen : MonoBehaviour
    {
        /// <summary>The one screen of the scene; the reward pickup finds it here (prefabs can't reference scene objects).</summary>
        public static RuneChoiceScreen Instance { get; private set; }

        private const int MaxOptions = 3;
        private const float SuccessSeconds = 0.8f; // how long the result stays before the screen closes
        private const float FailSeconds = 1.8f;
        private static readonly Color FailColor = UiKit.Bad;
        private static readonly Color InkColor = new Color(1f, 0.62f, 1f); // glowing pink, like magic itself

        [Tooltip("Rules and list of runes that can be offered")]
        [SerializeField] private RunePool pool;

        [Tooltip("The level's shared runes; the character they are on decides the floor and character of the pool")]
        [SerializeField] private RuneSystem runes;

        [Tooltip("Recognition strictness and the reward for a failed drawing")]
        [SerializeField] private BalanceConfig balance;

        [Tooltip("Full-screen panel that is hidden until a reward is picked up; its content is built in code")]
        [SerializeField] private GameObject panel;

        private class Card
        {
            public RectTransform root;
            public Image back, outline;
            public RectTransform badge, pips;
            public Text name, level, description;
        }

        private readonly List<RuneData> offered = new List<RuneData>();
        private readonly Card[] cards = new Card[MaxOptions];
        private CharmExperience charmExperience;
        private RuneDrawPad pad;
        private Button clearButton, carveButton, leaveButton;
        private Text message;
        private bool isOpen;
        private float closeIn = -1f; // unscaled seconds until the shown result closes the screen
        private RuneData chosen;
        private System.Action<UltraRuneData> onAltar; // set while the screen is open for the altar
        private float altarRespawn;

        private void Awake()
        {
            Instance = this;
            charmExperience = FindAnyObjectByType<CharmExperience>();
            if (panel != null)
            {
                Build();
                panel.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (isOpen) Time.timeScale = 1f;
        }

        /// <summary>Rolls the options and pauses the game. Returns false if there is nothing to offer.</summary>
        public bool Open()
        {
            if (!CanOpen() || pool == null || runes == null || runes.ActiveCharacter == null) return false;

            // The pool depends on the floor the character stands on and on the character himself
            PlayerController carrier = runes.ActiveCharacter;
            Floor floor = carrier.GetComponentInParent<Floor>();
            offered.Clear();
            offered.AddRange(pool.Roll(runes, floor != null ? floor.Data : null, carrier.Data));
            if (offered.Count > MaxOptions) offered.RemoveRange(MaxOptions, offered.Count - MaxOptions);

            if (offered.Count == 0)
            {
                Debug.Log("[RuneChoiceScreen] Nothing to offer: every rune of the pool is at max level");
                return false;
            }
            onAltar = null;
            Show();
            return true;
        }

        /// <summary>The altar: draw one of the ultra runes whose recipes are complete.</summary>
        /// <param name="respawnSeconds">Shown after a failure: when the next altar appears.</param>
        /// <param name="onDrawn">Gets the drawn ultra rune, or null after a failure; not called if the player leaves.</param>
        public bool OpenAltar(IReadOnlyList<UltraRuneData> ready, float respawnSeconds, System.Action<UltraRuneData> onDrawn)
        {
            if (!CanOpen() || ready.Count == 0) return false;

            offered.Clear();
            offered.AddRange(ready);
            while (offered.Count > MaxOptions) offered.RemoveAt(Random.Range(0, offered.Count)); // the next visit may show the others
            onAltar = onDrawn;
            altarRespawn = respawnSeconds;
            Show();
            return true;
        }

        // timeScale 0: another screen is open or the level ended in this very frame; closing this one would unpause the game
        private bool CanOpen() => !isOpen && panel != null && Time.timeScale > 0f;

        private void Show()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].root.gameObject.SetActive(i < offered.Count);
                if (i >= offered.Count) continue;
                if (offered[i] is UltraRuneData ultra) Fill(cards[i], ultra);
                else Fill(cards[i], offered[i], runes.GetLevel(offered[i]));
            }
            leaveButton.gameObject.SetActive(onAltar != null);

            pad.Clear();
            pad.Locked = false;
            pad.SetInkColor(InkColor);
            chosen = null;
            closeIn = -1f;
            ShowHint();

            isOpen = true;
            Time.timeScale = 0f; // mobs, projectiles and timers stand still; UI keeps working
            panel.SetActive(true);
        }

        private void Update()
        {
            if (!isOpen) return;

            if (closeIn >= 0f)
            {
                closeIn -= Time.unscaledDeltaTime;
                if (closeIn < 0f) Close();
                return;
            }

            if (Keyboard.current == null) return;
            if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame) Carve();
            else if (Keyboard.current.backspaceKey.wasPressedThisFrame || Keyboard.current.deleteKey.wasPressedThisFrame) pad.Clear();
        }

        /// <summary>Checks the drawing against the offered runes and shows the result.</summary>
        private void Carve()
        {
            if (!isOpen || closeIn >= 0f || pad.Strokes.Count == 0) return;

            float minLength = balance != null ? balance.runeDrawMinLength : 120f;
            if (RuneSymbolMatcher.Length(pad.Strokes) < minLength)
            {
                message.text = Loc.T("The drawing is too small: draw the rune bigger", "Слишком маленький рисунок: начерти руну крупнее");
                message.color = UiKit.TextMuted;
                return;
            }

            // Only the offered runes take part: the closest one wins if it is close enough
            if (balance == null) balance = ScriptableObject.CreateInstance<BalanceConfig>(); // default limits
            int best = RuneSymbolMatcher.Recognize(pad.Strokes, offered, balance, out string details);
            Debug.Log($"[RuneChoiceScreen] Drawing vs offered runes:{details}");

            pad.Locked = true;
            SetButtons(false);
            if (best >= 0)
            {
                chosen = offered[best];
                pad.SetInkColor(Color.Lerp(chosen.color, Color.white, 0.25f));
                for (int i = 0; i < offered.Count; i++) Highlight(cards[i], i == best);
                message.text = Loc.T($"Rune carved: {chosen.Title}", $"Руна начерчена: {chosen.Title}");
                message.color = Color.Lerp(chosen.color, Color.white, 0.3f);
                closeIn = SuccessSeconds;
            }
            else if (onAltar != null)
            {
                pad.SetInkColor(FailColor);
                message.text = Loc.T($"The altar broke\n<size=24>A new one appears in {altarRespawn:0} s, you keep your runes</size>", $"Алтарь сломался\n<size=24>Новый появится через {altarRespawn:0} с, руны остались у тебя</size>");
                message.color = FailColor;
                closeIn = FailSeconds;
            }
            else
            {
                float bonus = balance != null ? balance.failedDrawXpBonus : 0.5f;
                float seconds = balance != null ? balance.failedDrawXpSeconds : 15f;
                if (charmExperience != null) charmExperience.Boost(bonus, seconds);
                pad.SetInkColor(FailColor);
                message.text = Loc.T($"The rune failed\n<size=24>+{bonus * 100f:0}% charm XP for {seconds:0} s</size>", $"Руна не удалась\n<size=24>+{bonus * 100f:0}% к опыту чар на {seconds:0} с</size>");
                message.color = FailColor;
                closeIn = FailSeconds;
            }
        }

        private void Close()
        {
            System.Action<UltraRuneData> altar = onAltar;
            RuneData drawn = chosen;
            Hide();

            if (altar != null) altar(drawn as UltraRuneData);
            else if (drawn != null)
            {
                runes.AddOrLevelUp(drawn);
                Debug.Log($"[RuneChoiceScreen] Chosen: {drawn.Title} → level {runes.GetLevel(drawn)}");
            }
            else Debug.Log("[RuneChoiceScreen] The rune failed: charm XP boosted");
        }

        /// <summary>Leaves the altar without drawing: nothing is spent, it stays where it is.</summary>
        private void Leave()
        {
            if (isOpen && onAltar != null && closeIn < 0f) Hide();
        }

        private void Hide()
        {
            onAltar = null;
            chosen = null;
            closeIn = -1f;
            isOpen = false;
            panel.SetActive(false);
            Time.timeScale = 1f;
        }

        private void ShowHint()
        {
            message.text = onAltar != null
                ? Loc.T("Draw the symbol of an ultra rune: you have one try\n<size=24>The runes of the recipe will merge into it and disappear</size>", "Начерти символ ультраруны: попытка одна\n<size=24>Руны из рецепта сольются в неё и исчезнут</size>")
                : offered.Count > 1
                ? Loc.T("Draw one of the runes on the stone and press Carve", "Начерти на камне одну из рун и нажми «Начертить»")
                : Loc.T("Draw the rune on the stone and press Carve", "Начерти руну на камне и нажми «Начертить»");
            message.color = UiKit.TextMuted;
            SetButtons(true);
            foreach (Card card in cards) Highlight(card, false);
        }

        private void SetButtons(bool on) => clearButton.interactable = carveButton.interactable = leaveButton.interactable = on;

        // ---------- UI ----------

        // Canvas 1920×1080: the stone in the center, one card above it, two at its sides, buttons below
        // (the top card stays below the wave title of the HUD)
        private static readonly Vector2[] CardPlaces = { new Vector2(0f, 290f), new Vector2(-615f, -150f), new Vector2(615f, -150f) };
        private static readonly Vector2 CardSize = new Vector2(530f, 270f);
        private const float StoneSize = 440f;
        private const float StoneY = -85f;

        private void Build()
        {
            Transform root = panel.transform;
            UiKit.Clear(root); // the scene may still hold the old cards of the click-to-choose screen
            if (panel.TryGetComponent(out Image dim)) dim.color = UiKit.Dim;

            // The stone: chipped edges, a flat faceted face and a faint line carved around the place for drawing
            RectTransform table = UiKit.Place(UiKit.Group("Rune Table", root), UiKit.Center, 0f, StoneY, StoneSize, StoneSize);
            UiKit.Stretch(UiKit.Image("Glow", table, UiKit.Glow, VfxSprites.WithAlpha(UiKit.Gem, 0.4f)), -StoneSize * 0.25f);
            UiKit.Stretch(UiKit.Image("Stone", table, UiKit.Stone, new Color(0.24f, 0.19f, 0.34f)));
            UiKit.Stretch(UiKit.Image("Inner Rim", table, UiKit.OctagonOutline, new Color(0f, 0f, 0f, 0.35f)), StoneSize * 0.07f);
            Image surface = UiKit.Stretch(UiKit.Image("Surface", table, null, Color.clear, raycast: true), StoneSize * 0.1f);
            pad = surface.gameObject.AddComponent<RuneDrawPad>();
            pad.Changed += () =>
            {
                if (isOpen && closeIn < 0f && message.color != UiKit.TextMuted) ShowHint();
            };

            for (int i = 0; i < cards.Length; i++) cards[i] = BuildCard(root, i);

            clearButton = UiKit.Place(UiKit.Button("Clear Button", root, Loc.T("Clear", "Стереть"), 26, UiKit.PanelLight, () => pad.Clear()),
                UiKit.Center, -125f, StoneY - StoneSize / 2f - 55f, 220f, 62f);
            carveButton = UiKit.Place(UiKit.Button("Carve Button", root, Loc.T("Carve", "Начертить"), 26, UiKit.Primary, Carve),
                UiKit.Center, 125f, StoneY - StoneSize / 2f - 55f, 220f, 62f);
            leaveButton = UiKit.Place(UiKit.Button("Leave Button", root, Loc.T("Leave", "Уйти"), 26, UiKit.PanelLight, Leave),
                UiKit.Center, 375f, StoneY - StoneSize / 2f - 55f, 220f, 62f);
            message = UiKit.Place(UiKit.Label("Message", root, "", 28, UiKit.TextMuted, TextAnchor.UpperCenter, bold: true),
                UiKit.Center, 0f, StoneY - StoneSize / 2f - 150f, 1100f, 90f);
        }

        private static Card BuildCard(Transform parent, int index)
        {
            var card = new Card();
            card.back = UiKit.PanelBox($"Rune Card {index + 1}", parent, UiKit.Panel, Color.white);
            card.root = UiKit.Place(card.back.rectTransform, UiKit.Center, CardPlaces[index].x, CardPlaces[index].y, CardSize.x, CardSize.y);
            card.outline = card.root.Find("Outline").GetComponent<Image>();

            card.badge = UiKit.Place(UiKit.Group("Badge Place", card.root), UiKit.TopLeft, 22f, -22f, 104f, 104f);
            card.name = UiKit.Place(UiKit.Label("Name", card.root, "", 32, UiKit.TextMain, TextAnchor.MiddleLeft, bold: true),
                UiKit.TopLeft, 146f, -20f, CardSize.x - 166f, 44f);
            card.level = UiKit.Place(UiKit.Label("Level", card.root, "", 22, UiKit.Accent, TextAnchor.MiddleLeft),
                UiKit.TopLeft, 146f, -64f, CardSize.x - 166f, 32f);
            card.pips = UiKit.Place(UiKit.Group("Levels", card.root), UiKit.TopLeft, 146f, -104f, 160f, 14f);
            card.description = UiKit.Place(UiKit.Label("Description", card.root, "", 20, UiKit.TextMain, TextAnchor.UpperLeft),
                UiKit.TopLeft, 22f, -142f, CardSize.x - 44f, CardSize.y - 156f);
            card.description.lineSpacing = 0.85f;
            return card;
        }

        private static void Fill(Card card, RuneData rune, int currentLevel)
        {
            string level = currentLevel <= 0 ? Loc.T("New rune", "Новая руна") : Loc.T($"Level {currentLevel} → {currentLevel + 1}", $"Уровень {currentLevel} → {currentLevel + 1}");
            Fill(card, rune, level, rune.GetLevel(currentLevel + 1));
            for (int i = 0; i < rune.MaxLevel; i++)
            {
                // Owned levels are filled, the one that is being offered is white
                Color pip = i < currentLevel ? UiKit.Soft(rune.color) : i == currentLevel ? UiKit.TextMain : UiKit.PipEmpty;
                UiKit.Place(UiKit.Image("Pip", card.pips, null, pip), UiKit.Left, i * 24f, 0f, 12f, 12f);
            }
        }

        /// <summary>An ultra rune shows the runes it is made of instead of the levels.</summary>
        private static void Fill(Card card, UltraRuneData ultra)
        {
            const float size = 34f, step = 44f;
            Fill(card, ultra, Loc.T("Ultra Rune", "Ультраруна"), ultra.GetLevel(1));
            for (int i = 0; i < ultra.recipe.Count; i++)
            {
                RuneData rune = ultra.recipe[i].rune;
                UiKit.Place(UiKit.Medallion(rune.name, card.pips, UiKit.Glyph(rune), rune.color, size), UiKit.Left, i * step, 0f, size, size);
            }
            UiKit.Place(UiKit.Label("Cost", card.pips, Loc.T("will disappear", "исчезнут"), 18, UiKit.TextMuted, TextAnchor.MiddleLeft),
                UiKit.Left, ultra.recipe.Count * step + 4f, 0f, 160f, 24f);
        }

        /// <summary>What all cards have; card.pips is left empty.</summary>
        private static void Fill(Card card, RuneData rune, string level, RuneLevelStats stats)
        {
            Color color = UiKit.Soft(rune.color);
            card.back.color = Color.Lerp(UiKit.Panel, color, 0.1f);
            card.name.text = rune.Title;
            card.level.text = $"{level} · {RuneTexts.Of(rune.build)}";
            card.level.color = Color.Lerp(color, Color.white, 0.2f);
            string numbers = RuneTexts.Stats(rune, stats);
            card.description.text = $"{rune.Summary}\n<size=18><color={UiKit.Hex(UiKit.TextMuted)}>{numbers}</color></size>";

            UiKit.Clear(card.badge);
            UiKit.Stretch(UiKit.Medallion("Badge", card.badge, UiKit.Glyph(rune), rune.color, card.badge.sizeDelta.x));
            UiKit.Clear(card.pips);
            card.outline.color = Color.Lerp(UiKit.Outline, color, 0.35f);
            card.outline.rectTransform.localScale = Vector3.one;
        }

        /// <summary>The recognized rune's card lights up; the others fade.</summary>
        private void Highlight(Card card, bool on)
        {
            if (card.root == null) return;
            bool anyChosen = chosen != null;
            var group = card.root.GetComponent<CanvasGroup>();
            if (group == null) group = card.root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = anyChosen && !on ? 0.35f : 1f;
            card.root.localScale = on ? Vector3.one * 1.06f : Vector3.one;
        }
    }
}
