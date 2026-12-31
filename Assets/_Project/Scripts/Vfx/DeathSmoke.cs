using UnityEngine;

namespace RunicRealm
{
    /// <summary>What is left of a dead mob: its body turns into smoke and floats away. Purely decorative.</summary>
    public class DeathSmoke : MonoBehaviour
    {
        /// <summary>The sprite is this many times bigger than the body: the smoke needs room to spread.</summary>
        public const float Padding = 2.4f;

        private static int alive;

        private SpriteRenderer sprite;
        private Color color;
        private float seconds, left;

        // Statics survive Play mode restarts when domain reload is off
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => alive = 0;

        /// <param name="body">The dying body; the smoke copies its shape, size and color.</param>
        public static void Show(SpriteRenderer body)
        {
            VisualConfig config = VisualConfig.Current;
            if (config.smokeSeconds <= 0f || alive >= config.maxSmokes) return;

            Transform from = body.transform;
            // The smoke belongs to the mob's floor, so it freezes together with it
            SpriteRenderer renderer = VfxSprites.Child("Death Smoke", from.parent, body.sprite, body.color, body.sortingOrder);
            renderer.sharedMaterial = VfxMaterials.Smoke;
            renderer.flipX = body.flipX;
            renderer.transform.SetPositionAndRotation(from.position, from.rotation);
            renderer.transform.localScale = from.localScale * Padding;

            var smoke = renderer.gameObject.AddComponent<DeathSmoke>();
            smoke.sprite = renderer;
            smoke.color = body.color;
            smoke.seconds = smoke.left = config.smokeSeconds;
        }

        private void Awake() => alive++;
        private void OnDestroy() => alive--;

        // Own timer: it stops when the floor is frozen
        private void Update()
        {
            left -= Time.deltaTime;
            if (left <= 0f) Destroy(gameObject);
            else sprite.color = VfxSprites.WithAlpha(color, left / seconds); // the shader reads the life from the alpha
        }
    }
}
