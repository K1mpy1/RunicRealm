using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Archetype "burst": once per cooldown hits everyone within Stats.radius around the character.
    /// Waits for a mob to come close, so the blow is not wasted.
    /// </summary>
    public class BurstRune : CooldownRune
    {
        [Tooltip("Stones fly up around the character (earthquake)")]
        [SerializeField] private bool stones;

        [Tooltip("Strength of the screen shake (cosmetic)")]
        [Min(0f)] [SerializeField] private float shake = 0.05f;

        protected override bool TryActivate()
        {
            RuneLevelStats stats = Stats;
            Vector2 center = transform.position;
            List<Mob> mobs = Mob.FindNearest(center, stats.radius, int.MaxValue);
            if (mobs.Count == 0) return false;

            BattleFx fx = BattleFx.Get();
            fx.Ring(center, stats.radius, Data.color, 0.4f);
            fx.Ring(center, stats.radius * 0.65f, VfxSprites.WithAlpha(Data.color, 0.5f), 0.5f);
            if (stones) fx.StoneBurst(center, stats.radius, Data.color, Mathf.RoundToInt(6f + stats.radius * 3f));
            else fx.Sparks(center, Data.color, 14, stats.radius * 5f, 0.32f);
            fx.Shake(shake);

            RuneHit hit = Hit(stats);
            foreach (Mob mob in mobs) hit.Apply(mob, center);
            return true;
        }
    }
}
