using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Rune table, shown when a wave reward is picked up. In the center is a stone; around it are the
    /// offered runes (new ones and level-ups, rolled by RunePool). The player carves the symbol of one of
    /// them on the stone with the mouse and presses "Начертить" (or Enter). The drawing is compared only
    /// with the offered runes (RuneSymbolMatcher); the closest one is taken if it is close enough
    /// (BalanceConfig.runeDrawMaxDistance). Otherwise the rune fails: nothing is given, but charm XP is
    /// boosted for a while. Pauses the whole game (Time.timeScale = 0) while open; builds its UI in code.
    /// </summary>
    public class RuneChoiceScreen : MonoBehaviour
    {
        /// <summary>The one screen of the scene; the reward pickup finds it here (prefabs can't reference scene objects).</summary>
        public static RuneChoiceScreen Instance { get; private set; }

        private const int MaxOptions = 3;
        private const float SuccessSeconds = 0.8f; // how long the result stays before the screen closes
        private const float FailSeconds = 1.8f;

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
        private Button clearButton, carveButton;
        private Text message;
        private bool isOpen;
        private float closeIn = -1f; // unscaled seconds until the shown result closes the screen
        private RuneData chosen;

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
            if (isOpen || pool == null || runes == null || runes.ActiveCharacter == null || panel == null) return false;
            // The level ended in this very frame: closing this screen would unpause the finished game
            if (Time.timeScale <= 0f) return false;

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

            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].root.gameObject.SetActive(i < offered.Count);
                if (i < offered.Count) Fill(cards[i], offered[i], runes.GetLevel(offered[i]));
            }

            pad.Clear();
            pad.Locked = false;
            pad.SetInkColor(UiKit.Accent);
            chosen = null;
            closeIn = -1f;
            ShowHint();

            isOpen = true;
            Time.timeScale = 0f; // mobs, projectiles and timers stand still; UI keeps working
            panel.SetActive(true);
            return true;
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
                message.text = "Слишком маленький рисунок: начерти руну крупнее";
                message.color = UiKit.TextMuted;
                return;
            }

            // Only the offered runes take part: the closest one wins if it is close enough
            float maxDistance = balance != null ? balance.runeDrawMaxDistance : 0.15f;
            float minMargin = balance != null ? balance.runeDrawMinMargin : 0.02f;
            int best = -1;
            float bestDistance = float.PositiveInfinity, secondDistance = float.PositiveInfinity;
            var log = new StringBuilder("[RuneChoiceScreen] Drawing vs offered runes:");
            for (int i = 0; i < offered.Count; i++)
            {
                float distance = RuneSymbolMatcher.Distance(pad.Strokes, offered[i].symbol);
                log.Append($" {offered[i].displayName} {distance:0.000};");
                if (distance < bestDistance)
                {
                    secondDistance = bestDistance;
                    bestDistance = distance;
                    best = i;
                }
                else if (distance < secondDistance) secondDistance = distance;
            }
            log.Append($" limit {maxDistance:0.000}, margin {minMargin:0.000}");
            Debug.Log(log.ToString());

            pad.Locked = true;
            SetButtons(false);
            if (best >= 0 && bestDistance <= maxDistance && secondDistance - bestDistance >= minMargin)
            {
                chosen = offered[best];
                pad.SetInkColor(Color.Lerp(chosen.color, Color.white, 0.25f));
                for (int i = 0; i < offered.Count; i++) Highlight(cards[i], i == best);
                message.text = $"Руна начерчена: {chosen.displayName}";
                message.color = Color.Lerp(chosen.color, Color.white, 0.3f);
                closeIn = SuccessSeconds;
            }
            else
            {
                float bonus = balance != null ? balance.failedDrawXpBonus : 0.5f;
                float seconds = balance != null ? balance.failedDrawXpSeconds : 15f;
                if (charmExperience != null) charmExperience.Boost(bonus, seconds);
                pad.SetInkColor(new Color(1f, 0.35f, 0.32f));
                message.text = $"Руна не удалась\n<size=24>+{bonus * 100f:0}% к опыту чар на {seconds:0} с</size>";
                message.color = new Color(1f, 0.45f, 0.4f);
                closeIn = FailSeconds;
            }
        }

        private void Close()
        {
            if (chosen != null)
            {
                runes.AddOrLevelUp(chosen);
                Debug.Log($"[RuneChoiceScreen] Chosen: {chosen.displayName} → level {runes.GetLevel(chosen)}");
            }
            else Debug.Log("[RuneChoiceScreen] The rune failed: charm XP boosted");

            chosen = null;
            closeIn = -1f;
            isOpen = false;
            panel.SetActive(false);
            Time.timeScale = 1f;
        }

        private void ShowHint()
        {
            message.text = offered.Count > 1
                ? "Начерти на камне одну из рун и нажми «Начертить»"
                : "Начерти руну на камне и нажми «Начертить»";
            message.color = UiKit.TextMuted;
            SetButtons(true);
            foreach (Card card in cards) Highlight(card, false);
        }

        private void SetButtons(bool on) => clearButton.interactable = carveButton.interactable = on;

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
            if (panel.TryGetComponent(out Image dim)) dim.color = new Color(0.02f, 0.02f, 0.05f, 0.82f);

            // The stone: a dark octagon with a carved rim and a faint inner line
            RectTransform table = UiKit.Place(UiKit.Group("Rune Table", root), UiKit.Center, 0f, StoneY, StoneSize, StoneSize);
            UiKit.Stretch(UiKit.Image("Glow", table, UiKit.Glow, new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, 0.18f)), -StoneSize * 0.25f);
            UiKit.Stretch(UiKit.Image("Stone", table, UiKit.Octagon, new Color(0.2f, 0.2f, 0.26f)));
            UiKit.Stretch(UiKit.Image("Rim", table, UiKit.OctagonOutline, new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, 0.8f)));
            UiKit.Stretch(UiKit.Image("Inner Rim", table, UiKit.OctagonOutline, new Color(1f, 1f, 1f, 0.08f)), StoneSize * 0.08f);
            Image surface = UiKit.Stretch(UiKit.Image("Surface", table, null, Color.clear, raycast: true), StoneSize * 0.1f);
            pad = surface.gameObject.AddComponent<RuneDrawPad>();
            pad.Changed += () =>
            {
                if (isOpen && closeIn < 0f && message.color != UiKit.TextMuted) ShowHint();
            };

            for (int i = 0; i < cards.Length; i++) cards[i] = BuildCard(root, i);

            clearButton = UiKit.Place(UiKit.Button("Clear Button", root, "Стереть", 26, UiKit.PanelLight, () => pad.Clear()),
                UiKit.Center, -125f, StoneY - StoneSize / 2f - 55f, 220f, 62f);
            carveButton = UiKit.Place(UiKit.Button("Carve Button", root, "Начертить", 26, new Color(0.33f, 0.24f, 0.55f), Carve),
                UiKit.Center, 125f, StoneY - StoneSize / 2f - 55f, 220f, 62f);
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
            Color color = rune.color;
            card.back.color = Color.Lerp(UiKit.Panel, color, 0.1f);
            card.name.text = rune.displayName;
            card.level.text = currentLevel <= 0 ? "Новая руна" : $"Уровень {currentLevel} → {currentLevel + 1}";
            card.level.color = Color.Lerp(color, Color.white, 0.35f);
            string numbers = RuneTexts.Stats(rune, rune.GetLevel(currentLevel + 1));
            card.description.text = $"{rune.description}\n<size=18><color={UiKit.Hex(UiKit.TextMuted)}>{numbers}</color></size>";

            UiKit.Clear(card.badge);
            UiKit.Stretch(UiKit.Medallion("Badge", card.badge, UiKit.Glyph(rune), color, card.badge.sizeDelta.x));
            UiKit.Clear(card.pips);
            for (int i = 0; i < rune.MaxLevel; i++)
            {
                // Owned levels are filled, the one that is being offered is white
                Color pip = i < currentLevel ? color : i == currentLevel ? Color.white : UiKit.Outline;
                UiKit.Place(UiKit.Image("Pip", card.pips, null, pip), UiKit.Left, i * 24f, 0f, 12f, 12f);
            }
            card.outline.color = VfxSprites.WithAlpha(color, 0.75f);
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
            Color rim = card.outline.color;
            card.outline.color = new Color(rim.r, rim.g, rim.b, on ? 1f : 0.75f);
        }
    }
}
