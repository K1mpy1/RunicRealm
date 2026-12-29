using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// A character's shot. By default flies straight and hits the first mob it touches; the prefab may let it
    /// pierce, turn toward mobs or come back. Disappears after travelling its range. Needs a trigger collider.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Projectile : MonoBehaviour
    {
        private const float HomingRange = 9f;  // looks for a new target this far
        private const float CatchDistance = 0.6f;

        [Tooltip("How many mobs it flies through before it disappears (0 = stops at the first one)")]
        [Min(0)] [SerializeField] private int pierce;

        [Tooltip("Turns toward the target at this many degrees per second (0 = flies straight)")]
        [Min(0f)] [SerializeField] private float homingDegrees;

        [Tooltip("At the end of its range flies back to the character and may hit every mob once more")]
        [SerializeField] private bool returns;

        private readonly HashSet<Mob> alreadyHit = new HashSet<Mob>();
        private Rigidbody2D body;
        private RuneHit hit;
        private Color color;
        private Mob target;
        private float speed;
        private int hitsLeft = 1;
        private bool isReturning;
        private float timeLeft = 5f; // safety value until Launch sets the real lifetime

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            // Kinematic: moved by velocity, not pushed by anything, still reports triggers
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
        }

        /// <param name="target">Who a homing projectile turns to first; null = the nearest mob.</param>
        public void Launch(Vector2 direction, float speed, float range, RuneHit hit, Color color, Mob target = null)
        {
            this.hit = hit;
            this.color = color;
            this.speed = speed;
            this.target = target;
            hitsLeft = pierce + 1;
            VfxSprites.DressProjectile(gameObject, color, 0.16f);
            Fly(direction);

            float lifetime = speed > 0f ? range / speed : 0f;
            timeLeft = Mathf.Max(lifetime, 0.05f);
        }

        private void Fly(Vector2 direction)
        {
            body.linearVelocity = direction * speed;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        // Own timer instead of Destroy(go, delay): it stops when the floor is frozen (script disabled)
        private void Update()
        {
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f)
            {
                if (!returns || isReturning || hit.source == null)
                {
                    Destroy(gameObject);
                    return;
                }
                isReturning = true;
                alreadyHit.Clear();
                hitsLeft = pierce + 1;
                timeLeft = 4f; // enough to catch up with a running character
            }

            if (isReturning) ReturnToOwner();
            else if (homingDegrees > 0f) TurnToTarget();
        }

        private void ReturnToOwner()
        {
            Vector2 toOwner = hit.source != null ? (Vector2)hit.source.transform.position - body.position : Vector2.zero;
            if (toOwner.magnitude <= CatchDistance) Destroy(gameObject);
            else Fly(toOwner.normalized);
        }

        private void TurnToTarget()
        {
            if (target == null || target.Health.IsDead || alreadyHit.Contains(target))
            {
                target = null;
                foreach (Mob mob in Mob.FindNearest(body.position, HomingRange, int.MaxValue))
                {
                    if (alreadyHit.Contains(mob)) continue;
                    target = mob;
                    break;
                }
                if (target == null) return;
            }

            Vector2 toTarget = (Vector2)target.transform.position - body.position;
            if (toTarget.sqrMagnitude < 0.0001f) return;
            float now = Mathf.Atan2(body.linearVelocity.y, body.linearVelocity.x) * Mathf.Rad2Deg;
            float wanted = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;
            float angle = Mathf.MoveTowardsAngle(now, wanted, homingDegrees * Time.deltaTime) * Mathf.Deg2Rad;
            Fly(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (hitsLeft <= 0) return;
            if (!other.TryGetComponent(out Mob mob) || mob.Health.IsDead) return; // ignore player, walls, pickups
            if (!alreadyHit.Add(mob)) return;

            hitsLeft--;
            BattleFx.Get().Hit(transform.position, color);
            // The push goes along the flight, not away from the exact point of contact
            hit.Apply(mob, (Vector2)mob.transform.position - body.linearVelocity);

            // A returning projectile that ran out of hits still turns back
            if (hitsLeft <= 0 && returns && !isReturning) timeLeft = 0f;
            else if (hitsLeft <= 0) Destroy(gameObject);
        }
    }
}
