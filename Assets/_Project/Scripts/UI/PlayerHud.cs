using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Top left corner: portrait in a gold frame, name and HP of the character on the floor being shown (during the mirror preview
    /// that is the target floor's character). A gold rim of the portrait = the class buff works on this floor.
    /// Under it is the talent (TalentHud).
    /// Along the bottom edge of the screen: a thin charm XP bar, gold while the bonus XP lasts.
    /// Builds its UI in code; put it on the HUD canvas.
    /// </summary>
    public class PlayerHud : MonoBehaviour
    {
        [SerializeField] private FloorManager floorManager;
        [SerializeField] private CharmExperience charmExperience;

        [Header("Look")]
        [SerializeField] private Color healthColor = new Color(0.93f, 0.33f, 0.36f);
        [SerializeField] private Color xpColor = new Color(0.45f, 0.95f, 0.65f);

        [Tooltip("Below this part of HP the bar pulses")]
        [Range(0f, 1f)] [SerializeField] private float lowHealth = 0.3f;

        private const float PortraitSize = 92f, BarWidth = 290f, BarHeight = 24f, XpHeight = 10f;
        private const float TrailSpeed = 0.6f, XpSpeed = 10f;

        private Image portrait, rim, glyph, healthFill, healthTrail, xpFill;
        private Text nameText, healthText;

        private Health player;
        private float trail, shownXp;
        private int shownHealth = -1;

        private void Awake()
        {
            HudRoot.RemoveOld(transform, "HP Text", "Charm XP Bar");
            RectTransform root = HudRoot.Get(transform);

            RectTransform box = UiKit.Place(UiKit.Group("Character", root), UiKit.TopLeft, 30f, -28f, 460f, PortraitSize);
            const float left = PortraitSize - 6f; // the bar comes out from under the portrait

            Image bar = HudRoot.Bar("HP Bar", box, UiKit.Soft(healthColor), out healthFill);
            UiKit.Place(bar, UiKit.TopLeft, left, -46f, BarWidth, BarHeight);
            // The pale trail shows how much the last hits took; it lies under the fill
            healthTrail = UiKit.Stretch(UiKit.Image("Trail", bar.transform, null, new Color(1f, 0.85f, 0.75f, 0.7f)));
            healthTrail.transform.SetSiblingIndex(healthFill.transform.GetSiblingIndex());
            healthText = UiKit.Stretch(HudRoot.Label("HP", bar.transform, 20, UiKit.TextMain, TextAnchor.MiddleCenter, bold: true));
            // Gold lines above and below the bar and a gem at its end
            UiKit.Place(UiKit.Image("Line Top", box, null, UiKit.Outline), UiKit.TopLeft, left, -43f, BarWidth + 4f, 2f);
            UiKit.Place(UiKit.Image("Line Bottom", box, null, UiKit.Outline), UiKit.TopLeft, left, -71f, BarWidth + 4f, 2f);
            UiKit.Place(UiKit.Image("Gem", box, UiKit.GemShape, UiKit.Gem), UiKit.TopLeft, left + BarWidth - 14f, -42f, 32f, 32f);

            portrait = UiKit.Place(UiKit.Image("Portrait", box, UiKit.Octagon, Color.white), UiKit.TopLeft, 0f, 0f, PortraitSize, PortraitSize);
            rim = UiKit.Stretch(UiKit.Image("Rim", portrait.transform, UiKit.OctagonOutline, UiKit.Outline), -5f);
            glyph = UiKit.Place(UiKit.Image("Glyph", portrait.transform, null, UiKit.GlyphDark), UiKit.Center, 0f, 0f, 52f, 52f);

            nameText = HudRoot.Label("Name", box, 24, UiKit.TextMain, TextAnchor.MiddleLeft, bold: true);
            UiKit.Place(nameText, UiKit.TopLeft, PortraitSize + 16f, -6f, BarWidth, 32f);

            TalentHud.Create(root, floorManager);

            Image xpBar = HudRoot.Bar("Charm XP", root, UiKit.Soft(xpColor), out xpFill);
            RectTransform xpRect = xpBar.rectTransform;
            xpRect.anchorMin = Vector2.zero;
            xpRect.anchorMax = new Vector2(1f, 0f);
            xpRect.pivot = UiKit.Bottom;
            xpRect.anchoredPosition = Vector2.zero;
            xpRect.sizeDelta = new Vector2(0f, XpHeight);
            HudRoot.SetFill(xpFill, 0f);
        }

        // Polled instead of events: covers damage, healing, a new max HP and the floor preview with one check
        private void Update()
        {
            Floor floor = floorManager != null ? floorManager.ViewedFloor : null;
            if (floor != null && floor.Character != null) RefreshCharacter(floor.Character.GetComponent<Health>());
            if (charmExperience != null) RefreshXp();
        }

        private void RefreshCharacter(Health current)
        {
            float fraction = current.Max > 0f ? Mathf.Clamp01(current.Current / current.Max) : 1f;
            if (current != player)
            {
                player = current;
                trail = fraction; // another character: no trail from the previous one
                ShowCharacter();
            }

            trail = Mathf.Max(fraction, Mathf.MoveTowards(trail, fraction, TrailSpeed * Time.unscaledDeltaTime));
            HudRoot.SetFill(healthFill, fraction);
            HudRoot.SetFill(healthTrail, trail);

            float pulse = fraction < lowHealth ? 0.35f + 0.35f * Mathf.Sin(Time.unscaledTime * 8f) : 0f;
            healthFill.color = Color.Lerp(UiKit.Soft(healthColor), Color.white, pulse);

            int health = Mathf.CeilToInt(player.Current);
            if (health == shownHealth) return; // avoid rebuilding the UI text every frame
            shownHealth = health;
            healthText.text = health.ToString();
        }

        private void ShowCharacter()
        {
            if (!player.TryGetComponent(out CharacterStats stats) || stats.Data == null) return;
            UiKit.Portrait(portrait, glyph, stats.Data);
            rim.color = stats.ClassBuffActive ? UiKit.Accent : UiKit.Outline;
            nameText.text = stats.Data.Title;
        }

        private void RefreshXp()
        {
            float fraction = charmExperience.Fraction;
            // A filled bar starts again from the left instead of running backwards
            if (fraction < shownXp) shownXp = 0f;
            shownXp = Mathf.Lerp(shownXp, fraction, 1f - Mathf.Exp(-XpSpeed * Time.unscaledDeltaTime));
            HudRoot.SetFill(xpFill, shownXp);
            xpFill.color = charmExperience.BoostSecondsLeft > 0f ? UiKit.Accent : UiKit.Soft(xpColor);
        }
    }
}
