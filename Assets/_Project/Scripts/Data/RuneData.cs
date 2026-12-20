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
        CharacterSpecial  // only on the floor of a character that lists it (CharacterData.specialRunes), with a higher weight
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

        [Tooltip("How long the rune's effect lasts, seconds (the barrier of satellites)")]
        [Min(0f)] public float effectSeconds;

        [Tooltip("How fast the rune pushes mobs away, units per second (the barrier of satellites)")]
        [Min(0f)] public float pushSpeed;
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

        [Header("Look")]
        [Tooltip("Color of the rune in the menus and of its effects in battle")]
        public Color color = new Color(1f, 0.9f, 0.3f);

        [Tooltip("Symbol of the rune: a few straight lines, each is x1, y1, x2, y2 (coordinates from −1 to 1)")]
        public Vector4[] symbol = new Vector4[0];

        [Header("Pool")]
        [Tooltip("Common = everywhere; FloorUnique = only on 'floor'; CharacterSpecial = only on the floor of a character that lists it in CharacterData.specialRunes")]
        public RuneCategory category = RuneCategory.Common;

        [Tooltip("FloorUnique only: the floor where this rune can be offered")]
        public FloorData floor;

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
