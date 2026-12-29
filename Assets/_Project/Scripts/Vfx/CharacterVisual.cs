using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Look of a character: a plain body with the sign of the class, a glow and a turning circle in the character's color,
    /// and effects when the character is hit or dodges. Added by PlayerController.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(SpriteRenderer))]
    public class CharacterVisual : MonoBehaviour
    {
        private Health health;
        private SpriteRenderer glow, circle, sign, protection;

        /// <summary>Creates the parts on the first call and repaints them for the given character.</summary>
        public void Show(CharacterData data)
        {
            if (glow == null) Build();
            glow.color = VfxSprites.WithAlpha(data.color, 0.35f);
            circle.color = VfxSprites.WithAlpha(data.color, 0.55f);
            sign.sprite = UiKit.Glyph(data);
        }

        private void Build()
        {
            var sprite = GetComponent<SpriteRenderer>();
            sprite.sprite = VfxSprites.Body(BodyShape.Octagon);

            VfxSprites.Child("Shadow", transform, VfxSprites.Shadow, new Color(0f, 0f, 0f, 0.5f), 1, 1.25f)
                .transform.localPosition = new Vector3(0f, -0.4f, 0f);
            glow = VfxSprites.Child("Glow", transform, VfxSprites.Glow, Color.white, 2, 3.4f);
            circle = VfxSprites.Child("Circle", transform, VfxSprites.MagicCircle, Color.white, 2, 1.7f);
            sign = VfxSprites.Child("Sign", transform, null, new Color(0f, 0f, 0f, 0.65f), sprite.sortingOrder + 1, 0.42f);

            protection = VfxSprites.Child("Protection", transform, VfxSprites.AuraDisc, new Color(0.8f, 0.95f, 1f, 0.75f), 12, 2.3f);
            protection.enabled = false;

            health = GetComponent<Health>();
            health.Damaged += OnDamaged;
            health.Dodged += OnDodged;
        }

        private void Update()
        {
            if (circle != null) circle.transform.Rotate(0f, 0f, 25f * Time.deltaTime);
            if (protection != null) protection.enabled = health.IsProtected;
        }

        private void OnDamaged(float amount)
        {
            BattleFx fx = BattleFx.Get();
            fx.Damage(transform.position, amount, new Color(1f, 0.35f, 0.35f), 1.25f);
            fx.CharacterHurt(health.Max > 0f ? amount / health.Max : 0f);
        }

        private void OnDodged() => BattleFx.Get().Text(transform.position, "уклонение", new Color(0.75f, 0.9f, 1f), 0.8f);
    }
}
