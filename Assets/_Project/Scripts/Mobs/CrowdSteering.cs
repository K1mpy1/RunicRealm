using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Keeps a crowd from turning into one clump that the player drags around in circles. Every mob
    /// - has its own side of the player (the side it appeared on) and closes in from there;
    /// - aims ahead of a running player, each mob by a different share, so they cut the circle instead of trailing;
    /// - keeps a gap to its neighbours.
    /// Not a component: a movement script owns one and asks it for a direction. Numbers are in CrowdSettings.
    /// </summary>
    public class CrowdSteering
    {
        private const float ScanInterval = 0.2f; // seconds between neighbour scans
        private const float NeighbourArc = 60f;   // mobs closer than this (degrees around the player) share a side
        private const float CrowdRange = 25f;     // mobs farther from the player do not count
        private const float MaxStepAngle = 80f;   // walks around the player, never through them to the far side

        private Rigidbody2D body;
        private Rigidbody2D targetBody;
        private Transform target;
        private CrowdSettings settings = new CrowdSettings();

        private float slotAngle;   // this mob's side of the player, degrees
        private float leadShare;   // how much of leadSeconds this mob uses, 0..1
        private float encircleRadius; // settings.encircleRadius × teamwork of the wave
        private float scanIn;
        private Vector2 push;      // away from the neighbours, length 0..1

        public void Configure(Rigidbody2D body, Transform target, CrowdSettings settings, float teamwork = 1f)
        {
            this.body = body;
            this.target = target;
            this.settings = settings ?? new CrowdSettings();
            targetBody = target != null ? target.GetComponent<Rigidbody2D>() : null;

            TakeSide();
            leadShare = Random.Range(1f - this.settings.leadRandomness, 1f) * teamwork;
            encircleRadius = this.settings.encircleRadius * teamwork;
            scanIn = Random.Range(0f, ScanInterval); // spread the scans of a group over several frames
        }

        /// <summary>The side the mob is on right now becomes its own (on spawn and after it was moved).</summary>
        public void TakeSide()
        {
            Vector2 fromTarget = target != null ? (Vector2)(body.transform.position - target.position) : Vector2.right;
            slotAngle = Angle(fromTarget) + Random.Range(-1f, 1f) * settings.slotJitterDegrees;
        }

        /// <summary>The next point of the way around the player toward the own side.</summary>
        private float StepAngle(Vector2 fromPlayer)
        {
            float now = Angle(fromPlayer);
            return now + Mathf.Clamp(Mathf.DeltaAngle(now, slotAngle), -MaxStepAngle, MaxStepAngle);
        }

        /// <summary>Moves the own side away from the sides where other mobs already are, so a clump opens into a ring.</summary>
        private void SpreadSlot()
        {
            if (encircleRadius <= 0f || settings.spreadDegreesPerSecond <= 0f) return;

            Vector2 player = target.position;
            float turn = 0f;
            foreach (Mob other in Mob.Active)
            {
                if (other == null || other.gameObject == body.gameObject) continue;
                Vector2 offset = (Vector2)other.transform.position - player;
                if (offset.sqrMagnitude > CrowdRange * CrowdRange) continue;

                float delta = Mathf.DeltaAngle(Angle(offset), slotAngle);
                if (Mathf.Abs(delta) < NeighbourArc) turn += Mathf.Sign(delta) * (1f - Mathf.Abs(delta) / NeighbourArc);
            }
            slotAngle += Mathf.Clamp(turn, -1f, 1f) * settings.spreadDegreesPerSecond * ScanInterval;
        }

        /// <summary>Unit direction to walk in to close in on the player from this mob's own side.</summary>
        public Vector2 Approach(float speed)
        {
            Scan();
            Vector2 me = body.position;
            Vector2 player = target.position;
            Vector2 toPlayer = player - me;
            float distance = toPlayer.magnitude;
            if (distance < 0.01f) return Vector2.zero;

            // Both corrections fade out close to the player: the last steps are a straight attack
            float lead = Mathf.Min(settings.leadSeconds * leadShare, distance / Mathf.Max(0.1f, speed));
            float side = Mathf.Clamp(distance - settings.commitDistance, 0f, encircleRadius);
            Vector2 goal = player + TargetVelocity * lead + Direction(StepAngle(-toPlayer)) * side;

            Vector2 toGoal = goal - me;
            Vector2 direction = toGoal.sqrMagnitude > 0.25f ? toGoal.normalized : toPlayer / distance;
            return WithPush(direction, distance);
        }

        /// <summary>
        /// For mobs that hold a distance: the direction of circling toward this mob's own side of the player,
        /// so shooters end up all around instead of in one line. Zero when the mob is already there.
        /// </summary>
        public Vector2 Strafe()
        {
            Scan();
            Vector2 fromPlayer = body.position - (Vector2)target.position;
            float delta = Mathf.DeltaAngle(Angle(fromPlayer), slotAngle);
            if (encircleRadius <= 0f || Mathf.Abs(delta) < 12f) return push * settings.separationStrength;

            Vector2 radial = fromPlayer.normalized;
            return WithPush(new Vector2(-radial.y, radial.x) * Mathf.Sign(delta), fromPlayer.magnitude);
        }

        private Vector2 TargetVelocity => targetBody != null ? targetBody.linearVelocity : Vector2.zero;

        private Vector2 WithPush(Vector2 direction, float distance)
        {
            // Close to the player the gap matters less than the attack
            float weight = settings.separationStrength * Mathf.Lerp(0.3f, 1f, distance / Mathf.Max(0.1f, settings.commitDistance) - 1f);
            Vector2 sum = direction + push * weight;
            return sum.sqrMagnitude > 0.0001f ? sum.normalized : direction;
        }

        private void Scan()
        {
            scanIn -= Time.fixedDeltaTime;
            if (scanIn > 0f) return;
            scanIn = ScanInterval;

            push = Vector2.zero;
            SpreadSlot();
            if (settings.separationStrength <= 0f) return;

            Vector2 me = body.position;
            float myRadius = body.transform.localScale.x * 0.5f;
            // Mob.Active also holds mobs of other floors, but those are hundreds of units away
            foreach (Mob other in Mob.Active)
            {
                if (other == null || other.gameObject == body.gameObject) continue;
                Vector2 away = me - (Vector2)other.transform.position;
                float wanted = myRadius + other.transform.localScale.x * 0.5f + settings.separationGap;
                float sqr = away.sqrMagnitude;
                if (sqr >= wanted * wanted || sqr < 0.0001f) continue;

                float gap = Mathf.Sqrt(sqr);
                push += away / gap * (1f - gap / wanted); // closer neighbours push harder
            }
            push = Vector2.ClampMagnitude(push * 2f, 1f);
        }

        private static float Angle(Vector2 v) => Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;

        private static Vector2 Direction(float degrees) =>
            new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
    }
}
