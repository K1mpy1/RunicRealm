using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Archetype "wall": once per cooldown raises a wall (RuneWall) between the character and the nearest mob for
    /// Stats.effectSeconds. Stats.radius = half of its length. Extra walls (Stats.projectileCount) close other sides.
    /// </summary>
    public class WallRune : CooldownRune
    {
        [Tooltip("The wall itself")]
        [SerializeField] private RuneWall wallPrefab;

        [Tooltip("How far from the character it stands, units")]
        [Min(0.5f)] [SerializeField] private float distance = 2.6f;

        public override string CountLabel => Loc.T("walls", "стен");
        public override string EffectLabel => Loc.T("stands", "стоит");

        protected override bool TryActivate()
        {
            if (wallPrefab == null) return false;
            RuneLevelStats stats = Stats;
            Vector2 origin = transform.position;
            List<Mob> nearest = Mob.FindNearest(origin, stats.range, 1);
            if (nearest.Count == 0) return false;

            Vector2 toMob = ((Vector2)nearest[0].transform.position - origin).normalized;
            if (toMob == Vector2.zero) toMob = Vector2.right;
            int count = Mathf.Max(1, stats.projectileCount);
            for (int i = 0; i < count; i++)
            {
                Vector2 outward = Quaternion.Euler(0f, 0f, i * 360f / count) * toMob;
                Instantiate(wallPrefab, origin + outward * distance, Quaternion.identity, SpawnRoot)
                    .Init(Hit(stats), outward, stats.radius, stats.effectSeconds, stats.pushSpeed, Data.color);
            }
            return true;
        }
    }
}
