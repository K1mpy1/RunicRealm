using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Mirror UI: transitions left (dots under the wave marks), short messages at the bottom,
    /// and the preview: a light haze over the target floor and the list of floors, High on top, with the timer
    /// under the chosen one.
    /// Reads FloorManager every frame (cheap) and uses unscaled time, because the game is paused during the preview.
    /// Builds its UI in code; put it on the HUD canvas.
    /// </summary>
    public class FloorTransitionHud : MonoBehaviour
    {
        [SerializeField] private FloorManager floorManager;
        [SerializeField] private BalanceConfig balance;

        [Tooltip("How long a message stays, seconds")]
        [Min(0f)] [SerializeField] private float toastSeconds = 4f;

        [Tooltip("Light haze over the previewed floor")]
        [SerializeField] private Color hazeColor = new Color(0.8f, 0.87f, 1f, 0.24f);

        private const float FadeSpeed = 6f; // appearing and disappearing, per second
        private const float DotSize = 14f, DotGap = 8f;
        private const float RowWidth = 330f, RowHeight = 78f, RowGap = 12f;

        private class FloorRow
        {
            public Floor floor;
            public Image back, outline, timer;
            public Text label;
        }

        private static readonly Color MirrorColor = new Color(0.6f, 0.88f, 1f);

        private readonly List<Image> dots = new List<Image>();
        private readonly List<FloorRow> rows = new List<FloorRow>();
        private RectTransform limitGroup, floorList;
        private Text limitText, toastText;
        private RectTransform toastBox;
        private CanvasGroup toastGroup, previewGroup;

        private bool sawMirrorSpawn;
        private bool sawUnlock;
        private float toastLeft;

        private void Awake()
        {
            HudRoot.RemoveOld(transform, "Transitions Text", "Mirror Prompt", "Mirror Preview");
            RectTransform root = HudRoot.Get(transform);
            BuildLimit(root);
            BuildToast(root);
            BuildPreview(root);
        }

        private void OnEnable()
        {
            if (floorManager != null) floorManager.TransitionDenied += OnTransitionDenied;
            ArtifactPickup.Collected += OnArtifactCollected;
        }

        private void OnDisable()
        {
            if (floorManager != null) floorManager.TransitionDenied -= OnTransitionDenied;
            ArtifactPickup.Collected -= OnArtifactCollected;
        }

        // ---------- UI ----------

        private void BuildLimit(RectTransform root)
        {
            limitGroup = UiKit.Place(UiKit.Group("Transitions", root), UiKit.Top, 0f, -92f, 400f, 26f);
            limitText = HudRoot.Label("Text", limitGroup, 20, MirrorColor, TextAnchor.MiddleCenter, bold: true);

            int count = balance != null ? balance.maxTransitionsWithoutWave : 0;
            const float step = DotSize + DotGap;
            for (int i = 0; i < count; i++)
            {
                // "E" and the dots together stand in the center
                float x = (i - (count - 1) / 2f) * step + step / 2f;
                dots.Add(UiKit.Place(UiKit.Image("Dot", limitGroup, UiKit.Octagon, MirrorColor), UiKit.Center, x, 0f, DotSize, DotSize));
            }
            limitGroup.gameObject.SetActive(false);
        }

        private void BuildToast(RectTransform root)
        {
            Image box = UiKit.PanelBox("Message", root, VfxSprites.WithAlpha(UiKit.Background, 0.85f), UiKit.Outline);
            toastBox = box.rectTransform;
            UiKit.Place(box, UiKit.Bottom, 0f, 156f, 400f, 58f);
            toastText = UiKit.Stretch(UiKit.Label("Text", box.transform, "", 26, UiKit.TextMain));
            toastText.horizontalOverflow = HorizontalWrapMode.Overflow;
            toastGroup = AddGroup(box.gameObject);
        }

        private void BuildPreview(RectTransform root)
        {
            RectTransform preview = UiKit.Stretch(UiKit.Group("Mirror Preview", root));
            preview.SetAsFirstSibling(); // the haze lies under the rest of the HUD
            previewGroup = AddGroup(preview.gameObject);
            UiKit.Stretch(UiKit.Image("Haze", preview, null, hazeColor)).material = VfxMaterials.Haze;

            floorList = UiKit.Place(UiKit.Group("Floors", preview), new Vector2(1f, 0.5f), -56f, 0f, RowWidth, 0f);
        }

        private static CanvasGroup AddGroup(GameObject go)
        {
            var group = go.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = group.interactable = false;
            return group;
        }

        /// <summary>One row per floor. The floors go from Low to High, so the last one is the top row.</summary>
        private void BuildRows()
        {
            IReadOnlyList<Floor> floors = floorManager.Floors;
            const float step = RowHeight + RowGap;
            for (int i = 0; i < floors.Count; i++)
            {
                Color color = UiKit.Of(floors[i].Data.tier);
                Image back = UiKit.PanelBox("Floor " + floors[i].Data.tier, floorList, UiKit.Panel, UiKit.Outline);
                UiKit.Place(back, UiKit.Center, 0f, (i - (floors.Count - 1) / 2f) * step, RowWidth, RowHeight);

                CharacterData character = floors[i].Character.Data;
                Image portrait = UiKit.Image("Portrait", back.transform, UiKit.Octagon, Color.white);
                UiKit.Place(portrait, UiKit.Left, 16f, 0f, 50f, 50f);
                Image glyph = UiKit.Place(UiKit.Image("Glyph", portrait.transform, null, UiKit.GlyphDark), UiKit.Center, 0f, 0f, 30f, 30f);
                UiKit.Portrait(portrait, glyph, character);

                Text label = UiKit.Label("Name", back.transform, "", 24, UiKit.TextMain, TextAnchor.MiddleLeft, bold: true);
                UiKit.Place(label, UiKit.Left, 82f, 0f, RowWidth - 94f, RowHeight);

                // The timer runs along the bottom edge of the chosen row
                Image timer = UiKit.Image("Timer", back.transform, null, color);
                RectTransform rect = timer.rectTransform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = new Vector2(1f, 0f);
                rect.pivot = Vector2.zero;
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(0f, 6f);

                rows.Add(new FloorRow
                {
                    floor = floors[i],
                    back = back,
                    outline = back.transform.Find("Outline").GetComponent<Image>(),
                    timer = timer,
                    label = label,
                });
            }

            Text hint = HudRoot.Label("Hint", floorList, 22, UiKit.TextMain, TextAnchor.MiddleCenter);
            hint.text = Loc.T("E — next floor", "E — следующий этаж");
            UiKit.Place(hint, UiKit.Center, 0f, -(floors.Count + 1) / 2f * step + 12f, RowWidth, 34f);
        }

        // ---------- Messages ----------

        private void OnTransitionDenied() => ShowToast(Loc.T("No travels left: complete a wave", "Нет переходов: пройдите волну"), 2.5f);

        private void OnArtifactCollected(PlayerController player, ArtifactRoll artifact) =>
            ShowToast($"{artifact.data.Title}: {artifact.Bonus}", toastSeconds);

        private void ShowToast(string message, float seconds)
        {
            toastText.text = message;
            toastBox.sizeDelta = new Vector2(toastText.preferredWidth + 64f, toastBox.sizeDelta.y);
            toastLeft = seconds;
        }

        // ---------- Refresh ----------

        private void Update()
        {
            if (floorManager == null) return;

            if (floorManager.MirrorSpawned && !sawMirrorSpawn)
            {
                sawMirrorSpawn = true;
                ShowToast(Loc.T("A mirror has appeared! Find it", "Появилось зеркало! Найдите его"), toastSeconds);
            }
            if (floorManager.TravelUnlocked && !sawUnlock)
            {
                sawUnlock = true;
                ShowToast(Loc.T("You got the mirror! E — travel between floors", "Зеркало получено! E — переход между этажами"), toastSeconds);
            }
            if (toastLeft > 0f) toastLeft -= Time.unscaledDeltaTime;

            Fade(toastGroup, toastLeft > 0f && !floorManager.IsPreviewing);
            Fade(previewGroup, floorManager.IsPreviewing);
            RefreshLimit();
            if (floorManager.IsPreviewing) RefreshPreview();
        }

        private static void Fade(CanvasGroup group, bool visible) =>
            group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, FadeSpeed * Time.unscaledDeltaTime);

        private void RefreshLimit()
        {
            bool show = floorManager.TravelUnlocked && !floorManager.IsPreviewing;
            if (limitGroup.gameObject.activeSelf != show) limitGroup.gameObject.SetActive(show);
            if (!show) return;

            bool free = floorManager.FreeTravel;
            limitText.text = free ? Loc.T("E · free travel", "E · свободный переход") : "E";
            float textX = free ? 0f : -dots.Count * (DotSize + DotGap) / 2f;
            UiKit.Place(limitText, UiKit.Center, textX, 0f, 30f, 26f);
            for (int i = 0; i < dots.Count; i++)
            {
                dots[i].enabled = !free;
                dots[i].color = i < floorManager.TransitionsLeft ? MirrorColor : VfxSprites.WithAlpha(MirrorColor, 0.2f);
            }
        }

        private void RefreshPreview()
        {
            if (rows.Count == 0) BuildRows();

            foreach (FloorRow row in rows)
            {
                bool chosen = row.floor == floorManager.PreviewTarget;
                Color color = UiKit.Of(row.floor.Data.tier);
                row.back.color = chosen ? Color.Lerp(UiKit.Panel, color, 0.28f) : VfxSprites.WithAlpha(UiKit.Panel, 0.75f);
                row.outline.color = chosen ? color : UiKit.Outline;
                row.label.color = chosen ? UiKit.TextMain : UiKit.TextMuted;
                row.label.text = row.floor == floorManager.ActiveFloor
                    ? $"{row.floor.Data.Title}\n<size=18>{(chosen ? Loc.T("stay here", "остаться здесь") : Loc.T("you are here", "вы здесь"))}</size>"
                    : row.floor.Data.Title;
                row.timer.enabled = chosen;
                if (chosen) row.timer.rectTransform.anchorMax = new Vector2(floorManager.TimerFraction, 0f);
            }
        }
    }
}
