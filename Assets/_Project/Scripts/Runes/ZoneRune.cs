using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Archetype "zone on the ground": once per cooldown leaves Stats.projectileCount zones (RuneZone) of Stats.radius
    /// for Stats.effectSeconds, under mobs or under the character. Stats.damage = one tick of the zone,
    /// Stats.pushSpeed = how fast it pulls mobs in. Under the character + "recharges by running" = a trail.
    /// </summary>
    public class ZoneRune : CooldownRune
    {
        [Tooltip("What is left on the ground")]
        [SerializeField] private RuneZone zonePrefab;

        [Tooltip("Under the character (trails, mines) instead of under mobs")]
        [SerializeField] private bool underCharacter;

        [Tooltip("Under which mobs the zones appear")]
        [SerializeField] private MobTargeting targeting = MobTargeting.Random;

        [Tooltip("Under the character: extra zones are scattered this far around, units")]
        [Min(0f)] [SerializeField] private float scatter = 2.5f;

        // A trail is always one zone per step: more of them on the same spot would mean nothing
        public override string CountLabel => underCharacter && scatter <= 0f ? null : Loc.T("zones", "зон");

        protected override bool TryActivate()
        {
            if (zonePrefab == null) return false;
            RuneLevelStats stats = Stats;
            Vector2 origin = transform.position;

            if (underCharacter)
            {
                int count = scatter <= 0f ? 1 : Mathf.Max(1, stats.projectileCount);
                float turn = Random.value * 360f;
                for (int i = 0; i < count; i++)
                {
                    Vector2 around = Quaternion.Euler(0f, 0f, turn + i * 360f / count) * Vector2.right * scatter;
                    Place(count == 1 ? origin : origin + around, stats);
                }
                return true;
            }

            List<Mob> targets = Mob.Find(origin, stats.range, Mathf.Max(1, stats.projectileCount), targeting);
            foreach (Mob mob in targets) Place(mob.transform.position, stats);
            return targets.Count > 0;
        }

        private void Place(Vector2 point, RuneLevelStats stats) =>
            Instantiate(zonePrefab, point, Quaternion.identity, SpawnRoot)
                .Init(Hit(stats), stats.radius, stats.effectSeconds, stats.pushSpeed, Data.color, Data.Element);
    }
}
