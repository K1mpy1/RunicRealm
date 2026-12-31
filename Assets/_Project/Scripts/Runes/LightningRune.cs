using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Archetype "strike from the sky": once per cooldown strikes projectileCount different living mobs within range.
    /// The hit is instant (no projectile). With Stats.radius it also hits everyone around the target.
    /// </summary>
    public class LightningRune : CooldownRune
    {
        [Tooltip("Visual bolt drawn from the sky down to the target")]
        [SerializeField] private LightningVisual visualPrefab;

        [Tooltip("Which mobs are struck")]
        [SerializeField] private MobTargeting targeting = MobTargeting.Random;

        [Tooltip("How high above the target the bolt starts, in units (cosmetic)")]
        [SerializeField] private float skyHeight = 8f;

        public override string CountLabel => Loc.T("targets", "целей");

        protected override bool TryActivate()
        {
            RuneLevelStats stats = Stats;
            List<Mob> targets = Mob.Find(transform.position, stats.range, Mathf.Max(1, stats.projectileCount), targeting);
            if (targets.Count == 0) return false;

            RuneHit hit = Hit(stats);
            foreach (Mob target in targets)
            {
                if (target == null || target.Health.IsDead) continue; // killed by the blast of the previous strike
                Vector2 targetPos = target.transform.position; // read first: the hit may destroy the mob

                if (visualPrefab != null)
                    Instantiate(visualPrefab, SpawnRoot).Show(targetPos + Vector2.up * skyHeight, targetPos, Data.color);

                if (stats.radius <= 0f)
                {
                    hit.Apply(target, transform.position);
                    continue;
                }
                BattleFx.Get().Explosion(targetPos, stats.radius, Data.color);
                foreach (Mob mob in Mob.FindNearest(targetPos, stats.radius, int.MaxValue)) hit.Apply(mob, targetPos);
            }
            return true;
        }
    }
}
