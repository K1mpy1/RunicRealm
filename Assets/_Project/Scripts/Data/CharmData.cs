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
        CharmXp,  // charm XP gain
        Projectiles, // extra projectiles / strikes / satellites of every rune that has them (whole number)
        Lifesteal // part of the runes' damage that heals the character
    }

    /// <summary>Which roll a charm belongs to (see CharmConfig chances).</summary>
    public enum CharmGroup
    {
        Major, // damage, radius, range
        Minor, // cooldown, charm XP, lifesteal
        Rare   // extra projectile: the rarest roll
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

        /// <summary>Name in the language of the game (displayName is the text of the asset itself).</summary>
        public string Title => Loc.Title("Charm", this, displayName);
        public string Summary => Loc.Summary("Charm", this, description);

        public CharmType type;

        [Tooltip("Major: the frequent roll (damage, radius, range). Minor: the less frequent one (cooldown, charm XP, lifesteal). Rare: CharmConfig.rareChance")]
        public CharmGroup group;

        [Tooltip("Bonus per pick as a fraction: 0.15 = +15% (for Cooldown: 15% shorter). Projectiles: a whole number, 1 = +1 projectile")]
        [Min(0f)] public float bonusPerPick = 0.15f;
    }
}
