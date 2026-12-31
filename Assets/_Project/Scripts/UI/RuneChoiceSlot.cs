using System;
using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// One card of the rune or charm choice: a badge with the sign, name, what changes, description and a button.
    /// The card in the scene only has a background and three texts; the rest of the look is added here.
    /// </summary>
    public class RuneChoiceSlot : MonoBehaviour
    {
        private const float AppearSeconds = 0.28f, AppearDelay = 0.07f, AppearShift = 70f;

        [SerializeField] private Button button;
        [SerializeField] private Text nameText;
        [SerializeField] private Text levelText;
        [SerializeField] private Text descriptionText;

        private Image back, outline;
        private RectTransform badgePlace, pips;
        private CanvasGroup group;
        private Vector2 home;
        private float appearTime;

        /// <param name="index">Position of the card (0-based), reported back on click.</param>
        /// <param name="currentLevel">Level the character has now; 0 = the rune is new.</param>
        public void Setup(int index, RuneData rune, int currentLevel, Action<int> onPick)
        {
            string subtitle = currentLevel <= 0 ? Loc.T("New rune", "Новая руна") : Loc.T($"Level {currentLevel} → {currentLevel + 1}", $"Уровень {currentLevel} → {currentLevel + 1}");
            string numbers = RuneTexts.Stats(rune, rune.GetLevel(currentLevel + 1));
            string description = $"{rune.Summary}\n<size=12>\n</size><size=21><color={UiKit.Hex(Color.Lerp(UiKit.PaperInk, UiKit.Paper, 0.25f))}>{numbers}</color></size>";
            Setup(index, rune.Title, subtitle, description, UiKit.Glyph(rune), rune.color, onPick);

            for (int i = 0; i < rune.MaxLevel; i++)
            {
                // Owned levels are filled, the one that is being offered is white
                Color color = i < currentLevel ? UiKit.Soft(rune.color) : i == currentLevel ? UiKit.TextMain : UiKit.PipEmpty;
                Image pip = UiKit.Image("Pip", pips, null, color);
                UiKit.Place(pip, UiKit.Center, (i - (rune.MaxLevel - 1) / 2f) * 30f, 0f, 14f, 14f);
            }
        }

        /// <summary>Generic card (also used for charms).</summary>
        public void Setup(int index, string title, string subtitle, string description, Sprite glyph, Color color, Action<int> onPick)
        {
            if (back == null) Build();

            nameText.text = title;
            nameText.color = UiKit.PaperInk;
            levelText.text = subtitle;
            levelText.color = Color.Lerp(color, UiKit.PaperInk, 0.55f);
            descriptionText.text = description;
            descriptionText.color = UiKit.PaperInk;
            back.color = UiKit.Paper;
            outline.color = UiKit.Accent;
            UiKit.Clear(badgePlace);
            UiKit.Stretch(UiKit.Medallion("Badge", badgePlace, glyph, color, badgePlace.sizeDelta.x));
            UiKit.Clear(pips);
            Text key = UiKit.Label("Key", badgePlace, (index + 1).ToString(), 26, UiKit.PaperInk);
            UiKit.Place(key, UiKit.Center, -200f, 84f, 40f, 40f);

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onPick(index));
            gameObject.SetActive(true);

            appearTime = -index * AppearDelay;
            Animate();
        }

        private void Build()
        {
            home = ((RectTransform)transform).anchoredPosition;
            back = GetComponent<Image>();
            back.sprite = UiKit.Box;
            back.type = Image.Type.Sliced;
            outline = UiKit.Stretch(UiKit.Image("Outline", transform, UiKit.BoxOutline, Color.white));
            group = gameObject.AddComponent<CanvasGroup>();
            gameObject.AddComponent<UiHoverScale>();

            badgePlace = UiKit.Place(UiKit.Group("Badge Place", transform), UiKit.Top, 0f, -46f, 160f, 160f);
            pips = UiKit.Place(UiKit.Group("Levels", transform), UiKit.Top, 0f, -330f, 200f, 20f);
            PlaceText(nameText, 226f, 56f, 42, UiKit.TextMain, bold: true);
            PlaceText(levelText, 284f, 40f, 28, UiKit.Accent, bold: false);
            PlaceText(descriptionText, 360f, 225f, 25, UiKit.TextMain, bold: false);
        }

        private static void PlaceText(Text text, float top, float height, int size, Color color, bool bold)
        {
            text.rectTransform.anchoredPosition = new Vector2(0f, -top);
            text.rectTransform.sizeDelta = new Vector2(-50f, height);
            text.fontSize = size;
            text.font = bold ? UiKit.BoldFont : UiKit.Font;
            text.color = color;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = 0.8f; // the font has tall lines
            text.raycastTarget = false;
        }

        // The cards slide in one after another; the game is paused here, so the time is unscaled
        private void Update()
        {
            if (back == null || appearTime >= AppearSeconds) return;
            appearTime += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Animate();
        }

        private void Animate()
        {
            float left = 1f - Mathf.Clamp01(appearTime / AppearSeconds);
            group.alpha = 1f - left * left;
            ((RectTransform)transform).anchoredPosition = home - new Vector2(0f, AppearShift * left * left * left);
        }
    }
}
