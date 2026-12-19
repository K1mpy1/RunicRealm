using UnityEngine;

namespace RunicRealm
{
    /// <summary>What a charm modifies.</summary>
    public enum CharmType
    {
        Damage,   // rune damage
        Radius,   // rune area radius
        Range,    // rune range
        Cooldown, // rune cooldown (the bonus makes it shorter)
        CharmXp   // charm XP gain
    }

    /// <summary>Which roll a charm belongs to (see CharmConfig chances).</summary>
    public enum CharmGroup
    {
        Major, // damage, radius, range
        Minor  // cooldown, charm XP
    }

    /// <summary>
    /// One charm: a permanent-for-the-level modifier of all runes. One asset = one charm type;
    /// taking it again stacks it. Created in the editor: Create → RunicRealm → Charm Data.
    /// </summary>
    [CreateAssetMenu(fileName = "CharmData", menuName = "RunicRealm/Charm Data")]
    public class CharmData : ScriptableObject
    {
        public string displayName = "New Charm";

        [TextArea] public string description;

        public CharmType type;

        [Tooltip("Major: the frequent roll (damage, radius, range). Minor: the rare roll (cooldown, charm XP)")]
        public CharmGroup group;

        [Tooltip("Bonus per pick as a fraction: 0.15 = +15% (for Cooldown: 15% shorter)")]
        [Min(0f)] public float bonusPerPick = 0.15f;
    }
}
