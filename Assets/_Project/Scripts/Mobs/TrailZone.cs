using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// One piece of a mob's magic trail: a round trigger that lasts a few seconds and applies its effect
    /// to a character standing in it (see TrailType). Created by TrailEmitter. Needs a trigger collider
    /// (radius 0.5 on a unit sprite) — the piece scales itself to the trail radius.
    /// </summary>
    public class TrailZone : MonoBehaviour
    {
        /// <summary>Shared by all pieces of one trail (one dash).</summary>
        public class SharedState
        {
            public bool lightningSpent;
        }

        private TrailSettings settings;
        private float strength;
        private bool ignoresDodge;
        private bool ignoresResistance;
        private SharedState trail;
        private float timeLeft;

        public void Init(TrailSettings settings, float strength, bool ignoresDodge, bool ignoresResistance,
            SharedState trail)
        {
            this.settings = settings;
            this.strength = strength;
            this.ignoresDodge = ignoresDodge;
            this.ignoresResistance = ignoresResistance;
            this.trail = trail ?? new SharedState();
            timeLeft = settings.lifetime;

            transform.localScale = Vector3.one * (settings.radius * 2f);
            if (TryGetComponent(out SpriteRenderer sprite))
            {
                sprite.color = settings.color;
                sprite.sharedMaterial = VfxMaterials.Zone(ElementOf(settings.type), danger: true);
            }
        }

        private static RuneElement ElementOf(TrailType type)
        {
            switch (type)
            {
                case TrailType.Ice: return RuneElement.Ice;
                case TrailType.Fire: return RuneElement.Fire;
                case TrailType.Lightning: return RuneElement.Lightning;
                default: return RuneElement.Void;
            }
        }

        // Own timer instead of Destroy(go, delay): it stops when the floor is frozen
        private void Update()
        {
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f) Destroy(gameObject);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (settings == null || !other.TryGetComponent(out StatusEffects effects)) return;

            switch (settings.type)
            {
                case TrailType.Ice:
                    effects.ApplySlow(settings.slowFactor, settings.effectDuration);
                    effects.ApplyDot(settings.damagePerSecond * strength, settings.effectDuration,
                        ignoresDodge, ignoresResistance);
                    break;

                case TrailType.Fire:
                    // Refreshed while inside, so it keeps burning effectDuration seconds after leaving
                    effects.ApplyDot(settings.damagePerSecond * strength, settings.effectDuration,
                        ignoresDodge, ignoresResistance);
                    break;

                case TrailType.Lightning:
                    if (trail.lightningSpent) break; // once for the whole trail
                    trail.lightningSpent = true;
                    if (other.TryGetComponent(out Health health))
                        health.TakeDamage(new DamageInfo(settings.instantDamage * strength, ignoresDodge, ignoresResistance, gameObject));
                    effects.ApplyStun(settings.stunSeconds);
                    break;

                case TrailType.Void:
                    effects.ApplySlow(settings.slowFactor, settings.effectDuration);
                    effects.ApplyDamageDebuff(settings.damageMultiplier, settings.effectDuration);
                    break;
            }
        }
    }
}
