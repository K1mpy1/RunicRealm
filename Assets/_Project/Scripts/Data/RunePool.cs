using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// All runes that can be offered after a wave, and the rules for picking the choices.
    /// Categories: Common (everywhere), FloorUnique (only on its floor),
    /// CharacterSpecial (only on the character's floor, with a weight multiplier).
    /// Created in the editor: Create → RunicRealm → Rune Pool.
    /// </summary>
    [CreateAssetMenu(fileName = "RunePool", menuName = "RunicRealm/Rune Pool")]
    public class RunePool : ScriptableObject
    {
        [Tooltip("Every rune of the game that can appear in the reward choice")]
        public List<RuneData> runes = new List<RuneData>();

        [Tooltip("How many options the reward screen shows")]
        [Min(1)] public int choiceCount = 3;

        [Tooltip("Character-special runes get their weight multiplied by this (they are offered more often)")]
        [Min(1f)] public float characterSpecialWeightMultiplier = 3f;

        /// <summary>
        /// Picks up to choiceCount different runes by weight. A rune is eligible if the character
        /// does not have it at max level and its category fits the current floor and character.
        /// Both new runes and level-ups of owned runes come out of the same roll.
        /// </summary>
        public List<RuneData> Roll(RuneSystem owner, FloorData floor, CharacterData character)
        {
            var candidates = new List<RuneData>();
            var weights = new List<float>();

            foreach (RuneData rune in runes)
            {
                if (rune == null || rune.behaviourPrefab == null || candidates.Contains(rune)) continue;
                if (!owner.CanTake(rune)) continue;

                float weight = WeightOf(rune, floor, character);
                if (weight <= 0f) continue;

                candidates.Add(rune);
                weights.Add(weight);
            }

            var result = new List<RuneData>();
            while (result.Count < choiceCount && candidates.Count > 0)
            {
                float total = 0f;
                foreach (float w in weights) total += w;

                float roll = Random.value * total;
                int index = candidates.Count - 1;
                for (int i = 0; i < weights.Count; i++)
                {
                    roll -= weights[i];
                    if (roll <= 0f) { index = i; break; }
                }

                result.Add(candidates[index]);
                candidates.RemoveAt(index);
                weights.RemoveAt(index);
            }
            return result;
        }

        private static bool IsSpecialOf(RuneData rune, CharacterData character) =>
            character != null && character.specialRunes != null && character.specialRunes.Contains(rune);

        /// <summary>0 means "cannot be offered here".</summary>
        private float WeightOf(RuneData rune, FloorData floor, CharacterData character)
        {
            switch (rune.category)
            {
                case RuneCategory.FloorUnique:
                    return rune.floor != null && rune.floor == floor ? rune.weight : 0f;
                case RuneCategory.CharacterSpecial:
                    // Offered only while the character who owns it is the one on this floor
                    return IsSpecialOf(rune, character) ? rune.weight * characterSpecialWeightMultiplier : 0f;
                default:
                    // A common rune that a character lists as special still gets the higher weight on their floor
                    return IsSpecialOf(rune, character) ? rune.weight * characterSpecialWeightMultiplier : rune.weight;
            }
        }
    }
}
