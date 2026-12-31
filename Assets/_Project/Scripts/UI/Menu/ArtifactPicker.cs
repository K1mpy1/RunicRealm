using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Choice of the artifact priority: a row of four buttons, one per type, each with its sign and drop chance.
    /// The name of the chosen type stands above the row; while the mouse is over another button, that one's name.
    /// </summary>
    public class ArtifactPicker : MonoBehaviour
    {
        private const float Gap = 12f, TitleHeight = 32f;

        private static readonly ArtifactType[] Types =
            { ArtifactType.Agility, ArtifactType.Survival, ArtifactType.Magic, ArtifactType.Efficiency };

        private class Option
        {
            public Image back, outline, glyph;
            public Text chance;
        }

        private readonly Option[] options = new Option[Types.Length];
        private Text title;
        private ArtifactType selected = ArtifactType.None;
        private int hovered = -1;

        public static ArtifactPicker Create(Transform parent, float width, float height, Action<ArtifactType> onPick)
        {
            RectTransform root = UiKit.Place(UiKit.Group("Artifact Picker", parent), UiKit.Center, 0f, 0f, width, height);
            var picker = root.gameObject.AddComponent<ArtifactPicker>();
            picker.Build(width, height, onPick);
            return picker;
        }

        private void Build(float width, float height, Action<ArtifactType> onPick)
        {
            title = UiKit.Label("Title", transform, "", 21, UiKit.TextMuted);
            UiKit.Place(title, UiKit.Top, 0f, 0f, width, TitleHeight);

            float buttonWidth = (width - Gap * (Types.Length - 1)) / Types.Length;
            float buttonHeight = height - TitleHeight - 8f;
            for (int i = 0; i < Types.Length; i++)
            {
                int index = i;
                Button button = UiKit.Button(Types[i].ToString(), transform, null, 20, UiKit.PanelLight, () => onPick?.Invoke(Types[index]));
                UiKit.Place(button, UiKit.TopLeft, i * (buttonWidth + Gap), -TitleHeight - 8f, buttonWidth, buttonHeight);
                Transform p = button.transform;

                options[i] = new Option
                {
                    back = button.GetComponent<Image>(),
                    outline = p.Find("Outline").GetComponent<Image>(),
                    glyph = UiKit.Place(UiKit.Image("Glyph", p, UiKit.Glyph(UiKit.GlyphOf(Types[i])), Color.white), UiKit.Top, 0f, -10f, 38f, 38f),
                    chance = UiKit.Place(UiKit.Label("Chance", p, "", 19, UiKit.TextMain), UiKit.Bottom, 0f, 6f, buttonWidth, 26f),
                };

                var hover = button.gameObject.AddComponent<EventTrigger>();
                AddTrigger(hover, EventTriggerType.PointerEnter, () => SetHovered(index));
                AddTrigger(hover, EventTriggerType.PointerExit, () => SetHovered(-1));
            }
        }

        private static void AddTrigger(EventTrigger trigger, EventTriggerType type, Action action)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => action());
            trigger.triggers.Add(entry);
        }

        /// <param name="chances">Drop chance per type, indexed by (int)ArtifactType.</param>
        public void Show(ArtifactType priority, float[] chances)
        {
            selected = priority;
            for (int i = 0; i < Types.Length; i++)
            {
                bool on = Types[i] == selected;
                Color color = UiKit.Of(Types[i]);
                Option option = options[i];
                option.back.color = on ? Color.Lerp(UiKit.PanelLight, color, 0.45f) : UiKit.PanelLight;
                option.outline.color = on ? color : UiKit.Outline;
                option.glyph.color = on ? UiKit.TextMain : color;
                option.chance.color = on ? UiKit.TextMain : UiKit.TextMuted;
                option.chance.text = $"{chances[(int)Types[i]] * 100f:0}%";
            }
            RefreshTitle();
        }

        private void SetHovered(int index)
        {
            hovered = index;
            RefreshTitle();
        }

        private void RefreshTitle()
        {
            ArtifactType shown = hovered >= 0 ? Types[hovered] : selected;
            Color color = Color.Lerp(UiKit.Of(shown), Color.white, 0.25f);
            title.text = Loc.T($"Artifacts: <color={UiKit.Hex(color)}>{StatNames.Of(shown)}</color>", $"Артефакты: <color={UiKit.Hex(color)}>{StatNames.Of(shown)}</color>");
        }
    }
}
