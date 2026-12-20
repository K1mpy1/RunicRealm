using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// One reusable modal window for details. Closes with the cross, Esc or a click outside the window.
    /// Create it last on the canvas, so it is drawn above everything.
    /// </summary>
    public class UiPopup : MonoBehaviour
    {
        private const float Width = 860f, Height = 820f, Padding = 44f, Header = 110f;

        private Text title;
        private Image stripe;
        private RectTransform content;

        public bool IsOpen => gameObject.activeSelf;

        public static UiPopup Create(Transform parent)
        {
            Image dim = UiKit.Stretch(UiKit.Image("Popup", parent, null, new Color(0.02f, 0.02f, 0.05f, 0.8f), raycast: true));
            var popup = dim.gameObject.AddComponent<UiPopup>();
            popup.Build(dim);
            dim.gameObject.SetActive(false);
            return popup;
        }

        private void Build(Image dim)
        {
            var outside = dim.gameObject.AddComponent<Button>();
            outside.transition = Selectable.Transition.None;
            outside.onClick.AddListener(Close);

            // An empty button on the window takes its clicks, so only those outside the window close it
            Color solid = UiKit.Panel;
            solid.a = 1f; // the screen behind must not show through the text
            Image window = UiKit.PanelBox("Window", transform, solid, UiKit.Outline, raycast: true);
            UiKit.Place(window, UiKit.Center, 0f, 0f, Width, Height);
            window.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;

            title = UiKit.Label("Title", window.transform, "", 40, UiKit.TextMain, TextAnchor.MiddleLeft, bold: true);
            UiKit.Place(title, UiKit.TopLeft, Padding, -20f, Width - Padding * 2f - 70f, 64f);
            stripe = UiKit.Image("Stripe", window.transform, null, UiKit.Accent);
            UiKit.Place(stripe, UiKit.TopLeft, Padding, -88f, 120f, 4f);

            Button close = UiKit.Button("Close", window.transform, null, 30, UiKit.PanelLight, Close, "close");
            UiKit.Place(close, UiKit.TopRight, -26f, -24f, 56f, 56f);

            RectTransform body = UiKit.Stretch(UiKit.Group("Body", window.transform));
            body.offsetMin = new Vector2(Padding, 36f);
            body.offsetMax = new Vector2(-Padding, -Header);
            content = UiKit.Scroll(body, 0f);
        }

        public void Show(string heading, Color accent, Action<UiFlow> fill)
        {
            gameObject.SetActive(true);
            title.text = heading;
            stripe.color = accent;
            fill(new UiFlow(content, Width - Padding * 2f));
        }

        public void Close() => gameObject.SetActive(false);

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        }
    }
}
