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
        private const float Thickness = 12f;

        private readonly List<List<Vector2>> strokes = new List<List<Vector2>>();
        private RectTransform ink;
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
            ink = UiKit.Stretch(UiKit.Group("Ink", transform));
        }

        public void Clear()
        {
            strokes.Clear();
            current = null;
            if (ink != null) UiKit.Clear(ink);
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

        /// <summary>One straight piece of a line: a bar from a to b with square ends, as if cut with a chisel.</summary>
        private void AddPiece(Vector2 a, Vector2 b)
        {
            Image piece = UiKit.Image("Piece", ink, null, inkColor);
            var rect = piece.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            Vector2 center = ((RectTransform)transform).rect.center;
            rect.anchoredPosition = (a + b) / 2f - center;
            rect.sizeDelta = new Vector2(Vector2.Distance(a, b) + Thickness, Thickness);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        }
    }
}
