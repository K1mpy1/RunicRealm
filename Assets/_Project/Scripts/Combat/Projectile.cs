using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Flies in a straight line and damages the first mob it touches, then disappears.
    /// Also disappears after travelling its range. Needs a trigger collider.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Projectile : MonoBehaviour
    {
        private Rigidbody2D body;
        private DamageInfo damage;
        private bool hasHit;
        private float timeLeft = 5f; // safety value until Launch sets the real lifetime

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            // Kinematic: moved by velocity, not pushed by anything, still reports triggers
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
        }

        private Color color;

        public void Launch(Vector2 direction, float speed, float range, DamageInfo damage, Color color)
        {
            this.damage = damage;
            this.color = color;
            VfxSprites.DressProjectile(gameObject, color, 0.16f);
            body.linearVelocity = direction * speed;

            // Face the flight direction (matters once projectiles get non-round sprites)
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);

            float lifetime = speed > 0f ? range / speed : 0f;
            timeLeft = Mathf.Max(lifetime, 0.05f);
        }

        // Own timer instead of Destroy(go, delay): it stops when the floor is frozen (script disabled)
        private void Update()
        {
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f) Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (hasHit) return;
            if (!other.TryGetComponent(out Mob mob) || mob.Health.IsDead) return; // ignore player, walls, pickups

            hasHit = true;
            BattleFx.Get().Hit(transform.position, color);
            mob.Health.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}
