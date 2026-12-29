using UnityEngine;

namespace RunicRealm
{
    /// <summary>A sprite that appears for a moment and fades out (the trace of a blade). Purely decorative.</summary>
    public class FlashSprite : MonoBehaviour
    {
        private SpriteRenderer sprite;
        private Color color;
        private float seconds, left;

        /// <param name="direction">Where the sprite's +X points.</param>
        public static void Show(Transform parent, Sprite sprite, Vector2 position, Vector2 direction, Vector2 size, Color color, float seconds)
        {
            SpriteRenderer renderer = VfxSprites.Child("Flash", parent, sprite, color, 12);
            renderer.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
            renderer.transform.localScale = new Vector3(size.x, size.y, 1f);

            var flash = renderer.gameObject.AddComponent<FlashSprite>();
            flash.sprite = renderer;
            flash.color = color;
            flash.seconds = flash.left = Mathf.Max(0.02f, seconds);
        }

        // Own timer: it stops when the floor is frozen
        private void Update()
        {
            left -= Time.deltaTime;
            if (left <= 0f) Destroy(gameObject);
            else sprite.color = VfxSprites.WithAlpha(color, color.a * left / seconds);
        }
    }
}
