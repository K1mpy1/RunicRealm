using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Archetype "damage aura": always active around the character. Every Stats.cooldown seconds
    /// damages every living mob within Stats.radius. The visual circle follows the radius.
    /// </summary>
    public class DamageAuraRune : AuraRune
    {
        [Tooltip("Child object with a 1-unit circle sprite; scaled to the aura diameter")]
        [SerializeField] private Transform visual;

        private float tickTimer;

        protected override void OnInit() => UpdateVisual();

        protected override void OnLevelChanged() => UpdateVisual();

        protected override void UpdateAura(float deltaTime)
        {
            tickTimer -= deltaTime;
            if (tickTimer > 0f) return;
            tickTimer = Stats.cooldown;

            var damage = new DamageInfo(Stats.damage, source: Owner);
            foreach (Mob mob in Mob.FindNearest(transform.position, Stats.radius, int.MaxValue))
            {
                mob.Health.TakeDamage(damage);
            }
        }

        private void UpdateVisual()
        {
            if (visual != null) visual.localScale = Vector3.one * (Stats.radius * 2f);
        }
    }
}
