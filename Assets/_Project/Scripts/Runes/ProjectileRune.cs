using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Archetype "projectile": once per cooldown fires projectileCount projectiles at living mobs within range
    /// (one per target; extra projectiles reuse targets), or evenly in all directions.
    /// How a projectile flies (straight, piercing, homing, returning) is set on its prefab.
    /// </summary>
    public class ProjectileRune : CooldownRune
    {
        [Tooltip("What is fired (visual, collider, hit logic)")]
        [SerializeField] private Projectile projectilePrefab;

        [Tooltip("Which mobs are shot at")]
        [SerializeField] private MobTargeting targeting = MobTargeting.Nearest;

        [Tooltip("Fires evenly in all directions instead of aiming (still waits for a mob within range)")]
        [SerializeField] private bool allDirections;

        [Tooltip("Several shots at the same target fly side by side, this far apart (units)")]
        [Min(0f)] [SerializeField] private float parallelGap = 0.4f;

        public override string CountLabel => Loc.T("projectiles", "снарядов");

        protected override bool TryActivate()
        {
            if (projectilePrefab == null) return false;

            RuneLevelStats stats = Stats;
            Vector2 origin = transform.position;
            int count = Mathf.Max(1, stats.projectileCount);
            List<Mob> targets = Mob.Find(origin, stats.range, count, targeting);
            if (targets.Count == 0) return false;

            RuneHit hit = Hit(stats);
            if (allDirections)
            {
                Vector2 first = targets[0].transform.position;
                float start = Mathf.Atan2(first.y - origin.y, first.x - origin.x) * Mathf.Rad2Deg; // one of them flies at a mob
                for (int i = 0; i < count; i++) Fire(origin, Quaternion.Euler(0f, 0f, start + i * 360f / count) * Vector2.right, stats, hit, null);
                return true;
            }

            for (int i = 0; i < count; i++)
            {
                Mob target = targets[i % targets.Count];
                Vector2 direction = ((Vector2)target.transform.position - origin).normalized;
                // 0 for the first shot at a target, then one step to the left, one to the right, two to the left...
                int repeat = i / targets.Count;
                float offset = (repeat + 1) / 2 * (repeat % 2 == 0 ? 1f : -1f) * parallelGap;
                Fire(origin + Vector2.Perpendicular(direction) * offset, direction, stats, hit, target);
            }
            return true;
        }

        private void Fire(Vector2 from, Vector2 direction, RuneLevelStats stats, RuneHit hit, Mob target)
        {
            Projectile projectile = Instantiate(projectilePrefab, from, Quaternion.identity, SpawnRoot);
            projectile.Launch(direction, stats.projectileSpeed, stats.range, hit, Data.color, target);
        }
    }
}
