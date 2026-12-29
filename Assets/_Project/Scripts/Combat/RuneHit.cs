using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// One hit of a rune: damage plus the rune's effects (RuneEffects). Every archetype, its projectiles and its zones
    /// hit mobs only through Apply, so any effect works with any archetype.
    /// </summary>
    public readonly struct RuneHit
    {
        public readonly float damage;
        public readonly RuneEffects effects;
        public readonly GameObject source;

        public RuneHit(float damage, RuneEffects effects, GameObject source)
        {
            this.damage = damage;
            this.effects = effects;
            this.source = source;
        }

        /// <param name="from">Where the hit came from: a push goes away from this point.</param>
        public void Apply(Mob mob, Vector2 from)
        {
            if (mob == null || mob.Health.IsDead) return;

            Health health = mob.Health;
            Vector2 position = mob.transform.position; // read first: the hit may destroy the mob
            float control = mob.Data.controlFactor;

            float amount = damage + health.Max * effects.maxHealthShare * control;
            if (effects.critChance > 0f && Random.value < effects.critChance)
            {
                amount *= Mathf.Max(1f, effects.critMultiplier);
                BattleFx.Get().Hit(position, new Color(1f, 0.9f, 0.4f), 8);
            }

            float before = health.Current;
            float dealt = Mathf.Min(before, health.TakeDamage(new DamageInfo(amount, source: source)));
            Leech(dealt, effects, source);

            if (health.IsDead) return;

            if (effects.executeBelow > 0f && !mob.IsBoss && health.Current <= health.Max * effects.executeBelow)
            {
                BattleFx.Get().Hit(position, new Color(1f, 0.3f, 0.3f), 10);
                health.TakeDamage(new DamageInfo(health.Current * 2f, true, true, source));
                return;
            }

            if (effects.HasStatus) MobStatus.Of(mob).Apply(effects, amount, position - from, source);
        }

        /// <summary>Lifesteal of a rune and of the charms: heals the character for a part of the dealt damage.</summary>
        public static void Leech(float dealt, in RuneEffects effects, GameObject source)
        {
            if (effects.lifesteal > 0f && dealt > 0f && source != null && source.TryGetComponent(out Health owner))
                owner.Leech(dealt * effects.lifesteal, effects.lifestealMaxPerSecond);
        }
    }
}
