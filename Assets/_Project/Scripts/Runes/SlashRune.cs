using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Archetype "melee blow": hits everyone in front, toward the nearest mob, up to Stats.range away.
    /// Stats.radius = half width of a straight thrust; 0 = a wide slash of arcDegrees instead.
    /// Extra blows (Stats.projectileCount) go at the nearest mobs that were not hit yet.
    /// </summary>
    public class SlashRune : CooldownRune
    {
        [Tooltip("Width of the slash, degrees (not used by a thrust, i.e. when the rune has a radius)")]
        [Range(10f, 360f)] [SerializeField] private float arcDegrees = 100f;

        [Tooltip("How long the blow is visible, seconds")]
        [Min(0.02f)] [SerializeField] private float showSeconds = 0.18f;

        public override string CountLabel => Loc.T("strikes", "ударов");

        protected override bool TryActivate()
        {
            RuneLevelStats stats = Stats;
            Vector2 origin = transform.position;
            List<Mob> mobs = Mob.FindNearest(origin, stats.range + 2f, int.MaxValue); // + big bodies that reach into the range
            mobs.RemoveAll(mob => Distance(mob, origin) > stats.range);
            if (mobs.Count == 0) return false;

            RuneHit hit = Hit(stats);
            var struck = new HashSet<Mob>();
            for (int i = 0; i < Mathf.Max(1, stats.projectileCount); i++)
            {
                Mob target = mobs.Find(mob => mob != null && !mob.Health.IsDead && !struck.Contains(mob));
                if (target == null)
                {
                    // Everyone has been hit: the extra blows go at the same mobs again
                    struck.Clear();
                    target = mobs.Find(mob => mob != null && !mob.Health.IsDead);
                    if (target == null) break;
                }

                Vector2 direction = ((Vector2)target.transform.position - origin).normalized;
                if (direction == Vector2.zero) direction = Vector2.right;
                Show(origin, direction, stats);
                foreach (Mob mob in mobs)
                {
                    if (mob == null || mob.Health.IsDead || !IsHit(mob, origin, direction, stats)) continue;
                    struck.Add(mob);
                    hit.Apply(mob, origin);
                }
                struck.Add(target);
            }
            return true;
        }

        private static float Distance(Mob mob, Vector2 origin) =>
            ((Vector2)mob.transform.position - origin).magnitude - mob.Data.size * 0.5f;

        private bool IsHit(Mob mob, Vector2 origin, Vector2 direction, RuneLevelStats stats)
        {
            Vector2 offset = (Vector2)mob.transform.position - origin;
            float body = mob.Data.size * 0.5f;
            if (stats.radius > 0f)
            {
                float along = Vector2.Dot(offset, direction), side = Mathf.Abs(Vector2.Dot(offset, Vector2.Perpendicular(direction)));
                return along >= -body && along <= stats.range + body && side <= stats.radius + body;
            }
            // Touching the character counts from any side: there is no angle to miss by
            return offset.magnitude <= body + 0.5f || Vector2.Angle(direction, offset) <= arcDegrees * 0.5f;
        }

        private void Show(Vector2 origin, Vector2 direction, RuneLevelStats stats)
        {
            Color color = Color.Lerp(Data.color, Color.white, 0.3f);
            if (stats.radius > 0f)
            {
                FlashSprite.Show(SpawnRoot, VfxSprites.Spark, origin + direction * (stats.range * 0.5f), direction,
                    new Vector2(stats.range * 1.15f, stats.radius * 5f), color, showSeconds);
                return;
            }
            // The barrier sprite is an arc of a fixed width: a wide slash is made of several of them
            int parts = Mathf.Max(1, Mathf.CeilToInt(arcDegrees / (VfxSprites.BarrierHalfArc * 2f)));
            for (int i = 0; i < parts; i++)
            {
                float turn = ((i + 0.5f) / parts - 0.5f) * arcDegrees;
                FlashSprite.Show(SpawnRoot, VfxSprites.Barrier, origin, Quaternion.Euler(0f, 0f, turn) * direction,
                    Vector2.one * (stats.range * 2f), color, showSeconds);
            }
        }
    }
}
