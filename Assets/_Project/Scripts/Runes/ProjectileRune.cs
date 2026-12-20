using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Archetype "projectile at the nearest enemy": once per cooldown fires projectileCount projectiles
    /// at the nearest living mobs within range (one per target; extra projectiles reuse targets).
    /// </summary>
    public class ProjectileRune : CooldownRune
    {
        [Tooltip("What is fired (visual, collider, hit logic)")]
        [SerializeField] private Projectile projectilePrefab;

        public override string CountLabel => "снарядов";

        protected override bool TryActivate()
        {
            if (projectilePrefab == null) return false;

            RuneLevelStats stats = Stats;
            Vector2 origin = transform.position;
            var targets = Mob.FindNearest(origin, stats.range, stats.projectileCount);
            if (targets.Count == 0) return false;

            var damage = new DamageInfo(stats.damage, source: Owner);
            for (int i = 0; i < stats.projectileCount; i++)
            {
                Vector2 toTarget = (Vector2)targets[i % targets.Count].transform.position - origin;
                Projectile projectile = Instantiate(projectilePrefab, origin, Quaternion.identity, SpawnRoot);
                projectile.Launch(toTarget.normalized, stats.projectileSpeed, stats.range, damage, Data.color);
            }
            return true;
        }
    }
}
