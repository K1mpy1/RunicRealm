using System;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Hit points with dodge and damage resistance. Shared by the player and mobs.
    /// Values are pushed in via Initialize() by whoever owns the data (PlayerController, Mob).
    /// </summary>
    public class Health : MonoBehaviour
    {
        public float Max { get; private set; }
        public float Current { get; private set; }
        public bool IsDead { get; private set; }

        /// <summary>Chance to fully avoid a hit, 0..1.</summary>
        public float DodgeChance { get; private set; }

        /// <summary>Fraction of damage removed, 0..1 (0.25 = takes 75% of damage).</summary>
        public float DamageResistance { get; private set; }

        /// <summary>Fired after damage is applied; the argument is the final damage dealt.</summary>
        public event Action<float> Damaged;

        /// <summary>Fired when a hit was dodged.</summary>
        public event Action Dodged;

        /// <summary>Fired once, when HP reaches 0.</summary>
        public event Action Died;

        /// <summary>While true all damage is ignored (used during floor transitions).</summary>
        public bool Invulnerable { get; set; }

        public void Initialize(float maxHealth, float dodgeChance, float damageResistance)
        {
            Max = Mathf.Max(1f, maxHealth);
            Current = Max;
            DodgeChance = Mathf.Clamp01(dodgeChance);
            DamageResistance = Mathf.Clamp01(damageResistance);
            IsDead = false;
        }

        /// <summary>Applies damage after dodge and resistance. Returns the damage actually dealt.</summary>
        public float TakeDamage(DamageInfo info)
        {
            if (IsDead || Invulnerable || info.amount <= 0f) return 0f;

            float dealt = CalculateDamage(info);
            if (dealt <= 0f)
            {
                Dodged?.Invoke();
                return 0f;
            }

            Current = Mathf.Max(0f, Current - dealt);
            Damaged?.Invoke(dealt);

            if (Current <= 0f)
            {
                IsDead = true;
                Died?.Invoke();
            }
            return dealt;
        }

        /// <summary>
        /// Final damage of a hit: 0 if it was dodged, otherwise reduced by resistance.
        /// Pierce flags on the hit skip the matching defense.
        /// </summary>
        private float CalculateDamage(DamageInfo info)
        {
            // Dodge: a successful roll avoids the whole hit
            // (UnityEngine.Random is spelled out: "using System" also brings in System.Random)
            if (!info.ignoresDodge && UnityEngine.Random.value < DodgeChance)
            {
                return 0f;
            }

            // Resistance removes a fraction of the damage (0.25 resistance = 75% gets through)
            float damage = info.amount;
            if (!info.ignoresResistance)
            {
                damage *= 1f - DamageResistance;
            }
            return damage;
        }
    }
}
