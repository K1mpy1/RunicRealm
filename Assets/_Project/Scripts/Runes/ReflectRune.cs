using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Archetype "reflection": stops enemy bullets within Stats.radius and answers each with an own projectile.
    /// Holds up to Stats.projectileCount charges; one comes back every Stats.cooldown.
    /// </summary>
    public class ReflectRune : AuraRune
    {
        [Tooltip("What flies back instead of the stopped bullet")]
        [SerializeField] private Projectile projectilePrefab;

        private readonly List<EnemyProjectile> bullets = new List<EnemyProjectile>();
        private SpriteRenderer disc;
        private int charges;
        private float chargeTimer;

        public override string CountLabel => "зарядов";
        public override string CooldownLabel => "заряд раз в";

        protected override void OnInit()
        {
            disc = VfxSprites.Child("Mirror", transform, VfxSprites.Ring, Color.clear, 3);
            charges = Mathf.Max(1, Stats.projectileCount);
        }

        protected override void UpdateAura(float deltaTime)
        {
            RuneLevelStats stats = Stats;
            int max = Mathf.Max(1, stats.projectileCount);
            if (charges < max && (chargeTimer -= deltaTime) <= 0f)
            {
                charges++;
                chargeTimer = stats.cooldown;
            }

            disc.transform.localScale = Vector3.one * (stats.radius * 2f / VfxSprites.RingLine);
            disc.color = VfxSprites.WithAlpha(Data.color, 0.08f + 0.3f * charges / max);
            if (charges <= 0) return;

            // A copy: a stopped bullet leaves the list
            bullets.Clear();
            bullets.AddRange(EnemyProjectile.Active);
            Vector2 center = transform.position;
            foreach (EnemyProjectile bullet in bullets)
            {
                if (charges <= 0) break;
                if (bullet == null) continue;
                Vector2 at = bullet.transform.position;
                if ((at - center).magnitude > stats.radius) continue;

                if (charges == max) chargeTimer = stats.cooldown;
                charges--;
                BattleFx.Get().Hit(at, Data.color, 5);
                Vector2 back = (at - center).normalized; // nobody to aim at: simply away from the character
                bullet.Block();

                if (projectilePrefab == null) continue;
                List<Mob> targets = Mob.FindNearest(at, stats.range, 1);
                Mob target = targets.Count > 0 ? targets[0] : null;
                if (target != null) back = ((Vector2)target.transform.position - at).normalized;
                Instantiate(projectilePrefab, at, Quaternion.identity, SpawnRoot)
                    .Launch(back, stats.projectileSpeed, stats.range, Hit(stats), Data.color, target);
            }
        }
    }
}
