using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>Every character stat. Base values live in CharacterData; buffs and (later) artifacts modify them.</summary>
    public enum StatType
    {
        // Survival
        MaxHealth,
        HealthRegen,       // HP per second
        DamageResistance,  // 0..1, fraction of damage removed
        // Agility
        MoveSpeed,         // units per second
        DodgeChance,       // 0..1
        PickupRadius,      // units
        // Magic (multipliers of every rune's numbers, 1 = unchanged)
        Damage,
        Cooldown,          // lower is better: 0.9 = runes recharge 10% faster
        AreaRadius,
        Range,
        // Efficiency
        CharmXpGain,       // multiplier of collected charm XP
        Luck,              // not used yet (open question in the design doc)
        ArtifactSpawnRate, // multiplier, used once artifacts exist
    }

    /// <summary>Which floor gives the character its class buff.</summary>
    public enum CharacterClass
    {
        General, // the same buff on any floor
        Upper,   // buffed on the High floor
        Lower,   // buffed on the Low floor
    }

    public enum FloorTier
    {
        Low,
        Middle,
        High,
    }

    /// <summary>Artifact groups from the design doc. None = no bonus (used by floors).</summary>
    public enum ArtifactType
    {
        None = -1,
        Agility,    // speed, dodge, pickup radius
        Survival,   // HP, regen, resistance
        Magic,      // damage, cooldown, radius, range
        Efficiency, // charm XP, luck, artifact spawn rate
    }

    public enum StatModifierKind
    {
        Flat,    // added to the base: +20 HP, +0.05 dodge
        Percent, // percent of the result: 0.2 = +20%, -0.1 = -10%
    }

    /// <summary>One change of one stat. final = (base + Σ flat) × (1 + Σ percent).</summary>
    [Serializable]
    public struct StatModifier
    {
        public StatType stat;
        public StatModifierKind kind;

        [Tooltip("Flat: amount added. Percent: 0.2 = +20%")]
        public float value;

        public StatModifier(StatType stat, StatModifierKind kind, float value)
        {
            this.stat = stat;
            this.kind = kind;
            this.value = value;
        }

        public override string ToString()
        {
            string sign = value >= 0f ? "+" : "−";
            float abs = Mathf.Abs(value);
            // Dodge and resistance are fractions, so their flat bonuses read better as percents too
            bool percent = kind == StatModifierKind.Percent || stat == StatType.DodgeChance || stat == StatType.DamageResistance;
            return percent ? $"{StatNames.Of(stat)} {sign}{abs * 100f:0.##}%" : $"{StatNames.Of(stat)} {sign}{abs:0.###}";
        }
    }

    /// <summary>The one formula of a final stat, shared by the game and the menus.</summary>
    public static class StatMath
    {
        /// <summary>(base + Σ flat) × (1 + Σ percent) over the modifiers of this stat, kept within sane limits.</summary>
        public static float Final(StatType stat, float baseValue, IEnumerable<StatModifier> modifiers)
        {
            float flat = 0f, percent = 0f;
            foreach (StatModifier modifier in modifiers)
            {
                if (modifier.stat != stat) continue;
                if (modifier.kind == StatModifierKind.Flat) flat += modifier.value;
                else percent += modifier.value;
            }

            float value = (baseValue + flat) * (1f + percent);
            switch (stat)
            {
                case StatType.DodgeChance:
                case StatType.DamageResistance:
                    return Mathf.Clamp01(value);
                case StatType.Cooldown:
                    return Mathf.Max(0.05f, value);
                default:
                    return Mathf.Max(0f, value);
            }
        }
    }

    /// <summary>Base values of all stats of a character.</summary>
    [Serializable]
    public class CharacterBaseStats
    {
        [Header("Survival")]
        [Min(1f)] public float maxHealth = 100f;
        [Tooltip("HP per second")]
        [Min(0f)] public float healthRegen = 0f;
        [Range(0f, 1f)] public float damageResistance = 0.1f;

        [Header("Agility")]
        [Tooltip("Units per second")]
        [Min(0f)] public float moveSpeed = 8f;
        [Range(0f, 1f)] public float dodgeChance = 0.1f;
        [Tooltip("Radius within which charm XP is pulled in, units")]
        [Min(0f)] public float pickupRadius = 1.5f;

        [Header("Magic (multipliers of rune numbers, 1 = unchanged)")]
        [Min(0f)] public float damage = 1f;
        [Tooltip("Lower is better: 0.9 = runes recharge 10% faster")]
        [Min(0.05f)] public float cooldown = 1f;
        [Min(0f)] public float areaRadius = 1f;
        [Min(0f)] public float range = 1f;

        [Header("Efficiency")]
        [Min(0f)] public float charmXpGain = 1f;
        [Min(0f)] public float luck = 0f;
        [Min(0f)] public float artifactSpawnRate = 1f;

        public float Get(StatType stat)
        {
            switch (stat)
            {
                case StatType.MaxHealth: return maxHealth;
                case StatType.HealthRegen: return healthRegen;
                case StatType.DamageResistance: return damageResistance;
                case StatType.MoveSpeed: return moveSpeed;
                case StatType.DodgeChance: return dodgeChance;
                case StatType.PickupRadius: return pickupRadius;
                case StatType.Damage: return damage;
                case StatType.Cooldown: return cooldown;
                case StatType.AreaRadius: return areaRadius;
                case StatType.Range: return range;
                case StatType.CharmXpGain: return charmXpGain;
                case StatType.Luck: return luck;
                case StatType.ArtifactSpawnRate: return artifactSpawnRate;
                default: return 0f;
            }
        }
    }

    /// <summary>Russian names for the UI.</summary>
    public static class StatNames
    {
        public static string Of(StatType stat)
        {
            switch (stat)
            {
                case StatType.MaxHealth: return "HP";
                case StatType.HealthRegen: return Loc.T("HP Regen", "Реген HP");
                case StatType.DamageResistance: return Loc.T("Resistance", "Сопротивление");
                case StatType.MoveSpeed: return Loc.T("Speed", "Скорость");
                case StatType.DodgeChance: return Loc.T("Dodge", "Уклонение");
                case StatType.PickupRadius: return Loc.T("Pickup Radius", "Радиус сбора");
                case StatType.Damage: return Loc.T("Damage", "Урон");
                case StatType.Cooldown: return Loc.T("Cooldown", "КД");
                case StatType.AreaRadius: return Loc.T("Radius", "Радиус");
                case StatType.Range: return Loc.T("Range", "Дальность");
                case StatType.CharmXpGain: return Loc.T("Charm XP", "Опыт чар");
                case StatType.Luck: return Loc.T("Luck", "Удача");
                case StatType.ArtifactSpawnRate: return Loc.T("Artifact Rate", "Появление артефактов");
                default: return stat.ToString();
            }
        }

        public static string Of(ArtifactType type)
        {
            switch (type)
            {
                case ArtifactType.Agility: return Loc.T("Agility", "Ловкость");
                case ArtifactType.Survival: return Loc.T("Survival", "Выживаемость");
                case ArtifactType.Magic: return Loc.T("Magic", "Магия");
                case ArtifactType.Efficiency: return Loc.T("Efficiency", "Эффективность");
                default: return "—";
            }
        }

        public static string Of(ArtifactRarity rarity)
        {
            switch (rarity)
            {
                case ArtifactRarity.Rare: return Loc.T("rare", "редкий");
                case ArtifactRarity.Epic: return Loc.T("epic", "эпический");
                default: return Loc.T("common", "обычный");
            }
        }

        public static string Of(CharacterClass cls)
        {
            switch (cls)
            {
                case CharacterClass.Upper: return Loc.T("Upper (High Floor)", "Upper (Высокий этаж)");
                case CharacterClass.Lower: return Loc.T("Lower (Low Floor)", "Lower (Низкий этаж)");
                default: return Loc.T("General (any floor)", "General (любой этаж)");
            }
        }

        public static string Of(FloorTier tier)
        {
            switch (tier)
            {
                case FloorTier.Low: return Loc.T("Low", "Низкий");
                case FloorTier.High: return Loc.T("High", "Высокий");
                default: return Loc.T("Middle", "Средний");
            }
        }
    }
}
