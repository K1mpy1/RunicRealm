using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// HP bar drawn in the world right under the unit (no numbers). Reads the Health on the same object.
    /// Builds its own two sprites (background and fill) from a square sprite.
    /// The charm XP stays on the bar along the bottom edge of the screen.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class UnitHealthBar : MonoBehaviour
    {
        [Tooltip("Square sprite (1 unit wide); the bar is made of two scaled copies")]
        [SerializeField] private Sprite squareSprite;

        [Tooltip("How far below the unit the bar is, in units")]
        [SerializeField] private float offsetY = -1.0f;

        [SerializeField] private Vector2 size = new Vector2(1.6f, 0.16f);
        [SerializeField] private Color backColor = new Color(0f, 0f, 0f, 0.7f);
        [SerializeField] private Color fillColor = new Color(0.95f, 0.25f, 0.25f);

        private Health health;
        private Transform fill;
        private float shownFraction = -1f;

        private void Awake()
        {
            health = GetComponent<Health>();

            var root = new GameObject("HP Bar").transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(0f, offsetY, 0f);

            CreateBlock(root, "Back", backColor, 20);
            fill = CreateBlock(root, "Fill", fillColor, 21);
            Refresh(); // frozen floors never run Update, so draw the initial state now
        }

        private Transform CreateBlock(Transform parent, string blockName, Color color, int sortingOrder)
        {
            var go = new GameObject(blockName);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            return go.transform;
        }

        // Polled instead of events: covers damage, damage over time and any future healing with one check
        private void LateUpdate() => Refresh();

        // The fill shrinks toward the left edge: scale by the fraction and shift so the left edge stays put
        private void Refresh()
        {
            if (fill == null) return;

            // Health may not be initialized yet (Max 0) — show a full bar until it is
            float fraction = health.Max > 0f ? Mathf.Clamp01(health.Current / health.Max) : 1f;
            if (Mathf.Approximately(fraction, shownFraction)) return;
            shownFraction = fraction;

            float width = size.x * fraction;
            fill.localScale = new Vector3(width, size.y, 1f);
            fill.localPosition = new Vector3(-size.x / 2f + width / 2f, 0f, 0f);
        }
    }
}
