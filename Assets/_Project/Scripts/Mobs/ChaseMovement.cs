using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Moves straight toward the target without pauses. Reusable movement component for mobs.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class ChaseMovement : MonoBehaviour
    {
        private Rigidbody2D body;
        private Transform target;
        private float speed;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
        }

        public void Configure(Transform target, float speed)
        {
            this.target = target;
            this.speed = speed;
        }

        private void FixedUpdate()
        {
            if (target == null)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 toTarget = (Vector2)target.position - body.position;
            body.linearVelocity = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized * speed : Vector2.zero;
        }
    }
}
