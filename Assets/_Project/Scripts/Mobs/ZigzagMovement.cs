using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Moves toward the target without pauses (from its own side, see CrowdSteering), swinging its heading between two sides of the line
    /// (a zigzag). Angle and leg length come from ZigzagSettings: wide angle + long legs = big zigzags,
    /// medium angle + short legs = small zigzags. Reusable movement component; configured by Mob.Init().
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class ZigzagMovement : MonoBehaviour
    {
        private readonly CrowdSteering crowd = new CrowdSteering();
        private Rigidbody2D body;
        private Transform target;
        private float speed;
        private ZigzagSettings settings = new ZigzagSettings();

        private float side = 1f;     // +1 / -1: which side of the straight line the mob currently heads to
        private float offset;        // current heading deviation, degrees
        private float legTimer;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
        }

        public void Configure(Transform target, float speed, ZigzagSettings settings, CrowdSettings crowdSettings = null,
            float teamwork = 1f)
        {
            this.target = target;
            this.speed = speed;
            this.settings = settings ?? new ZigzagSettings();
            crowd.Configure(body, target, crowdSettings, teamwork);

            // Random start side and leg phase, so a crowd does not zigzag in sync
            side = Random.value < 0.5f ? -1f : 1f;
            offset = side * this.settings.angleDegrees;
            legTimer = Random.Range(0.1f, 1f) * this.settings.legSeconds;
        }

        /// <summary>After the mob was moved: attack from the new side.</summary>
        public void TakeSide() => crowd.TakeSide();

        private void FixedUpdate()
        {
            Vector2 toTarget = target != null ? (Vector2)target.position - body.position : Vector2.zero;
            if (toTarget.sqrMagnitude < 0.0001f)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            legTimer -= Time.fixedDeltaTime;
            if (legTimer <= 0f)
            {
                side = -side;
                legTimer += settings.legSeconds;
            }

            // The heading swings toward the current side at a limited turn speed
            offset = Mathf.MoveTowards(offset, side * settings.angleDegrees, settings.turnSpeed * Time.fixedDeltaTime);
            body.linearVelocity = (Vector2)(Quaternion.Euler(0f, 0f, offset) * crowd.Approach(speed)) * speed;
        }
    }
}
