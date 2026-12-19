using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// The "Flash" movement: stands still, aims at the player for a while (a visible aim line),
    /// then dashes in a straight line to the aimed point and a bit further. Repeats every dashInterval.
    /// While dashing it tells a TrailEmitter on the same object to leave its trail.
    /// Configured by Mob.Init(); all numbers are in DashSettings.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(LineRenderer))]
    public class DashMovement : MonoBehaviour
    {
        private enum State { Waiting, Aiming, Dashing }

        private Rigidbody2D body;
        private LineRenderer line;
        private TrailEmitter trail;
        private Transform target;
        private DashSettings settings = new DashSettings();

        private State state = State.Waiting;
        private float clock;            // own time: stops with the floor (the script is disabled while frozen)
        private float aimStartAt;
        private float aimEndAt;
        private float lastDashStart;
        private bool aimLocked;
        private Vector2 aimPoint;
        private Vector2 dashDirection;
        private float distanceLeft;
        private float dashTimeLeft;
        private Vector2 lastPosition;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;

            trail = GetComponent<TrailEmitter>();

            line = GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.sortingOrder = 4;
            // A material made in code, so the prefab does not depend on a material asset
            if (line.sharedMaterial == null) line.material = new Material(Shader.Find("Sprites/Default"));
            line.enabled = false;
        }

        public void Configure(Transform target, DashSettings settings)
        {
            this.target = target;
            this.settings = settings ?? new DashSettings();

            line.startWidth = line.endWidth = this.settings.aimLineWidth;
            line.startColor = line.endColor = this.settings.aimColor;

            // The first aim starts at a random moment, so Flashes that spawn together do not dash in sync
            float maxDelay = Mathf.Max(0.01f, this.settings.dashInterval - this.settings.aimSeconds);
            aimStartAt = Random.Range(0f, maxDelay);
            lastDashStart = -this.settings.dashInterval;
        }

        private void Update()
        {
            clock += Time.deltaTime;

            switch (state)
            {
                case State.Waiting:
                    if (target != null && clock >= aimStartAt) BeginAim();
                    break;

                case State.Aiming:
                    UpdateAim();
                    break;

                case State.Dashing:
                    dashTimeLeft -= Time.deltaTime;
                    if (distanceLeft <= 0f || dashTimeLeft <= 0f) EndDash();
                    break;
            }
        }

        private void FixedUpdate()
        {
            if (state != State.Dashing)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            body.linearVelocity = dashDirection * settings.dashSpeed;
            // Count real travel, so a dash that is stopped by a barrier does not keep "flying" in place
            distanceLeft -= Vector2.Distance(body.position, lastPosition);
            lastPosition = body.position;
        }

        private void BeginAim()
        {
            state = State.Aiming;
            aimEndAt = clock + settings.aimSeconds;
            aimLocked = false;
            aimPoint = target.position;
            line.enabled = true;
            UpdateLine();
        }

        private void UpdateAim()
        {
            // Tracks the player, and freezes the point shortly before the dash so it can be dodged
            if (!aimLocked)
            {
                if (clock >= aimEndAt - settings.aimLockSeconds) aimLocked = true;
                else if (target != null) aimPoint = target.position;
            }

            UpdateLine();
            if (clock >= aimEndAt) BeginDash();
        }

        private void BeginDash()
        {
            Vector2 toPoint = aimPoint - body.position;
            float distance = toPoint.magnitude;
            dashDirection = distance > 0.01f ? toPoint / distance : Random.insideUnitCircle.normalized;

            // To the aimed point and a bit past it
            distanceLeft = distance + settings.overshoot;
            dashTimeLeft = distanceLeft / settings.dashSpeed * 1.5f + 0.1f; // safety cap
            lastPosition = body.position;
            lastDashStart = clock;

            state = State.Dashing;
            line.enabled = false;
            if (trail != null) trail.Emitting = true;
        }

        private void EndDash()
        {
            state = State.Waiting;
            body.linearVelocity = Vector2.zero;
            if (trail != null) trail.Emitting = false;

            // The next dash starts dashInterval after this one started; aim immediately if that is already late
            aimStartAt = Mathf.Max(clock, lastDashStart + settings.dashInterval - settings.aimSeconds);
        }

        private void UpdateLine()
        {
            Vector2 from = body.position;
            Vector2 direction = (aimPoint - from).normalized;
            Vector2 end = aimPoint + direction * settings.overshoot; // the line shows the whole flight path
            line.SetPosition(0, new Vector3(from.x, from.y, 0f));
            line.SetPosition(1, new Vector3(end.x, end.y, 0f));
        }
    }
}
