using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>One rune of an ultra rune's recipe.</summary>
    [Serializable]
    public struct RuneIngredient
    {
        public RuneData rune;

        [Tooltip("Level the rune must have (usually 5, the maximum; lower = an exception)")]
        [Range(1, 5)] public int level;

        public RuneIngredient(RuneData rune, int level)
        {
            this.rune = rune;
            this.level = level;
        }
    }

    /// <summary>
    /// An ultra rune: an ordinary rune with one level plus the recipe it is made of. Creating it on the altar
    /// (UltraRuneSystem) uses up the runes of the recipe. All of them are listed in RunePool.ultraRunes.
    /// "Category" works like for runes: Common = any floor, FloorUnique = only on "floor",
    /// CharacterSpecial = only on the floor of a character that lists it in CharacterData.specialUltraRunes.
    /// Created in the editor: Create → RunicRealm → Ultra Rune Data.
    /// </summary>
    [CreateAssetMenu(fileName = "UltraRuneData", menuName = "RunicRealm/Ultra Rune Data")]
    public class UltraRuneData : RuneData
    {
        [Header("Recipe")]
        [Tooltip("2–3 runes that merge into this one and disappear")]
        public List<RuneIngredient> recipe = new List<RuneIngredient>();

        /// <summary>Permanent name for the save file: do not rename the asset later.</summary>
        public string Id => name;
    }
}
