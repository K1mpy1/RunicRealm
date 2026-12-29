using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Character data. One asset = one character: class, base stats, class buff, starting and special runes.
    /// Created in the editor: Create → RunicRealm → Character Data.
    /// </summary>
    [CreateAssetMenu(fileName = "CharacterData", menuName = "RunicRealm/Character Data")]
    public class CharacterData : ScriptableObject
    {
        [Tooltip("Permanent id in the save file. Empty = the asset's file name; before renaming the file, write its old name here")]
        [SerializeField] private string saveId;

        /// <summary>How this character is called in the save file.</summary>
        public string Id => string.IsNullOrEmpty(saveId) ? name : saveId;

        [Tooltip("Character name shown in the UI")]
        public string displayName = "New Character";

        [TextArea] public string description;

        [Tooltip("Sprite color of the character")]
        public Color color = Color.white;

        [Tooltip("The character's own sign: a few straight lines, each is x1, y1, x2, y2 (from −1 to 1). Empty = the sign of the class")]
        public Vector4[] symbol = new Vector4[0];

        [Tooltip("Play style the character is made for (shown on the preparation screen)")]
        public RuneBuild build = RuneBuild.None;

        [Header("Class")]
        [Tooltip("Upper: buffed on the High floor. Lower: on the Low floor. General: the same buff on any floor")]
        public CharacterClass characterClass = CharacterClass.General;

        [Tooltip("Applied while the class buff is active (see characterClass)")]
        public List<StatModifier> classBuff = new List<StatModifier>();

        [Header("Stats")]
        public CharacterBaseStats baseStats = new CharacterBaseStats();

        [Tooltip("Artifact type preselected for this character on the preparation screen")]
        public ArtifactType defaultArtifactPriority = ArtifactType.Survival;

        [Header("Runes")]
        [Tooltip("Rune the character starts every level with")]
        public RuneData startingRune;

        [Tooltip("The character's own runes: offered only on this character's floor, with a higher weight (RunePool)")]
        public List<RuneData> specialRunes = new List<RuneData>();

        /// <summary>Is the class buff active on a floor of this tier?</summary>
        public bool ClassBuffActiveOn(FloorTier tier)
        {
            switch (characterClass)
            {
                case CharacterClass.Upper: return tier == FloorTier.High;
                case CharacterClass.Lower: return tier == FloorTier.Low;
                default: return true;
            }
        }
    }
}
