using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Builds the test arena when the game starts: a stone floor (its slabs make movement visible)
    /// and 4 edge barriers. Sizes come from FloorData.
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

        [Tooltip("How much brighter than Ground Color the slabs are (their texture makes them darker)")]
        [Min(0f)] [SerializeField] private float groundBrightness = 1.35f;

        private void Awake()
        {
            if (floorData == null || squareSprite == null)
            {
                Debug.LogError("ArenaBuilder: FloorData or Square Sprite is not assigned", this);
                return;
            }

            Vector2 size = floorData.arenaSize;
            float t = floorData.wallThickness;

            CreateGround(size);

            // Barriers: just outside the playable area, flush with the edge, overlapping at the corners
            float halfW = size.x / 2f;
            float halfH = size.y / 2f;
            CreateBlock("Wall_Top",    new Vector2(0f,  halfH + t / 2f), new Vector2(size.x + 2f * t, t), wallColor, 0, true);
            CreateBlock("Wall_Bottom", new Vector2(0f, -halfH - t / 2f), new Vector2(size.x + 2f * t, t), wallColor, 0, true);
            CreateBlock("Wall_Left",   new Vector2(-halfW - t / 2f, 0f), new Vector2(t, size.y), wallColor, 0, true);
            CreateBlock("Wall_Right",  new Vector2( halfW + t / 2f, 0f), new Vector2(t, size.y), wallColor, 0, true);
        }

        /// <summary>The floor: visual only, no collider. The slab texture repeats over the whole arena.</summary>
        private void CreateGround(Vector2 size)
        {
            var color = new Color(groundColor.r * groundBrightness, groundColor.g * groundBrightness, groundColor.b * groundBrightness);
            SpriteRenderer ground = VfxSprites.Child("Ground", transform, VfxSprites.Ground, color, -10);
            ground.sharedMaterial = VfxMaterials.Ground(floorData.tier);
            ground.drawMode = SpriteDrawMode.Tiled;
            ground.size = size;

            // A soft shadow along the barriers gives the arena depth
            for (int side = 0; side < 4; side++)
            {
                bool vertical = side % 2 == 1;
                Quaternion turn = Quaternion.Euler(0f, 0f, side * 90f);
                SpriteRenderer shade = VfxSprites.Child("Wall Shade", transform, VfxSprites.EdgeShade, new Color(0f, 0f, 0f, 0.55f), -9);
                shade.transform.localRotation = turn;
                shade.transform.localPosition = turn * new Vector3(0f, (vertical ? size.x : size.y) / 2f - 1.5f, 0f);
                shade.transform.localScale = new Vector3(vertical ? size.y : size.x, 3f, 1f);
            }
        }

        /// <summary>Creates a rectangle of the given size (and, if needed, a static collider).</summary>
        private void CreateBlock(string name, Vector2 localPos, Vector2 size, Color color, int sortingOrder,
            bool solid)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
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
