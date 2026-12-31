using UnityEngine;

namespace RunicRealm
{
    /// <summary>Rarity only decides how strong the bonus is.</summary>
    public enum ArtifactRarity
    {
        Common,
        Rare,
        Epic,
    }

    /// <summary>
    /// Artifact data. One asset = one artifact = one stat, with a bonus size per rarity.
    /// Created in the editor: Create → RunicRealm → Artifact Data, then add it to ArtifactConfig.
    /// </summary>
    [CreateAssetMenu(fileName = "ArtifactData", menuName = "RunicRealm/Artifact Data")]
    public class ArtifactData : ScriptableObject
    {
        public string displayName = "New Artifact";

        /// <summary>Name in the language of the game (displayName is the text of the asset itself).</summary>
        public string Title => Loc.Title("Artifact", this, displayName);

        [Tooltip("Which of the 4 groups it belongs to (the group is rolled first, then an artifact inside it)")]
        public ArtifactType type = ArtifactType.Survival;

        [Header("Bonus")]
        public StatType stat = StatType.MaxHealth;

        [Tooltip("Flat: added to the stat. Percent: 0.1 = +10%, negative for cooldown")]
        public StatModifierKind kind = StatModifierKind.Percent;

        public float commonValue = 0.06f;
        public float rareValue = 0.1f;
        public float epicValue = 0.18f;

        /// <summary>The stat change this artifact gives at the given rarity.</summary>
        public StatModifier Bonus(ArtifactRarity rarity)
        {
            float value = rarity == ArtifactRarity.Epic ? epicValue : rarity == ArtifactRarity.Rare ? rareValue : commonValue;
            return new StatModifier(stat, kind, value);
        }
    }
}
