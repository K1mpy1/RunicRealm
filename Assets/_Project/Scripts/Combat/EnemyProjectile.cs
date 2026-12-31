using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// A mob's bullet. Flies straight, damages the first character it touches, disappears on walls
    /// and after its lifetime. Passes through mobs and pickups. Needs a trigger collider.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyProjectile : MonoBehaviour
    {
        private static readonly List<EnemyProjectile> active = new List<EnemyProjectile>();

        /// <summary>Bullets flying on the active floor (a frozen floor disables its own).</summary>
        public static IReadOnlyList<EnemyProjectile> Active => active;

        [Tooltip("Only objects with this tag take damage")]
        [SerializeField] private string targetTag = "Player";

        private Rigidbody2D body;
        private DamageInfo damage;
        private float timeLeft = 5f;
        private bool hasHit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => active.Clear();

        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);

        /// <summary>Stopped by a barrier: disappears without dealing damage.</summary>
        public void Block()
        {
            if (hasHit) return;
            hasHit = true;
            Destroy(gameObject);
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic; // moved by velocity, still reports triggers
            body.gravityScale = 0f;
        }

        public void Launch(Vector2 direction, float speed, float lifetime, DamageInfo damage)
        {
            this.damage = damage;
            timeLeft = Mathf.Max(0.05f, lifetime);
            body.linearVelocity = direction * speed;
            VfxSprites.DressProjectile(gameObject, TryGetComponent(out SpriteRenderer sprite) ? sprite.color : Color.red, 0.12f, danger: true);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        // Own timer instead of Destroy(go, delay): it stops when the floor is frozen
        private void Update()
        {
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f) Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (hasHit) return;

            if (other.CompareTag(targetTag) && other.TryGetComponent(out Health target))
            {
                hasHit = true;
                target.TakeDamage(damage);
                Destroy(gameObject);
            }
            else if (!other.isTrigger && other.attachedRigidbody == null)
            {
                // A static solid collider: an arena barrier
                hasHit = true;
                Destroy(gameObject);
            }
        }
    }
}
