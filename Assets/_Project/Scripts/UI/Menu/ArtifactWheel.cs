using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Octagonal choice of the artifact priority: four sectors, one per type, each with its drop chance.
    /// The chosen sector is bright; its sign is shown in the middle.
    /// </summary>
    public class ArtifactWheel : MonoBehaviour, IPointerClickHandler, IPointerMoveHandler, IPointerExitHandler, ICanvasRaycastFilter
    {
        private const float HoleRadius = 0.36f; // part of the wheel's radius that is not clickable
        private const float SectorDegrees = 90f;

        /// <summary>Clockwise from the top: right-top, right-bottom, left-bottom, left-top.</summary>
        private static readonly ArtifactType[] Sectors =
            { ArtifactType.Survival, ArtifactType.Magic, ArtifactType.Efficiency, ArtifactType.Agility };

        private readonly Image[] sectors = new Image[Sectors.Length];
        private readonly Text[] labels = new Text[Sectors.Length];
        private Image centerGlyph;
        private Action<ArtifactType> picked;
        private ArtifactType selected = ArtifactType.None;
        private int hovered = -1;

        public static ArtifactWheel Create(Transform parent, float size, Action<ArtifactType> onPick)
        {
            // The transparent image receives the clicks; IsRaycastLocationValid limits them to the ring
            Image area = UiKit.Image("Artifact Wheel", parent, null, Color.clear, raycast: true);
            UiKit.Place(area, UiKit.Center, 0f, 0f, size, size);
            var wheel = area.gameObject.AddComponent<ArtifactWheel>();
            wheel.picked = onPick;
            wheel.Build(size);
            return wheel;
        }

        private void Build(float size)
        {
            for (int i = 0; i < Sectors.Length; i++)
            {
                // One ready-made quarter turned by 90°: straight edges and the same gap along the whole sector
                Image sector = UiKit.Stretch(UiKit.Image($"Sector {Sectors[i]}", transform, UiKit.RingQuarter, Color.white));
                sector.transform.localRotation = Quaternion.Euler(0f, 0f, -i * SectorDegrees);
                sectors[i] = sector;
            }

            for (int i = 0; i < Sectors.Length; i++)
            {
                Vector2 at = Quaternion.Euler(0f, 0f, -(i + 0.5f) * SectorDegrees) * Vector2.up * (size * 0.5f * 0.672f);
                labels[i] = UiKit.Label($"Label {Sectors[i]}", transform, "", 16, UiKit.TextMain, bold: true);
                UiKit.Place(labels[i], UiKit.Center, at.x, at.y, size * 0.44f, 60f);
            }

            Image center = UiKit.Image("Center", transform, UiKit.Octagon, UiKit.PanelLight);
            UiKit.Place(center, UiKit.Center, 0f, 0f, size * 0.31f, size * 0.31f);
            centerGlyph = UiKit.Image("Glyph", center.transform, UiKit.Glyph("magic"), Color.white);
            UiKit.Place(centerGlyph, UiKit.Center, 0f, 0f, size * 0.17f, size * 0.17f);
        }

        /// <param name="chances">Drop chance per type, indexed by (int)ArtifactType.</param>
        public void Show(ArtifactType priority, float[] chances)
        {
            selected = priority;
            for (int i = 0; i < Sectors.Length; i++)
                labels[i].text = $"{StatNames.Of(Sectors[i])}\n<size=26>{chances[(int)Sectors[i]] * 100f:0}%</size>";

            centerGlyph.enabled = priority != ArtifactType.None;
            if (centerGlyph.enabled)
            {
                centerGlyph.sprite = UiKit.Glyph(UiKit.GlyphOf(priority));
                centerGlyph.color = UiKit.Of(priority);
            }
            Recolor();
        }

        private void Recolor()
        {
            for (int i = 0; i < Sectors.Length; i++)
            {
                bool on = Sectors[i] == selected;
                Color color = UiKit.Of(Sectors[i]);
                sectors[i].color = on ? Color.Lerp(color, Color.black, 0.15f)
                    : Color.Lerp(color, UiKit.Background, i == hovered ? 0.5f : 0.72f);
                labels[i].color = on || i == hovered ? Color.white : UiKit.TextMuted;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            int index = SectorAt(eventData.position, eventData.pressEventCamera);
            if (index >= 0) picked?.Invoke(Sectors[index]);
        }

        public void OnPointerMove(PointerEventData eventData) => SetHovered(SectorAt(eventData.position, eventData.enterEventCamera));
        public void OnPointerExit(PointerEventData eventData) => SetHovered(-1);

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera) => SectorAt(screenPoint, eventCamera) >= 0;

        private void SetHovered(int index)
        {
            if (hovered == index) return;
            hovered = index;
            Recolor();
        }

        /// <summary>Which sector is under the screen point, −1 outside the ring.</summary>
        private int SectorAt(Vector2 screenPoint, Camera eventCamera)
        {
            var rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPoint, eventCamera, out Vector2 local)) return -1;

            local -= rect.rect.center; // the pivot may be anywhere, the angle is counted from the middle
            float distance = UiKit.OctagonRadius(local) / (rect.rect.width * 0.5f);
            if (distance < HoleRadius || distance > 1.02f) return -1;
            float clockwise = Mathf.Repeat(Mathf.Atan2(local.x, local.y) * Mathf.Rad2Deg, 360f);
            return Mathf.Min(Sectors.Length - 1, (int)(clockwise / SectorDegrees));
        }
    }
}
