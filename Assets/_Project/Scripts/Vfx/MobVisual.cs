using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Look of a mob: a plain figure whose shape depends on what the mob does, a shadow,
    /// and effects when it is hit or dies. Added by Mob.Init; only the sprites change, the collider stays the same.
    /// </summary>
    [RequireComponent(typeof(Mob), typeof(SpriteRenderer))]
    public class MobVisual : MonoBehaviour
    {
        private Mob mob;
        private Color color;

        /// <param name="picture">Drawn picture of the mob; null = a figure made in code.</param>
        /// <param name="bodyColor">Color of the effects around the mob.</param>
        public void Init(Mob owner, Sprite picture, Color bodyColor)
        {
            mob = owner;
            color = bodyColor;
            var sprite = GetComponent<SpriteRenderer>();
            sprite.sprite = picture != null ? picture : VfxSprites.Body(ShapeOf(gameObject));
            if (picture != null) gameObject.AddComponent<SpriteFacing>();
            BodyFx.Of(gameObject);

            SpriteRenderer shadow = VfxSprites.Child("Shadow", transform, VfxSprites.Shadow, new Color(0f, 0f, 0f, 0.45f), 1, 1.15f);
            shadow.transform.localPosition = new Vector3(0f, -0.38f, 0f);
            if (TryGetComponent(out BossPhases _))
                VfxSprites.Child("Boss Glow", transform, VfxSprites.Glow, VfxSprites.WithAlpha(color, 0.24f), sprite.sortingOrder - 1, 2.4f);

            mob.Health.Damaged += OnDamaged;
            mob.Health.Died += OnDied;
        }

        private static BodyShape ShapeOf(GameObject mob)
        {
            if (mob.TryGetComponent(out BossPhases _)) return BodyShape.Star;
            if (mob.TryGetComponent(out DashMovement _)) return BodyShape.Diamond;
            if (mob.TryGetComponent(out SpellCasterAttack _) || mob.TryGetComponent(out RuneThrower _)
                || mob.TryGetComponent(out WallCaster _)) return BodyShape.Hex;
            return mob.TryGetComponent(out ShooterAttack _) ? BodyShape.Square : BodyShape.Octagon;
        }

        private void OnDamaged(float amount)
        {
            // Hits that take a big part of the HP get bigger numbers
            float share = mob.Health.Max > 0f ? amount / mob.Health.Max : 0f;
            BattleFx.Get().Damage(transform.position, amount, new Color(1f, 0.95f, 0.75f), Mathf.Lerp(0.9f, 1.4f, share));
        }

        private void OnDied()
        {
            DeathSmoke.Show(GetComponent<SpriteRenderer>());
            BattleFx.Get().Death(transform.position, color, transform.localScale.x);
        }
    }
}
