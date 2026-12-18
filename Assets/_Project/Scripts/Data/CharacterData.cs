using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Character data. One asset = one character.
    /// Created in the editor: Create → RunicRealm → Character Data.
    /// </summary>
    [CreateAssetMenu(fileName = "CharacterData", menuName = "RunicRealm/Character Data")]
    public class CharacterData : ScriptableObject
    {
        [Tooltip("Character name shown in the UI")]
        public string displayName = "New Character";

        [Header("Movement")]
        [Tooltip("Base movement speed, units per second")]
        [Min(0f)]
        public float moveSpeed = 8f;

        [Tooltip("Radius within which charm XP is pulled in, in units")]
        [Min(0f)]
        public float pickupRadius = 1.5f;

        [Header("Runes")]
        [Tooltip("Rune the character starts every level with")]
        public RuneData startingRune;

        [Header("Survival")]
        [Tooltip("Base maximum HP")]
        [Min(1f)]
        public float maxHealth = 100f;

        [Tooltip("Chance to fully avoid a hit, 0..1")]
        [Range(0f, 1f)]
        public float dodgeChance = 0.1f;

        [Tooltip("Fraction of incoming damage removed, 0..1")]
        [Range(0f, 1f)]
        public float damageResistance = 0.1f;
    }
}
