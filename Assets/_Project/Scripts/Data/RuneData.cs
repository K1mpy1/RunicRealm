using System;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>How a rune triggers. Derived from its behaviour prefab, never set by hand.</summary>
    public enum RuneMode
    {
        Cooldown, // fires automatically once per cooldown
        Aura      // always active
    }

    /// <summary>Where a rune can be offered from (see RunePool).</summary>
    public enum RuneCategory
    {
        Common,           // any floor, any character
        FloorUnique,      // only on one floor
        CharacterSpecial  // only on the floor of one character, with a higher weight
    }

    /// <summary>
    /// Numbers of one rune level. Not every archetype uses every field
    /// (e.g. an aura ignores projectile fields and uses cooldown as its tick interval).
    /// </summary>
    [Serializable]
    public struct RuneLevelStats
    {
        [Tooltip("Seconds between activations (for auras: seconds between damage ticks)")]
        [Min(0.05f)] public float cooldown;

        [Tooltip("Damage per hit / per tick")]
        [Min(0f)] public float damage;

        [Tooltip("Max distance to a target / max projectile travel distance")]
        [Min(0f)] public float range;

        [Tooltip("Area radius (auras, explosions)")]
        [Min(0f)] public float radius;

        [Tooltip("Projectile speed, units per second")]
        [Min(0f)] public float projectileSpeed;

        [Tooltip("Projectiles per activation")]
        [Min(1)] public int projectileCount;
    }

    /// <summary>
    /// Rune data. One asset = one rune. Behaviour comes from the archetype prefab
    /// (ProjectileRune, an AuraRune subclass, ...); this asset only holds the numbers per level.
    /// Created in the editor: Create → RunicRealm → Rune Data.
    /// </summary>
    [CreateAssetMenu(fileName = "RuneData", menuName = "RunicRealm/Rune Data")]
    public class RuneData : ScriptableObject
    {
        public string displayName = "New Rune";

        [TextArea] public string description;

        [Header("Pool")]
        [Tooltip("Common = everywhere; FloorUnique = only on 'floor'; CharacterSpecial = only for 'character'")]
        public RuneCategory category = RuneCategory.Common;

        [Tooltip("FloorUnique only: the floor where this rune can be offered")]
        public FloorData floor;

        [Tooltip("CharacterSpecial only: the character whose floor offers this rune (with a higher weight)")]
        public CharacterData character;

        [Tooltip("Relative chance to be offered (1 = normal)")]
        [Min(0.01f)] public float weight = 1f;

        [Header("Behaviour")]
        [Tooltip("Prefab with a RuneBehaviour archetype component")]
        public RuneBehaviour behaviourPrefab;

        [Tooltip("Max level of the rune (regular runes: 5)")]
        [Range(1, 5)] public int maxLevel = 5;

        [Tooltip("Stats per level: element 0 = level 1")]
        public RuneLevelStats[] levels = new RuneLevelStats[5];

        public RuneMode Mode => behaviourPrefab is AuraRune ? RuneMode.Aura : RuneMode.Cooldown;

        public int MaxLevel => Mathf.Clamp(Mathf.Min(maxLevel, levels.Length), 1, 5);

        /// <summary>Stats for a level (1-based), clamped to the valid range.</summary>
        public RuneLevelStats GetLevel(int level) => levels[Mathf.Clamp(level, 1, MaxLevel) - 1];

        // Keep the levels array exactly maxLevel long, so the Inspector shows one entry per level
        private void OnValidate()
        {
            if (levels == null) levels = new RuneLevelStats[maxLevel];
            if (levels.Length != maxLevel) Array.Resize(ref levels, maxLevel);
        }
    }
}
