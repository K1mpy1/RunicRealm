using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Archetype "reflection": when it is charged, stops the first enemy bullet within Stats.radius and answers with an own
    /// projectile. Then it charges for Stats.cooldown, and the bullets fly through.
    /// </summary>
    public class ReflectRune : AuraRune
    {
        private const float ReadyAlpha = 0.5f;

        [Tooltip("What flies back instead of the stopped bullet")]
        [SerializeField] private Projectile projectilePrefab;

        public override string CooldownLabel => Loc.T("reflects a bullet every", "отражает пулю раз в");

        private SpriteRenderer disc;
        private float readyIn;

        protected override void OnInit() => disc = VfxSprites.Child("Mirror", transform, VfxSprites.Ring, Color.clear, 3);

        protected override void UpdateAura(float deltaTime)
        {
            RuneLevelStats stats = Stats;
            Vector2 center = transform.position;
            if (readyIn > 0f)
            {
                readyIn -= deltaTime;
                if (readyIn <= 0f) BattleFx.Get().Ring(center, stats.radius, Data.color, 0.25f); // charged again
            }

            // Bright = ready; while it charges the ring is barely visible and slowly comes back
            float charge = Mathf.Clamp01(1f - readyIn / Mathf.Max(0.05f, stats.cooldown));
            disc.transform.localScale = Vector3.one * (stats.radius * 2f / VfxSprites.RingLine);
            disc.color = VfxSprites.WithAlpha(Data.color, readyIn <= 0f ? ReadyAlpha : Mathf.Lerp(0.04f, 0.16f, charge));
            if (readyIn > 0f) return;

            EnemyProjectile bullet = ClosestBullet(center, stats.radius);
            if (bullet == null) return;

            readyIn = stats.cooldown;
            Vector2 at = bullet.transform.position;
            Vector2 back = (at - center).normalized; // nobody to aim at: simply away from the character
            BattleFx.Get().Hit(at, Data.color, 5);
            bullet.Block();

            if (projectilePrefab == null) return;
            List<Mob> targets = Mob.FindNearest(at, stats.range, 1);
            Mob target = targets.Count > 0 ? targets[0] : null;
            if (target != null) back = ((Vector2)target.transform.position - at).normalized;
            Instantiate(projectilePrefab, at, Quaternion.identity, SpawnRoot)
                .Launch(back, stats.projectileSpeed, stats.range, Hit(stats), Data.color, target);
        }

        private static EnemyProjectile ClosestBullet(Vector2 center, float radius)
        {
            EnemyProjectile closest = null;
            float best = radius;
            foreach (EnemyProjectile bullet in EnemyProjectile.Active)
            {
                if (bullet == null) continue;
                float distance = ((Vector2)bullet.transform.position - center).magnitude;
                if (distance > best) continue;
                best = distance;
                closest = bullet;
            }
            return closest;
        }
    }
}
