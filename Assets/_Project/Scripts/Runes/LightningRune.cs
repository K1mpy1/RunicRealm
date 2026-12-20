using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Archetype "lightning at a random enemy": once per cooldown strikes projectileCount
    /// different random living mobs within range. The hit is instant (no projectile).
    /// </summary>
    public class LightningRune : CooldownRune
    {
        [Tooltip("Visual bolt drawn from the sky down to the target")]
        [SerializeField] private LightningVisual visualPrefab;

        [Tooltip("How high above the target the bolt starts, in units (cosmetic)")]
        [SerializeField] private float skyHeight = 8f;

        public override string CountLabel => "целей";

        protected override bool TryActivate()
        {
            RuneLevelStats stats = Stats;
            List<Mob> candidates = Mob.FindNearest(transform.position, stats.range, int.MaxValue);
            if (candidates.Count == 0) return false;

            int strikes = Mathf.Min(Mathf.Max(1, stats.projectileCount), candidates.Count);
            var damage = new DamageInfo(stats.damage, source: Owner);

            for (int i = 0; i < strikes; i++)
            {
                // Partial shuffle: pick a random mob among those not struck yet
                int pick = Random.Range(i, candidates.Count);
                (candidates[i], candidates[pick]) = (candidates[pick], candidates[i]);

                Mob target = candidates[i];
                Vector2 targetPos = target.transform.position; // read first: the hit may destroy the mob

                if (visualPrefab != null)
                {
                    Instantiate(visualPrefab, SpawnRoot).Show(targetPos + Vector2.up * skyHeight, targetPos, Data.color);
                }
                target.Health.TakeDamage(damage);
            }
            return true;
        }
    }
}
