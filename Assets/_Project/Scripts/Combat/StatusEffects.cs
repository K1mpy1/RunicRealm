using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Timed debuffs on a character: slow, stun, outgoing damage reduction and damage over time.
    /// Effects count down on the floor's own time (the script is disabled when the floor is frozen),
    /// so they do not run out while the player is on another floor.
    /// Sources call ApplyX every frame while in contact — re-applying just refreshes the timer.
    /// A character nothing can harm now (Health.IsUntouchable) does not get new ones.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class StatusEffects : MonoBehaviour
    {
        [Tooltip("Damage over time is dealt in ticks this many seconds apart")]
        [Min(0.05f)] [SerializeField] private float tickInterval = 0.25f;

        private Health health;

        private float slowFactor = 1f, slowLeft;
        private float stunLeft;
        private float damageMultiplier = 1f, damageDebuffLeft;
        private float dotPerSecond, dotLeft, tickTimer;
        private bool dotIgnoresDodge, dotIgnoresResistance;

        /// <summary>Movement speed multiplier (0 while stunned).</summary>
        public float SpeedMultiplier => stunLeft > 0f ? 0f : (slowLeft > 0f ? slowFactor : 1f);

        /// <summary>Multiplier of the character's outgoing (rune) damage.</summary>
        public float DamageMultiplier => damageDebuffLeft > 0f ? damageMultiplier : 1f;

        public bool IsStunned => stunLeft > 0f;
        public bool IsBurning => dotLeft > 0f;
        public bool IsSlowed => slowLeft > 0f;

        private void Awake() => health = GetComponent<Health>();

        public void ApplySlow(float factor, float duration)
        {
            if (health.IsUntouchable) return;
            if (slowLeft <= 0f || factor < slowFactor) slowFactor = factor; // the strongest slow wins
            slowLeft = Mathf.Max(slowLeft, duration);
        }

        public void ApplyStun(float duration)
        {
            if (!health.IsUntouchable) stunLeft = Mathf.Max(stunLeft, duration);
        }

        public void ApplyDamageDebuff(float multiplier, float duration)
        {
            if (health.IsUntouchable) return;
            if (damageDebuffLeft <= 0f || multiplier < damageMultiplier) damageMultiplier = multiplier;
            damageDebuffLeft = Mathf.Max(damageDebuffLeft, duration);
        }

        public void ApplyDot(float perSecond, float duration, bool ignoresDodge, bool ignoresResistance)
        {
            if (health.IsUntouchable) return;
            if (dotLeft <= 0f || perSecond >= dotPerSecond)
            {
                dotPerSecond = perSecond;
                dotIgnoresDodge = ignoresDodge;
                dotIgnoresResistance = ignoresResistance;
            }
            dotLeft = Mathf.Max(dotLeft, duration);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (slowLeft > 0f) slowLeft -= dt;
            if (stunLeft > 0f) stunLeft -= dt;
            if (damageDebuffLeft > 0f) damageDebuffLeft -= dt;

            if (dotLeft > 0f)
            {
                dotLeft -= dt;
                tickTimer += dt;
                while (tickTimer >= tickInterval)
                {
                    tickTimer -= tickInterval;
                    health.TakeDamage(new DamageInfo(dotPerSecond * tickInterval, dotIgnoresDodge, dotIgnoresResistance, null));
                }
            }
            else
            {
                tickTimer = 0f;
            }
        }
    }
}
