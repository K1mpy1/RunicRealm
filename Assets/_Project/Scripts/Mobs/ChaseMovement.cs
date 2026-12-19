using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Moves straight toward the target without pauses. Reusable movement component for mobs.
    /// With a keep distance (ranged mobs, mages) it stops coming closer at that distance and backs off
    /// when the target comes nearer, so it keeps shooting / casting from range.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class ChaseMovement : MonoBehaviour
    {
        [Tooltip("Within ± this many units of the keep distance the mob stands still (no jitter)")]
        [Min(0f)] [SerializeField] private float distanceTolerance = 0.75f;

        private Rigidbody2D body;
        private Transform target;
        private float speed;
        private float keepDistance;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
        }

        public void Configure(Transform target, float speed, float keepDistance = 0f)
        {
            this.target = target;
            this.speed = speed;
            this.keepDistance = keepDistance;
        }

        private void FixedUpdate()
        {
            if (target == null)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 toTarget = (Vector2)target.position - body.position;
            float distance = toTarget.magnitude;
            if (distance < 0.01f)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 direction = toTarget / distance;
            if (keepDistance <= 0f || distance > keepDistance + distanceTolerance)
                body.linearVelocity = direction * speed;            // come closer
            else if (distance < keepDistance - distanceTolerance)
                body.linearVelocity = -direction * (speed * 0.7f);  // back off a bit slower than the approach
            else
                body.linearVelocity = Vector2.zero;                 // in position
        }
    }
}
