using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Charm XP bar drawn in the world right under the unit (no numbers).
    /// Builds its own two sprites (background and fill) from a square sprite.
    /// </summary>
    public class UnitXpBar : MonoBehaviour
    {
        [Tooltip("The charm XP bar shared by all characters (on the Level object)")]
        [SerializeField] private CharmExperience experience;

        [Tooltip("Square sprite (1 unit wide); the bar is made of two scaled copies")]
        [SerializeField] private Sprite squareSprite;

        [Tooltip("How far below the unit the bar is, in units")]
        [SerializeField] private float offsetY = -1.0f;

        [SerializeField] private Vector2 size = new Vector2(1.6f, 0.16f);
        [SerializeField] private Color backColor = new Color(0f, 0f, 0f, 0.7f);
        [SerializeField] private Color fillColor = new Color(0.4f, 1f, 0.6f);

        private Transform fill;

        private void Awake()
        {
            var root = new GameObject("XP Bar").transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(0f, offsetY, 0f);

            CreateBlock(root, "Back", backColor, 20);
            fill = CreateBlock(root, "Fill", fillColor, 21);
            Refresh(); // frozen floors never run Start, so draw the initial state now
        }

        private Transform CreateBlock(Transform parent, string blockName, Color color, int sortingOrder)
        {
            var go = new GameObject(blockName);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = blockName == "Fill" ? UiKit.Soft(color) : color;
            sr.sortingOrder = sortingOrder;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            return go.transform;
        }

        // OnEnable also runs when a frozen floor resumes: redraw, the bar changed while it was disabled
        private void OnEnable()
        {
            if (experience == null) return;
            experience.Changed += OnChanged;
            Refresh();
        }

        private void OnDisable()
        {
            if (experience != null) experience.Changed -= OnChanged;
        }

        private void OnChanged(float current) => Refresh();

        // The fill grows from the left edge: scale by the fraction and shift so the left edge stays put
        private void Refresh()
        {
            if (experience == null || fill == null) return;
            float width = size.x * experience.Fraction;
            fill.localScale = new Vector3(width, size.y, 1f);
            fill.localPosition = new Vector3(-size.x / 2f + width / 2f, 0f, 0f);
        }
    }
}
