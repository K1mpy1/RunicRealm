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

        /// <summary>Fired after HP is restored (regen, healing) or the max changes; the argument is the HP added.</summary>
        public event Action<float> Healed;

        /// <summary>Fired when a hit was dodged.</summary>
        public event Action Dodged;

        /// <summary>Fired once, when HP reaches 0.</summary>
        public event Action Died;

        /// <summary>Fired when a shield takes damage instead of HP; the argument is the damage it took.</summary>
        public event Action<float> Absorbed;

        /// <summary>Fired when a hit uses up the last of the shield.</summary>
        public event Action ShieldBroken;

        /// <summary>While true all damage is ignored (used during floor transitions).</summary>
        public bool Invulnerable { get; set; }

        /// <summary>Damage is ignored for a short time after arriving on a floor or during a dash (see ProtectFor); the player also walks through mobs.</summary>
        public bool IsProtected => Time.time < protectedUntil;

        /// <summary>Damage is ignored, but mobs still stand in the way (the Stone Skin talent, see HardenFor).</summary>
        public bool IsHardened => Time.time < hardenedUntil;

        /// <summary>Nothing harms the owner now: neither damage nor slows, stuns and burning of mobs.</summary>
        public bool IsUntouchable => Invulnerable || IsProtected || IsHardened;

        /// <summary>Points that take damage before HP (the shield rune).</summary>
        public float Shield { get; private set; }

        /// <summary>Damage taken from everything is multiplied by this (a curse on a mob); 1 = as usual.</summary>
        public float DamageTakenMultiplier { get; set; } = 1f;

        private float leechBudget, leechTime, protectedUntil, hardenedUntil;

        /// <summary>Ignores all damage for this many seconds of game time (a pause does not use them up).</summary>
        public void ProtectFor(float seconds) => protectedUntil = Mathf.Max(protectedUntil, Time.time + seconds);

        public void HardenFor(float seconds) => hardenedUntil = Mathf.Max(hardenedUntil, Time.time + seconds);

        /// <summary>Restores the shield up to the amount; a stronger one that is still up stays.</summary>
        public void RaiseShield(float amount)
        {
            if (!IsDead) Shield = Mathf.Max(Shield, amount);
        }

        public void DropShield() => Shield = 0f;

        /// <summary>
        /// Healing from dealt damage, limited to a part of max HP per second: hitting a whole crowd at once
        /// must not make the character immortal.
        /// </summary>
        public void Leech(float amount, float maxSharePerSecond)
        {
            float perSecond = Max * maxSharePerSecond;
            leechBudget = Mathf.Min(perSecond, leechBudget + (Time.time - leechTime) * perSecond);
            leechTime = Time.time;
            leechBudget -= Heal(Mathf.Min(amount, leechBudget));
        }

        public void Initialize(float maxHealth, float dodgeChance, float damageResistance)
        {
            Max = Mathf.Max(1f, maxHealth);
            Current = Max;
            DodgeChance = Mathf.Clamp01(dodgeChance);
            DamageResistance = Mathf.Clamp01(damageResistance);
            IsDead = false;
        }

        /// <summary>
        /// Changes max HP and defenses without a full reset (stats changed mid-level, e.g. a buff or an artifact).
        /// Keeps the same HP fraction, so a +20% HP buff does not leave the character "damaged".
        /// </summary>
        public void SetStats(float maxHealth, float dodgeChance, float damageResistance)
        {
            float fraction = Max > 0f ? Current / Max : 1f;
            Max = Mathf.Max(1f, maxHealth);
            if (!IsDead) Current = Max * fraction;
            DodgeChance = Mathf.Clamp01(dodgeChance);
            DamageResistance = Mathf.Clamp01(damageResistance);
            Healed?.Invoke(0f);
        }

        /// <summary>Restores HP up to the max. Returns the HP actually restored.</summary>
        public float Heal(float amount)
        {
            if (IsDead || amount <= 0f || Current >= Max) return 0f;
            float before = Current;
            Current = Mathf.Min(Max, Current + amount);
            Healed?.Invoke(Current - before);
            return Current - before;
        }

        /// <summary>Applies damage after dodge and resistance. Returns the damage actually dealt.</summary>
        public float TakeDamage(DamageInfo info)
        {
            if (IsDead || IsUntouchable || info.amount <= 0f) return 0f;

            float dealt = CalculateDamage(info);
            if (dealt <= 0f)
            {
                Dodged?.Invoke();
                return 0f;
            }

            if (Shield > 0f)
            {
                float absorbed = Mathf.Min(Shield, dealt);
                Shield -= absorbed;
                dealt -= absorbed;
                Absorbed?.Invoke(absorbed);
                if (Shield <= 0f) ShieldBroken?.Invoke();
                if (dealt <= 0f) return 0f;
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
            float damage = info.amount * DamageTakenMultiplier;
            if (!info.ignoresResistance)
            {
                damage *= 1f - DamageResistance;
            }
            return damage;
        }
    }
}
