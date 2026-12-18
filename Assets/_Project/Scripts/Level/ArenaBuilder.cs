using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Builds the test arena when the game starts: floor, 4 edge barriers and a grid of markers
    /// so movement is visible. Sizes come from FloorData.
    /// The arena is centered on this object (later each floor will have its own offset).
    /// </summary>
    public class ArenaBuilder : MonoBehaviour
    {
        [Tooltip("Floor data (arena size, wall thickness)")]
        [SerializeField] private FloorData floorData;

        [Tooltip("Square sprite (Create → 2D → Sprites → Square)")]
        [SerializeField] private Sprite squareSprite;

        [Header("Visuals (cosmetic only, not balance)")]
        [SerializeField] private Color groundColor = new Color(0.18f, 0.2f, 0.24f);
        [SerializeField] private Color wallColor = new Color(0.45f, 0.35f, 0.3f);
        [SerializeField] private Color markerColor = new Color(0.3f, 0.33f, 0.4f);

        [Tooltip("Spacing of the floor marker grid; 0 = no markers")]
        [Min(0f)]
        [SerializeField] private float markerSpacing = 5f;

        [Tooltip("Size of a single marker")]
        [Min(0.05f)]
        [SerializeField] private float markerSize = 0.3f;

        private void Awake()
        {
            if (floorData == null || squareSprite == null)
            {
                Debug.LogError("ArenaBuilder: FloorData or Square Sprite is not assigned", this);
                return;
            }

            Vector2 size = floorData.arenaSize;
            float t = floorData.wallThickness;

            // Floor: visual only, no collider
            CreateBlock("Ground", Vector2.zero, size, groundColor, -10, false);

            // Floor markers so you can see that the character is moving
            if (markerSpacing > 0f) CreateMarkers(size);

            // Barriers: just outside the playable area, flush with the edge, overlapping at the corners
            float halfW = size.x / 2f;
            float halfH = size.y / 2f;
            CreateBlock("Wall_Top",    new Vector2(0f,  halfH + t / 2f), new Vector2(size.x + 2f * t, t), wallColor, 0, true);
            CreateBlock("Wall_Bottom", new Vector2(0f, -halfH - t / 2f), new Vector2(size.x + 2f * t, t), wallColor, 0, true);
            CreateBlock("Wall_Left",   new Vector2(-halfW - t / 2f, 0f), new Vector2(t, size.y), wallColor, 0, true);
            CreateBlock("Wall_Right",  new Vector2( halfW + t / 2f, 0f), new Vector2(t, size.y), wallColor, 0, true);
        }

        private void CreateMarkers(Vector2 size)
        {
            var parent = new GameObject("Markers").transform;
            parent.SetParent(transform, false);

            int countX = Mathf.FloorToInt(size.x / markerSpacing);
            int countY = Mathf.FloorToInt(size.y / markerSpacing);
            Vector2 start = new Vector2(-countX * markerSpacing / 2f, -countY * markerSpacing / 2f);

            for (int x = 0; x <= countX; x++)
            {
                for (int y = 0; y <= countY; y++)
                {
                    Vector2 pos = start + new Vector2(x * markerSpacing, y * markerSpacing);
                    CreateBlock("Marker", pos, Vector2.one * markerSize, markerColor, -9, false, parent);
                }
            }
        }

        /// <summary>Creates a rectangle of the given size (and, if needed, a static collider).</summary>
        private void CreateBlock(string name, Vector2 localPos, Vector2 size, Color color, int sortingOrder,
            bool solid, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : transform, false);
            go.transform.localPosition = localPos;

            // Stretch the sprite to the required size regardless of its Pixels Per Unit
            Vector2 spriteSize = squareSprite.bounds.size;
            go.transform.localScale = new Vector3(size.x / spriteSize.x, size.y / spriteSize.y, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;

            if (solid)
            {
                // BoxCollider2D fits itself to the sprite; without a Rigidbody2D it is static
                go.AddComponent<BoxCollider2D>();
            }
        }

        // Arena outline in the Scene view, so the bounds are visible before entering Play mode
        private void OnDrawGizmos()
        {
            if (floorData == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(transform.position, floorData.arenaSize);
        }
    }
}
