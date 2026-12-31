using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>How a rune triggers. Derived from its behaviour prefab, never set by hand.</summary>
    public enum RuneMode
    {
        Cooldown, // fires automatically once per cooldown
        Aura      // always active
    }

    /// <summary>Pattern of the zones and auras of a rune (the Zone shader). The numbers are used by the shader.</summary>
    public enum RuneElement
    {
        Auto = 0, // chosen by what the rune does, see RuneData.Element
        Mist = 1,
        Fire = 2,
        Ice = 3,
        Poison = 4,
        Void = 5,
        Lightning = 6,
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

        [Tooltip("Radius of the explosion when a satellite touches something, units. 0 = satellites do not explode")]
        [Min(0f)] public float blastRadius;

        [Tooltip("Seconds a satellite needs to stop the next bullet; it hits mobs all the time. 0 = stops every bullet it touches")]
        [Min(0f)] public float blockCooldown;

        [Tooltip("Projectile speed, units per second")]
        [Min(0f)] public float projectileSpeed;

        [Tooltip("Projectiles / targets / blows / spirits per activation. 0 = the rune has nothing to count, " +
                 "so the +1 projectile charm does not touch it")]
        [Min(0)] public int projectileCount;

        [Tooltip("How long the rune's effect lasts, seconds (the barrier of satellites, a zone, a wall)")]
        [Min(0f)] public float effectSeconds;

        [Tooltip("How fast the rune moves mobs, units per second: pushes away (barrier, wall) or pulls in (a zone)")]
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

        /// <summary>Name in the language of the game (displayName is the text of the asset itself).</summary>
        public string Title => Loc.Title("Rune", this, displayName);
        public string Summary => Loc.Summary("Rune", this, description);

        [Header("Look")]
        [Tooltip("Color of the rune in the menus and of its effects in battle")]
        public Color color = new Color(1f, 0.9f, 0.3f);

        [Tooltip("Pattern of its zones and auras. Auto: pulls mobs in = Void, burns = Fire, slows = Ice, weakens = Void, otherwise Mist")]
        public RuneElement element = RuneElement.Auto;

        [Tooltip("Symbol of the rune: a few straight lines, each is x1, y1, x2, y2 (coordinates from −1 to 1)")]
        public Vector4[] symbol = new Vector4[0];

        [Header("Build")]
        [Tooltip("Play style of the rune: runes of one build are offered together more often and grow from the same stats")]
        public RuneBuild build = RuneBuild.None;

        [Tooltip("Stats of the character that make this rune stronger (HP for auras, speed for blows, ...)")]
        public List<StatScaling> scaling = new List<StatScaling>();

        [Tooltip("What a hit does besides the damage: slow, crit, healing, ...")]
        public RuneEffects effects;

        [Tooltip("Stats the character gets while carrying the rune, per rune level: +0.03 at level 5 = +0.15")]
        public List<StatModifier> passivePerLevel = new List<StatModifier>();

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

        /// <summary>Pattern of the zones and auras with Auto resolved.</summary>
        public RuneElement Element =>
            element != RuneElement.Auto ? element
            : levels.Length > 0 && levels[0].pushSpeed > 0f ? RuneElement.Void
            : effects.burnSeconds > 0f ? RuneElement.Fire
            : effects.slowSeconds > 0f ? RuneElement.Ice
            : effects.vulnerabilitySeconds > 0f ? RuneElement.Void
            : RuneElement.Mist;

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
