using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Archetype "chain": strikes the nearest mob within Stats.range and jumps from mob to mob, up to
    /// Stats.projectileCount of them, each next one within Stats.radius of the previous.
    /// </summary>
    public class ChainRune : CooldownRune
    {
        [Tooltip("The bolt drawn between two mobs")]
        [SerializeField] private LightningVisual visualPrefab;

        public override string CountLabel => Loc.T("targets in the chain", "целей в цепи");

        protected override bool TryActivate()
        {
            RuneLevelStats stats = Stats;
            Vector2 from = transform.position;
            List<Mob> first = Mob.FindNearest(from, stats.range, 1);
            if (first.Count == 0) return false;

            RuneHit hit = Hit(stats);
            var struck = new HashSet<Mob>();
            Mob next = first[0];
            for (int i = 0; i < Mathf.Max(1, stats.projectileCount) && next != null; i++)
            {
                Vector2 at = next.transform.position; // read first: the hit may destroy the mob
                if (visualPrefab != null) Instantiate(visualPrefab, SpawnRoot).Show(from, at, Data.color);
                struck.Add(next);
                hit.Apply(next, from);

                from = at;
                next = Mob.FindNearest(from, stats.radius, int.MaxValue).Find(mob => !struck.Contains(mob));
            }
            return true;
        }
    }
}
