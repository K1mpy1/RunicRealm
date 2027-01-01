using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Fills a scroll content from top to bottom: headings, paragraphs, "name — value" rows, bars.
    /// Keeps the content height equal to what was added.
    /// </summary>
    public class UiFlow
    {
        private readonly RectTransform content;
        private readonly float width;
        private float y;

        public UiFlow(RectTransform content, float width)
        {
            this.content = content;
            this.width = width;
            UiKit.Clear(content);
            content.sizeDelta = Vector2.zero;
            content.anchoredPosition = Vector2.zero; // back to the top
        }

        public void Heading(string text)
        {
            if (y > 0f) Space(18f);
            Add(text, 26, UiKit.Accent, bold: true);
            UiKit.Place(UiKit.Image("Line", content, null, UiKit.Outline), UiKit.TopLeft, 0f, -y, width, 2f);
            Space(12f);
        }

        public void Paragraph(string text) => Paragraph(text, UiKit.TextMain);
        public void Paragraph(string text, Color color) => Add(text, 24, color, bold: false);

        public void Row(string name, string value) => Row(name, value, UiKit.TextMain);

        /// <param name="nameShare">Part of the width taken by the name; smaller leaves more room for long values.</param>
        public void Row(string name, string value, Color valueColor, float nameShare = 0.42f)
        {
            Text left = UiKit.Label("Name", content, name, 24, UiKit.TextMuted, TextAnchor.UpperLeft);
            UiKit.Place(left, UiKit.TopLeft, 0f, -y, width * nameShare, 34f);
            Text right = UiKit.Label("Value", content, value, 24, valueColor, TextAnchor.UpperLeft);
            UiKit.Place(right, UiKit.TopLeft, width * nameShare, -y, width * (1f - nameShare), 34f);
            Space(Mathf.Max(34f, right.preferredHeight + 6f));
        }

        /// <summary>The same as Entry, on a button.</summary>
        /// <param name="chosen">This one is taken now.</param>
        /// <param name="onClick">null = it cannot be taken.</param>
        public void Choice(string name, Sprite glyph, Color color, string title, string note, string text, bool chosen, UnityAction onClick)
        {
            const float padding = 16f;
            float top = y;
            Button back = UiKit.Button(name, content, null, 24, chosen ? UiKit.Primary : UiKit.PanelLight, () => onClick?.Invoke());
            back.interactable = onClick != null;
            Space(padding);
            Entry(glyph, color, title, note, text, padding);
            UiKit.Place(back, UiKit.TopLeft, 0f, -top, width, y - top);
            Space(12f);
        }

        /// <summary>A badge with a sign, next to it a bigger title with a small note and a text under them.</summary>
        /// <param name="left">Free space on the left and on the right.</param>
        public void Entry(Sprite glyph, Color color, string title, string note, string text, float left = 4f)
        {
            const float badge = 58f;
            float indent = left + badge + 20f, width = this.width - (left - 4f);
            UiKit.Place(UiKit.Medallion("Badge", content, glyph, color, badge), UiKit.TopLeft, left, -y - 4f, badge, badge);
            Text label = UiKit.Label("Entry", content,
                $"<size=28>{title}</size>  <size=20><color={UiKit.Hex(Color.Lerp(UiKit.Soft(color), Color.white, 0.25f))}>{note}</color></size>\n<size=22>{text}</size>",
                26, UiKit.TextMain, TextAnchor.UpperLeft);
            UiKit.Place(label, UiKit.TopLeft, indent, -y, width - indent, 40f); // the width must be set before measuring
            float height = Mathf.Max(badge + 8f, label.preferredHeight);
            UiKit.Place(label, UiKit.TopLeft, indent, -y, width - indent, height);
            Space(height + 18f);
        }

        /// <summary>A row with a filled bar, value 0..1.</summary>
        public void Bar(string name, float value, Color color, bool highlighted)
        {
            Text left = UiKit.Label("Name", content, name, 24, highlighted ? UiKit.TextMain : UiKit.TextMuted, TextAnchor.MiddleLeft);
            UiKit.Place(left, UiKit.TopLeft, 0f, -y, width * 0.32f, 36f);

            float barWidth = width * 0.54f;
            UiKit.Place(UiKit.Image("Back", content, null, UiKit.PanelLight), UiKit.TopLeft, width * 0.33f, -y - 10f, barWidth, 16f);
            UiKit.Place(UiKit.Image("Fill", content, null, color), UiKit.TopLeft, width * 0.33f, -y - 10f, barWidth * Mathf.Clamp01(value), 16f);

            Text right = UiKit.Label("Value", content, $"{value * 100f:0}%", 24, highlighted ? color : UiKit.TextMain, TextAnchor.MiddleRight);
            UiKit.Place(right, UiKit.TopLeft, width * 0.88f, -y, width * 0.12f, 36f);
            Space(40f);
        }

        public void Space(float height)
        {
            y += height;
            content.sizeDelta = new Vector2(0f, y);
        }

        private void Add(string text, int size, Color color, bool bold)
        {
            Text label = UiKit.Label("Text", content, text, size, color, TextAnchor.UpperLeft, bold);
            UiKit.Place(label, UiKit.TopLeft, 0f, -y, width, 40f); // the width must be set before measuring
            float height = label.preferredHeight;
            UiKit.Place(label, UiKit.TopLeft, 0f, -y, width, height);
            Space(height + 8f);
        }
    }
}
