using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// The talent of the character on the screen, under the portrait: its sign, the key and the cooldown.
    /// A shade runs around the badge until the talent is ready, then the badge flashes. Created by PlayerHud.
    /// </summary>
    public class TalentHud : MonoBehaviour
    {
        private const float Size = 58f, Grow = 0.4f;

        private static readonly Color Shade = new Color(0.03f, 0.031f, 0.038f, 0.78f);

        private FloorManager floorManager;
        private CharacterTalent shown;
        private RectTransform badge;
        private Image shade;
        private Text seconds, key;
        private bool ready;
        private float flash;

        public static TalentHud Create(Transform hud, FloorManager floorManager)
        {
            RectTransform root = UiKit.Place(UiKit.Group("Talent", hud), UiKit.TopLeft, 47f, -138f, 300f, Size);
            var talentHud = root.gameObject.AddComponent<TalentHud>();
            talentHud.floorManager = floorManager;
            talentHud.key = UiKit.Place(HudRoot.Label("Key", root, 20, UiKit.TextMain, TextAnchor.MiddleLeft), UiKit.Left, Size + 14f, 0f, 200f, 30f);
            talentHud.key.text = Loc.T("Space", "Пробел");
            return talentHud;
        }

        private void Update()
        {
            Floor floor = floorManager != null ? floorManager.ViewedFloor : null;
            if (floor == null || floor.Character == null || !floor.Character.TryGetComponent(out CharacterTalent talent)) return;
            if (talent != shown) Show(talent);
            if (badge == null) return;

            bool nowReady = talent.CooldownLeft <= 0f;
            if (nowReady && !ready) flash = 1f;
            ready = nowReady;

            shade.fillAmount = talent.CooldownFraction;
            int left = ready ? 0 : Mathf.CeilToInt(talent.CooldownLeft);
            string label = left > 0 ? left.ToString() : "";
            if (seconds.text != label) seconds.text = label;
            key.color = ready ? UiKit.TextMain : UiKit.TextMuted;

            flash = Mathf.Max(0f, flash - Time.unscaledDeltaTime * 2.5f);
            badge.localScale = Vector3.one * (1f + Grow * flash * flash);
        }

        private void Show(CharacterTalent talent)
        {
            shown = talent;
            if (badge != null) Destroy(badge.gameObject);
            badge = null;
            key.enabled = talent.Talent != null;
            if (talent.Talent == null) return;

            badge = UiKit.Medallion("Badge", transform, UiKit.Glyph(talent.Talent), talent.Talent.color, Size);
            UiKit.Place(badge, UiKit.Center, 0f, 0f, Size, Size);
            badge.anchorMin = badge.anchorMax = UiKit.Left; // the pivot stays in the middle: the badge grows from it
            badge.anchoredPosition = new Vector2(Size / 2f, 0f);

            shade = UiKit.Stretch(UiKit.Image("Shade", badge, UiKit.Octagon, Shade));
            shade.type = Image.Type.Filled;
            shade.fillMethod = Image.FillMethod.Radial360;
            shade.fillOrigin = (int)Image.Origin360.Top;
            shade.fillClockwise = false;
            seconds = UiKit.Stretch(HudRoot.Label("Seconds", badge, 24, UiKit.TextMain, TextAnchor.MiddleCenter, bold: true));
            ready = true; // another character: no flash
            flash = 0f;
        }
    }
}
