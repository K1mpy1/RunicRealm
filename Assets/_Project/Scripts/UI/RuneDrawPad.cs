using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// The stone of the rune table: the player carves lines on it with the mouse (hold the button and drag).
    /// Keeps the strokes in its own local coordinates (canvas pixels) and draws each piece as a thin bar.
    /// Needs an Image with raycast on the same object so it gets the mouse. Created by RuneChoiceScreen.
    /// </summary>
    public class RuneDrawPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const float MinStep = 6f;      // a new point only after the mouse moved this far, pixels
        private const float Thickness = 10f;
        private const float GrooveWidth = 20f; // the violet glow around the line
        private static readonly Color GrooveColor = new Color(0.4f, 0.12f, 0.6f); // opaque: the pieces overlap

        private readonly List<List<Vector2>> strokes = new List<List<Vector2>>();
        private RectTransform ink, groove;
        private List<Vector2> current;
        private Color inkColor = UiKit.Accent;

        /// <summary>The lines drawn so far; each is a list of points.</summary>
        public IReadOnlyList<List<Vector2>> Strokes => strokes;

        /// <summary>While locked (the result is shown), the stone ignores the mouse.</summary>
        public bool Locked { get; set; }

        /// <summary>Fired when a line is started or the stone is cleared.</summary>
        public event Action Changed;

        private void Awake()
        {
            groove = UiKit.Stretch(UiKit.Group("Groove", transform)); // first: under all the ink
            ink = UiKit.Stretch(UiKit.Group("Ink", transform));
        }

        public void Clear()
        {
            strokes.Clear();
            current = null;
            if (ink != null)
            {
                UiKit.Clear(ink);
                UiKit.Clear(groove);
            }
            Changed?.Invoke();
        }

        /// <summary>Recolors everything drawn (and what will be drawn).</summary>
        public void SetInkColor(Color color)
        {
            inkColor = color;
            if (ink == null) return;
            foreach (Transform piece in ink)
                if (piece.TryGetComponent(out Image image)) image.color = color;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Locked || eventData.button != PointerEventData.InputButton.Left) return;
            if (!ToLocal(eventData, out Vector2 point)) return;
            current = new List<Vector2> { point };
            strokes.Add(current);
            AddPiece(point, point);
            Changed?.Invoke();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (Locked || current == null || !ToLocal(eventData, out Vector2 point)) return;
            Vector2 last = current[current.Count - 1];
            if (Vector2.Distance(last, point) < MinStep) return;
            current.Add(point);
            AddPiece(last, point);
        }

        public void OnPointerUp(PointerEventData eventData) => current = null;

        /// <summary>Mouse position inside the stone, or false if it is outside.</summary>
        private bool ToLocal(PointerEventData eventData, out Vector2 point)
        {
            var rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out point))
                return false;
            return rect.rect.Contains(point);
        }

        /// <summary>One straight piece of a line: a wide violet edge with a bright line inside.</summary>
        private void AddPiece(Vector2 a, Vector2 b)
        {
            AddBar(groove, a, b, GrooveWidth, GrooveColor);
            AddBar(ink, a, b, Thickness, inkColor);
        }

        /// <summary>A bar from a to b with square ends.</summary>
        private void AddBar(RectTransform parent, Vector2 a, Vector2 b, float width, Color color)
        {
            RectTransform rect = UiKit.Image("Piece", parent, null, color).rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = UiKit.Center;
            rect.anchoredPosition = (a + b) / 2f - ((RectTransform)transform).rect.center;
            rect.sizeDelta = new Vector2(Vector2.Distance(a, b) + width, width);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        }
    }
}
