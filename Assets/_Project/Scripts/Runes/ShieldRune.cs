using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Archetype "shield": once per cooldown restores a shield of Stats.damage points that takes damage instead of HP
    /// (also from attacks that pierce dodge and resistance). A broken shield bursts: everyone within Stats.radius
    /// takes the shield's strength as damage.
    /// </summary>
    public class ShieldRune : CooldownRune
    {
        [Tooltip("Diameter of the shield around the character, units (cosmetic)")]
        [Min(0.5f)] [SerializeField] private float visualSize = 2.1f;

        private SpriteRenderer bubble;
        private Health health;
        private bool isBroken;

        public override string DamageLabel => Loc.T("strength", "прочность");

        protected override void OnInit()
        {
            base.OnInit();
            bubble = VfxSprites.Child("Shield", transform, VfxSprites.AuraDisc, Color.clear, 12, visualSize);
            bubble.sharedMaterial = VfxMaterials.Shield;
        }

        protected override void OnOwnerChanged(GameObject previous, GameObject current)
        {
            if (health != null)
            {
                health.ShieldBroken -= OnBroken;
                health.DropShield();
            }
            health = current != null ? current.GetComponent<Health>() : null;
            if (health != null) health.ShieldBroken += OnBroken;
        }

        private void OnBroken() => isBroken = true;

        protected override bool TryActivate()
        {
            if (health == null) return false;
            health.RaiseShield(Stats.damage);
            return true;
        }

        private void LateUpdate()
        {
            if (bubble == null || health == null) return;
            float full = Mathf.Max(1f, Stats.damage);
            float share = Mathf.Clamp01(health.Shield / full);
            bubble.color = VfxSprites.WithAlpha(Data.color, share > 0f ? Mathf.Lerp(0.25f, 0.7f, share) : 0f);

            if (!isBroken) return;
            isBroken = false;
            RuneLevelStats stats = Stats;
            Vector2 center = transform.position;
            BattleFx.Get().Explosion(center, stats.radius, Data.color);
            RuneHit hit = Hit(stats);
            foreach (Mob mob in Mob.FindNearest(center, stats.radius, int.MaxValue)) hit.Apply(mob, center);
        }
    }
}
