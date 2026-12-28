using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// One stone of a mason's wall: a mark on the ground for warningSeconds, then a solid obstacle, then it crumbles.
    /// Stops the player, mobs and mob bullets; the player's own shots fly over it. Never closes on a player who
    /// stands on the mark: that stone just does not rise. Created by WallCaster; the prefab is a unit sprite with a
    /// solid (non-trigger) collider and no Rigidbody2D.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(CircleCollider2D))]
    public class StonePillar : MonoBehaviour
    {
        private const float FadeSeconds = 0.3f;

        private SpriteRenderer sprite;
        private CircleCollider2D solid;
        private WallSettings settings;
        private float elapsed;
        private bool risen;

        private void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            solid = GetComponent<CircleCollider2D>();
            solid.enabled = false;
        }

        public void Init(WallSettings settings)
        {
            this.settings = settings;
            sprite.sprite = VfxSprites.Body(BodyShape.Octagon);
            Show(0.25f, 0.6f);
        }

        // Own timer: it stops when the floor is frozen
        private void Update()
        {
            if (settings == null) return;
            elapsed += Time.deltaTime;

            if (!risen)
            {
                Show(0.25f, Mathf.Lerp(0.6f, 1f, elapsed / settings.warningSeconds));
                if (elapsed >= settings.warningSeconds) Rise();
                return;
            }

            float left = settings.warningSeconds + settings.lifetime - elapsed;
            if (left <= 0f) Destroy(gameObject);
            else if (left < FadeSeconds) Show(left / FadeSeconds, 1f);
        }

        private void Rise()
        {
            foreach (Collider2D other in Physics2D.OverlapCircleAll(transform.position, settings.pillarSize * 0.5f))
            {
                if (!other.CompareTag("Player")) continue;
                Destroy(gameObject);
                return;
            }

            risen = true;
            Show(1f, 1f);
            solid.enabled = true;
            BattleFx.Get().StoneBurst(transform.position, settings.pillarSize * 0.5f, settings.color, 3);
        }

        private void Show(float alpha, float scale)
        {
            sprite.color = VfxSprites.WithAlpha(settings.color, alpha);
            transform.localScale = Vector3.one * (settings.pillarSize * scale);
        }
    }
}
