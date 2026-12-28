using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Closes in on the target without pauses, from the mob's own side (CrowdSteering). Reusable movement component for mobs.
    /// With a keep distance (ranged mobs, mages) it stops coming closer at that distance and backs off
    /// when the target comes nearer, so it keeps shooting / casting from range; meanwhile it circles to its own side.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class ChaseMovement : MonoBehaviour
    {
        [Tooltip("Within ± this many units of the keep distance the mob comes no closer and does not back off (no jitter)")]
        [Min(0f)] [SerializeField] private float distanceTolerance = 0.75f;

        private const float StrafeSpeed = 0.6f; // share of the speed used for circling at the keep distance

        private readonly CrowdSteering crowd = new CrowdSteering();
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

        public void Configure(Transform target, float speed, float keepDistance = 0f, CrowdSettings crowdSettings = null,
            float teamwork = 1f)
        {
            this.target = target;
            this.speed = speed;
            this.keepDistance = keepDistance;
            crowd.Configure(body, target, crowdSettings, teamwork);
        }

        /// <summary>After the mob was moved: attack from the new side.</summary>
        public void TakeSide() => crowd.TakeSide();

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
                body.linearVelocity = crowd.Approach(speed) * speed; // come closer
            else if (distance < keepDistance - distanceTolerance)
                body.linearVelocity = -direction * (speed * 0.7f);  // back off a bit slower than the approach
            else
                body.linearVelocity = crowd.Strafe() * (speed * StrafeSpeed); // in range: take its own side
        }
    }
}
