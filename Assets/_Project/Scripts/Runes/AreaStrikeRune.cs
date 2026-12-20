using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Archetype "strike at an area": once per cooldown throws Stats.projectileCount balls at random mobs within
    /// Stats.range. A ball flies over the others' heads to its landing point and explodes there,
    /// damaging everyone within Stats.radius.
    /// </summary>
    public class AreaStrikeRune : CooldownRune
    {
        [Tooltip("What is thrown (visual and explosion)")]
        [SerializeField] private AreaProjectile projectilePrefab;

        public override string CountLabel => "фаерболов";

        protected override bool TryActivate()
        {
            if (projectilePrefab == null) return false;

            RuneLevelStats stats = Stats;
            Vector2 origin = transform.position;
            List<Mob> candidates = Mob.FindNearest(origin, stats.range, int.MaxValue);
            if (candidates.Count == 0) return false;

            var damage = new DamageInfo(stats.damage, source: Owner);
            for (int i = 0; i < Mathf.Max(1, stats.projectileCount); i++)
            {
                // Different mobs while there are enough of them
                int pick = i < candidates.Count ? Random.Range(i, candidates.Count) : Random.Range(0, candidates.Count);
                if (i < candidates.Count) (candidates[i], candidates[pick]) = (candidates[pick], candidates[i]);
                Mob target = candidates[i < candidates.Count ? i : pick];

                AreaProjectile ball = Instantiate(projectilePrefab, origin, Quaternion.identity, SpawnRoot);
                ball.Launch(origin, Lead(origin, target, stats.projectileSpeed), stats.projectileSpeed, stats.radius, damage, Data.color);
            }
            return true;
        }

        /// <summary>Where the mob will be when the ball arrives, so moving mobs are not simply missed.</summary>
        private static Vector2 Lead(Vector2 origin, Mob mob, float speed)
        {
            Vector2 position = mob.transform.position;
            if (speed <= 0f || !mob.TryGetComponent(out Rigidbody2D body)) return position;
            return position + body.linearVelocity * (Vector2.Distance(origin, position) / speed);
        }
    }
}
