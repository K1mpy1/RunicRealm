using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Fires bullets (one, a fan or a ring) at the target's current position (or ahead of it: leadFactor) at a fixed interval, while within
    /// maxFireDistance. Reusable attack component; combine with any movement. Configured by Mob.Init().
    /// </summary>
    public class ShooterAttack : MonoBehaviour
    {
        private Transform target;
        private ShooterSettings settings = new ShooterSettings();
        private float damage;
        private bool ignoresDodge;
        private bool ignoresResistance;
        private float nextShotIn;

        public void Configure(Transform target, ShooterSettings settings, float strength,
            bool ignoresDodge, bool ignoresResistance)
        {
            this.target = target;
            this.settings = settings ?? new ShooterSettings();
            this.damage = this.settings.bulletDamage * strength;
            this.ignoresDodge = ignoresDodge;
            this.ignoresResistance = ignoresResistance;

            // Random first shot, so a group does not fire in sync
            nextShotIn = Random.Range(0.2f, 1f) * this.settings.fireInterval;
        }

        private void Update()
        {
            if (target == null || settings.projectilePrefab == null) return;

            nextShotIn -= Time.deltaTime;
            if (nextShotIn > 0f) return;

            Vector2 toTarget = (Vector2)target.position - (Vector2)transform.position;
            if (toTarget.sqrMagnitude > settings.maxFireDistance * settings.maxFireDistance) return; // keep the shot ready

            nextShotIn = settings.fireInterval;
            Vector2 aim = Aim(toTarget);

            // One bullet straight at the player, or a fan of bullets centered on the player
            int count = Mathf.Max(1, settings.bulletsPerShot);
            bool ring = settings.spreadDegrees >= 359f;
            float step = count > 1 ? settings.spreadDegrees / (ring ? count : count - 1) : 0f;
            float start = count > 1 && !ring ? -settings.spreadDegrees / 2f : 0f;
            var info = new DamageInfo(damage, ignoresDodge, ignoresResistance, gameObject);

            for (int i = 0; i < count; i++)
            {
                Vector2 direction = Quaternion.Euler(0f, 0f, start + step * i) * aim;
                // Bullets belong to the mob's floor, so they freeze together with it
                EnemyProjectile bullet = Instantiate(settings.projectilePrefab, transform.position, Quaternion.identity, transform.parent);
                bullet.Launch(direction, settings.bulletSpeed, settings.bulletLifetime, info);
            }
        }

        /// <summary>Shot direction. With a lead the bullet meets a player who keeps running the same way.</summary>
        private Vector2 Aim(Vector2 toTarget)
        {
            if (settings.leadFactor <= 0f || !target.TryGetComponent(out Rigidbody2D targetBody)) return toTarget.normalized;

            // Two steps are enough: the flight time to the first guess, then to the corrected one
            Vector2 velocity = targetBody.linearVelocity * settings.leadFactor;
            Vector2 aim = toTarget;
            for (int i = 0; i < 2; i++) aim = toTarget + velocity * (aim.magnitude / settings.bulletSpeed);
            return aim.sqrMagnitude > 0.01f ? aim.normalized : toTarget.normalized;
        }
    }
}
