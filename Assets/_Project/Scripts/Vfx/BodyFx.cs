using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Gives the body of a mob or a character the Body shader and tells it what to show: a flash of a hit,
    /// frost, fire, stun, curse. Bodies with nothing to show share one material, so big crowds stay cheap.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class BodyFx : MonoBehaviour
    {
        private static readonly int StatusId = Shader.PropertyToID("_Status");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static MaterialPropertyBlock block;

        private SpriteRenderer sprite;
        private Vector4 status, wanted; // frost, fire, stun, curse: 0..1
        private Color flashColor;
        private float flashSeconds, flashLeft;
        private bool isClean = true;

        /// <summary>The component of this body; added on the first call.</summary>
        public static BodyFx Of(GameObject body) => body.TryGetComponent(out BodyFx fx) ? fx : body.AddComponent<BodyFx>();

        private void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            sprite.sharedMaterial = VfxMaterials.Body;
        }

        public void SetStatus(bool frost, bool fire, bool stun, bool curse) =>
            wanted = new Vector4(frost ? 1f : 0f, fire ? 1f : 0f, stun ? 1f : 0f, curse ? 1f : 0f);

        public void Flash(Color color, float seconds)
        {
            flashColor = color;
            flashSeconds = flashLeft = Mathf.Max(0.01f, seconds);
        }

        // After Update of the scripts that set the status. Own timer: it stops when the floor is frozen
        private void LateUpdate()
        {
            if (isClean && flashLeft <= 0f && wanted == Vector4.zero) return;

            VisualConfig config = VisualConfig.Current;
            flashLeft = Mathf.Max(0f, flashLeft - Time.deltaTime);
            float step = Time.deltaTime / Mathf.Max(0.01f, config.statusFadeSeconds);
            for (int i = 0; i < 4; i++) status[i] = Mathf.MoveTowards(status[i], wanted[i], step);

            isClean = flashLeft <= 0f && status == Vector4.zero && wanted == Vector4.zero;
            if (isClean)
            {
                sprite.SetPropertyBlock(null); // back to the shared look
                return;
            }

            block ??= new MaterialPropertyBlock();
            block.Clear();
            block.SetVector(StatusId, status);
            // Full strength in the first half, then fades
            float flash = flashLeft > 0f ? Mathf.Clamp01(flashLeft / flashSeconds * 2f) * config.flashStrength : 0f;
            block.SetColor(FlashId, VfxSprites.WithAlpha(flashColor, flash));
            sprite.SetPropertyBlock(block);
        }
    }
}
