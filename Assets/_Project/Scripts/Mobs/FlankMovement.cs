using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Flanker behaviour, two phases:
    /// - Flanking: keeps away from other mobs and circles the player (at flankDistance) to the side opposite
    ///   the crowd of mobs; when it gets there (or after maxFlankSeconds) it attacks. No crowd = attacks at once.
    /// - Attacking: runs at the player with a limited turn speed (can be sidestepped). Every hit (ContactDamage)
    ///   resets the timer, so it keeps biting while it connects; giveUpSeconds without a hit — back to flanking.
    /// Reusable movement component; configured by Mob.Init(). Needs ContactDamage on the same object.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class FlankMovement : MonoBehaviour
    {
        private enum Phase { Flanking, Attacking }

        [Tooltip("How often the crowd center is recalculated, seconds")]
        [Min(0.05f)] [SerializeField] private float crowdUpdateInterval = 0.25f;

        private Rigidbody2D body;
        private ContactDamage contact;
        private SpriteRenderer sprite;
        private DamageFlash flash;
        private Transform target;
        private float speed;
        private FlankSettings settings = new FlankSettings();

        private Phase phase = Phase.Flanking;
        private float phaseTime;         // seconds in the current phase (own time: stops with the floor)
        private float sinceHit;          // attack: seconds since the attack started or the last hit
        private bool hasCrowd;
        private Vector2 crowdCenter;
        private Vector2 avoidPush;
        private float crowdTimer;
        private Vector2 heading;
        private Color normalColor;
        private bool colorSaved;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            contact = GetComponent<ContactDamage>();
            sprite = GetComponent<SpriteRenderer>();
            flash = GetComponent<DamageFlash>();
        }

        private void OnEnable() { if (contact != null) contact.HitTarget += OnHit; }
        private void OnDisable() { if (contact != null) contact.HitTarget -= OnHit; }

        public void Configure(Transform target, float speed, FlankSettings settings)
        {
            this.target = target;
            this.speed = speed;
            this.settings = settings ?? new FlankSettings();
            crowdTimer = Random.Range(0f, crowdUpdateInterval); // spread the crowd scans of several flankers
        }

        private void OnHit()
        {
            sinceHit = 0f;
            if (phase == Phase.Flanking) SetPhase(Phase.Attacking); // bumped into the player while circling
        }

        private void FixedUpdate()
        {
            if (target == null)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            // The normal color is read once Mob.Init has applied the wave tint (before any phase change)
            if (!colorSaved && sprite != null)
            {
                normalColor = sprite.color;
                colorSaved = true;
            }

            float dt = Time.fixedDeltaTime;
            phaseTime += dt;
            crowdTimer -= dt;
            if (crowdTimer <= 0f)
            {
                crowdTimer = crowdUpdateInterval;
                ScanCrowd();
            }

            if (phase == Phase.Flanking) Flank();
            else Attack(dt);
        }

        // ---------- Flanking ----------

        private void Flank()
        {
            Vector2 player = target.position;
            Vector2 fromPlayer = body.position - player;
            if (fromPlayer.sqrMagnitude < 0.01f) fromPlayer = Random.insideUnitCircle.normalized;

            // Nothing to hide behind, or circling for too long: go
            if (!hasCrowd || phaseTime >= settings.maxFlankSeconds)
            {
                SetPhase(Phase.Attacking);
                return;
            }

            // The flank point: the side of the player opposite the crowd
            Vector2 awayFromCrowd = player - crowdCenter;
            if (awayFromCrowd.sqrMagnitude < 0.01f) awayFromCrowd = -fromPlayer;
            float targetAngle = Mathf.Atan2(awayFromCrowd.y, awayFromCrowd.x) * Mathf.Rad2Deg;
            float myAngle = Mathf.Atan2(fromPlayer.y, fromPlayer.x) * Mathf.Rad2Deg;
            float delta = Mathf.DeltaAngle(myAngle, targetAngle);
            float distance = fromPlayer.magnitude;

            if (Mathf.Abs(delta) <= settings.arriveAngle && distance <= settings.flankDistance * 1.5f)
            {
                SetPhase(Phase.Attacking);
                return;
            }

            // Circle around the player (the short way) while holding flankDistance, so it never cuts through
            Vector2 radial = fromPlayer / distance;
            Vector2 tangent = new Vector2(-radial.y, radial.x) * Mathf.Sign(delta);
            float radiusError = (settings.flankDistance - distance) / settings.flankDistance; // + = too close
            Vector2 direction = tangent + radial * Mathf.Clamp(radiusError * 2f, -1f, 1f) + avoidPush;

            body.linearVelocity = direction.sqrMagnitude > 0.0001f ? direction.normalized * speed : Vector2.zero;
        }

        /// <summary>Center of the mobs around the player, and a push away from mobs right next to this one.</summary>
        private void ScanCrowd()
        {
            Vector2 player = target.position;
            Vector2 me = body.position;
            float crowdSqr = settings.crowdRadius * settings.crowdRadius;
            float avoidSqr = settings.avoidRadius * settings.avoidRadius;

            Vector2 sum = Vector2.zero;
            int count = 0;
            avoidPush = Vector2.zero;

            // Mob.Active holds the mobs of all floors; other floors are hundreds of units away, so the radius filters them
            foreach (Mob mob in Mob.Active)
            {
                if (mob == null || mob.gameObject == gameObject || mob.Health.IsDead) continue;
                Vector2 pos = mob.transform.position;

                if ((pos - player).sqrMagnitude <= crowdSqr)
                {
                    sum += pos;
                    count++;
                }

                Vector2 away = me - pos;
                float sqr = away.sqrMagnitude;
                if (sqr < avoidSqr && sqr > 0.0001f) avoidPush += away / sqr; // closer mobs push harder
            }

            hasCrowd = count > 0;
            crowdCenter = hasCrowd ? sum / count : player;
            if (avoidPush.sqrMagnitude > 1f) avoidPush.Normalize();
        }

        // ---------- Attacking ----------

        private void Attack(float dt)
        {
            sinceHit += dt;
            if (sinceHit >= settings.giveUpSeconds)
            {
                SetPhase(Phase.Flanking); // missed, or stopped connecting: go around again
                return;
            }

            Vector2 toPlayer = (Vector2)target.position - body.position;
            if (toPlayer.sqrMagnitude > 0.0001f)
            {
                // Limited turning: a sidestep can make it miss
                Vector2 wanted = toPlayer.normalized;
                float maxStep = settings.attackTurnSpeed * Mathf.Deg2Rad * dt;
                heading = Vector3.RotateTowards(heading, wanted, maxStep, 0f);
            }
            body.linearVelocity = heading * (speed * settings.attackSpeedMultiplier);
        }

        private void SetPhase(Phase next)
        {
            phase = next;
            phaseTime = 0f;

            if (next == Phase.Attacking)
            {
                sinceHit = 0f;
                Vector2 toPlayer = (Vector2)target.position - body.position;
                heading = toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector2.right;
            }
            ShowPhase(next == Phase.Attacking);
        }

        /// <summary>Tints the mob while it attacks (the base color is taken after Mob.Init applied the wave tint).</summary>
        private void ShowPhase(bool attacking)
        {
            if (sprite == null || !colorSaved) return;

            Color color = attacking ? normalColor * settings.attackTint : normalColor;
            if (flash != null) flash.SetBaseColor(color);
            else sprite.color = color;
        }
    }
}
