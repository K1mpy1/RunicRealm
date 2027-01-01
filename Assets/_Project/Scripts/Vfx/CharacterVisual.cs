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
        private static readonly Color ProtectedColor = new Color(0.8f, 0.95f, 1f, 0.55f), HardenedColor = new Color(0.95f, 0.75f, 0.45f, 0.75f);

        private Health health;
        private SpriteRenderer glow, circle, sign, protection;
        private BodyFx look;
        private StatusEffects statuses;

        /// <summary>Creates the parts on the first call and repaints them for the given character.</summary>
        public void Show(CharacterData data)
        {
            if (glow == null) Build();
            glow.color = VfxSprites.WithAlpha(data.color, 0.3f);
            circle.color = VfxSprites.WithAlpha(data.color, 0.5f);
            sign.sprite = UiKit.Glyph(data);

            // A drawn picture replaces the figure with the sign and keeps its own colors
            bool drawn = data.sprite != null;
            var body = GetComponent<SpriteRenderer>();
            body.sprite = drawn ? data.sprite : VfxSprites.Body(BodyShape.Octagon);
            sign.enabled = !drawn;
            if (drawn && !TryGetComponent(out SpriteFacing _)) gameObject.AddComponent<SpriteFacing>();
        }

        private void Build()
        {
            var sprite = GetComponent<SpriteRenderer>();

            VfxSprites.Child("Shadow", transform, VfxSprites.Shadow, new Color(0f, 0f, 0f, 0.5f), 1, 1.25f)
                .transform.localPosition = new Vector3(0f, -0.4f, 0f);
            glow = VfxSprites.Child("Glow", transform, VfxSprites.Glow, Color.white, 2, 3.4f);
            circle = VfxSprites.Child("Circle", transform, VfxSprites.MagicCircle, Color.white, 2, 1.7f);
            sign = VfxSprites.Child("Sign", transform, null, new Color(0f, 0f, 0f, 0.65f), sprite.sortingOrder + 1, 0.42f);

            protection = VfxSprites.Child("Protection", transform, VfxSprites.AuraDisc, ProtectedColor, 12, 2.3f);
            protection.sharedMaterial = VfxMaterials.Shield;
            protection.enabled = false;

            look = BodyFx.Of(gameObject);
            sprite.sharedMaterial = VfxMaterials.Hero;
            statuses = GetComponent<StatusEffects>();

            health = GetComponent<Health>();
            health.Damaged += OnDamaged;
            health.Dodged += OnDodged;
        }

        private void Update()
        {
            if (circle != null) circle.transform.Rotate(0f, 0f, 25f * Time.deltaTime);
            if (protection != null)
            {
                protection.enabled = health.IsProtected || health.IsHardened;
                protection.color = health.IsHardened ? HardenedColor : ProtectedColor;
            }
            if (look == null || statuses == null) return;

            bool weakened = statuses.DamageMultiplier < 1f; // void slows too, but it must not look like frost
            bool frozen = statuses.IsSlowed && !weakened;  // ice hurts over time too, but it is not a fire
            look.SetStatus(frozen, statuses.IsBurning && !frozen, statuses.IsStunned, weakened);
        }

        private void OnDamaged(float amount)
        {
            BattleFx fx = BattleFx.Get();
            fx.Damage(transform.position, amount, new Color(1f, 0.35f, 0.35f), 1.25f);
            fx.CharacterHurt(health.Max > 0f ? amount / health.Max : 0f);
        }

        private void OnDodged() => BattleFx.Get().Text(transform.position, Loc.T("dodged", "уклонение"), new Color(0.75f, 0.9f, 1f), 0.8f);
    }
}
