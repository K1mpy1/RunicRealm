using System;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>Which play style a rune or a character belongs to. Runes of one build are offered together more often (RunePool).</summary>
    public enum RuneBuild
    {
        None,
        Guardian, // auras, shield, thorns: stand in the crowd, grows from HP and resistance
        Duelist,  // speed and strong single blows: grows from move speed, crits, executions
        Volley,   // many projectiles, chains and spirits: grows from "+1 projectile"
        Field,    // zones, walls and blasts: control of the ground, grows from radius
    }

    /// <summary>Damage of a rune that also grows with a stat of its carrier: that is what ties a rune to a build.</summary>
    [Serializable]
    public struct StatScaling
    {
        [Tooltip("Stat of the character that makes the rune stronger")]
        public StatType stat;

        [Tooltip("Up to this value the stat adds nothing (e.g. 100 HP)")]
        public float reference;

        [Tooltip("Extra damage per unit above the reference: 0.005 for HP = +0.5% per 1 HP; for resistance and dodge 1 unit = 100%")]
        [Min(0f)] public float bonusPerUnit;

        public StatScaling(StatType stat, float reference, float bonusPerUnit)
        {
            this.stat = stat;
            this.reference = reference;
            this.bonusPerUnit = bonusPerUnit;
        }

        public float Factor(float value) => 1f + Mathf.Max(0f, value - reference) * bonusPerUnit;
    }

    /// <summary>
    /// What a rune's hit does besides the damage. Works for every archetype; 0 = the effect is off.
    /// Slows, stuns, pushes and "part of max HP" are weakened by MobData.controlFactor (bosses).
    /// </summary>
    [Serializable]
    public struct RuneEffects
    {
        [Header("Strong blows")]
        [Range(0f, 1f)] public float critChance;
        [Tooltip("Damage of a critical hit: 2.5 = ×2.5")]
        [Min(0f)] public float critMultiplier;
        [Tooltip("Extra damage as a part of the mob's max HP: 0.03 = 3%")]
        [Range(0f, 1f)] public float maxHealthShare;
        [Tooltip("A mob left with less than this part of its HP dies at once (not bosses)")]
        [Range(0f, 1f)] public float executeBelow;

        [Header("Control")]
        [Tooltip("Part of the speed taken away: 0.4 = 40% slower")]
        [Range(0f, 1f)] public float slow;
        [Min(0f)] public float slowSeconds;
        [Min(0f)] public float stunSeconds;
        [Tooltip("How far the mob is thrown away, units")]
        [Min(0f)] public float push;

        [Header("Over time")]
        [Tooltip("Burning damage per second as a part of the hit's damage: 0.3 = 30%")]
        [Min(0f)] public float burnShare;
        [Min(0f)] public float burnSeconds;
        [Tooltip("The mob takes this much more damage from everything: 0.25 = +25%")]
        [Min(0f)] public float vulnerability;
        [Min(0f)] public float vulnerabilitySeconds;

        [Header("Healing")]
        [Tooltip("Part of the dealt damage that heals the character: 0.05 = 5%")]
        [Range(0f, 1f)] public float lifesteal;
        [Tooltip("Limit of that healing, part of max HP per second: 0.03 = 3%")]
        [Range(0f, 1f)] public float lifestealMaxPerSecond;

        public bool HasStatus => slowSeconds > 0f || stunSeconds > 0f || push > 0f || burnSeconds > 0f || vulnerabilitySeconds > 0f;
    }
}
