using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Effects of runes on a mob: slow, stun, push, pull, burning, vulnerability. Added to a mob by its first such hit.
    /// Not the same as StatusEffects, which is for characters: the trails and zones of mobs must not affect mobs.
    /// Runs after the movement scripts (execution order), so it corrects the velocity they have just set.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Mob), typeof(Rigidbody2D))]
    public class MobStatus : MonoBehaviour
    {
        private const float PushSeconds = 0.18f; // a push of any length takes this long
        private const float BurnTick = 0.5f;

        private Mob mob;
        private Rigidbody2D body;
        private SpriteRenderer mark;  // a ring around a stunned mob
        private BodyFx look;          // everything else is shown on the body

        private float slow, slowLeft, stunLeft;
        private Vector2 pushVelocity, drift;
        private float pushLeft;
        private float burnPerSecond, burnLeft, burnTimer;
        private GameObject burnSource;
        private RuneEffects burnEffects; // lifesteal of the rune that set the mob on fire
        private float vulnerability, vulnerabilityLeft;

        public static MobStatus Of(Mob mob) =>
            mob.TryGetComponent(out MobStatus status) ? status : mob.gameObject.AddComponent<MobStatus>();

        private void Awake()
        {
            mob = GetComponent<Mob>();
            body = GetComponent<Rigidbody2D>();
            mark = VfxSprites.Child("Status", transform, VfxSprites.Ring, Color.clear, 5, 1.35f);
            look = BodyFx.Of(gameObject);
        }

        /// <param name="amount">Damage of the hit: burning is a part of it.</param>
        /// <param name="away">Direction of the push.</param>
        public void Apply(in RuneEffects effects, float amount, Vector2 away, GameObject source)
        {
            float control = mob.Data.controlFactor;

            if (effects.slowSeconds > 0f)
            {
                float strength = effects.slow * control;
                if (slowLeft <= 0f || strength > slow) slow = strength; // the strongest slow wins
                slowLeft = Mathf.Max(slowLeft, effects.slowSeconds);
            }

            if (effects.stunSeconds > 0f) stunLeft = Mathf.Max(stunLeft, effects.stunSeconds * control);

            if (effects.push > 0f && away.sqrMagnitude > 0.0001f)
            {
                pushVelocity = away.normalized * (effects.push * control / Weight / PushSeconds);
                pushLeft = PushSeconds;
            }

            if (effects.burnSeconds > 0f)
            {
                float perSecond = amount * effects.burnShare;
                if (burnLeft <= 0f || perSecond >= burnPerSecond)
                {
                    burnPerSecond = perSecond;
                    burnSource = source;
                    burnEffects = effects;
                }
                burnLeft = Mathf.Max(burnLeft, effects.burnSeconds);
            }

            if (effects.vulnerabilitySeconds > 0f)
            {
                if (vulnerabilityLeft <= 0f || effects.vulnerability > vulnerability) vulnerability = effects.vulnerability;
                vulnerabilityLeft = Mathf.Max(vulnerabilityLeft, effects.vulnerabilitySeconds);
                mob.Health.DamageTakenMultiplier = 1f + vulnerability;
            }
        }

        /// <summary>Drags the mob for this physics step (a black hole). Call it from FixedUpdate.</summary>
        public void Pull(Vector2 velocity) => drift += velocity * (mob.Data.controlFactor / Weight);

        // Big mobs are heavier
        private float Weight => Mathf.Max(1f, mob.Data.size);

        private void FixedUpdate()
        {
            Vector2 velocity = body.linearVelocity;
            if (stunLeft > 0f) velocity = Vector2.zero;
            else if (slowLeft > 0f) velocity *= 1f - slow;

            if (pushLeft > 0f)
            {
                pushLeft -= Time.fixedDeltaTime;
                velocity = pushVelocity;
            }

            body.linearVelocity = velocity + drift;
            drift = Vector2.zero;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (slowLeft > 0f) slowLeft -= dt;
            if (stunLeft > 0f) stunLeft -= dt;

            if (vulnerabilityLeft > 0f)
            {
                vulnerabilityLeft -= dt;
                if (vulnerabilityLeft <= 0f) mob.Health.DamageTakenMultiplier = 1f;
            }

            mark.color = stunLeft > 0f ? new Color(1f, 0.95f, 0.4f, 0.6f) : Color.clear;
            look.SetStatus(frost: slowLeft > 0f, fire: burnLeft > 0f, stun: stunLeft > 0f, curse: vulnerabilityLeft > 0f);

            if (burnLeft <= 0f) return;
            burnLeft -= dt;
            burnTimer += dt;
            if (burnTimer < BurnTick) return;
            burnTimer -= BurnTick;
            float before = mob.Health.Current;
            float dealt = mob.Health.TakeDamage(new DamageInfo(burnPerSecond * BurnTick, source: burnSource)); // it may destroy the mob
            RuneHit.Leech(Mathf.Min(before, dealt), burnEffects, burnSource);
        }
    }
}
