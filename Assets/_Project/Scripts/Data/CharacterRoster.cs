using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// All characters of the game and which of them are available from the start.
    /// (Unlocking the rest is an open question in the design doc; saves will store it later.)
    /// Created in the editor: Create → RunicRealm → Character Roster.
    /// </summary>
    [CreateAssetMenu(fileName = "CharacterRoster", menuName = "RunicRealm/Character Roster")]
    public class CharacterRoster : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public CharacterData character;
            [Tooltip("Available on the preparation screen without unlocking")]
            public bool unlockedAtStart = true;
        }

        public List<Entry> characters = new List<Entry>();

        /// <summary>Characters the player can pick now.</summary>
        public List<CharacterData> Unlocked()
        {
            var result = new List<CharacterData>();
            foreach (Entry entry in characters)
            {
                if (entry != null && entry.character != null && entry.unlockedAtStart && !result.Contains(entry.character))
                    result.Add(entry.character);
            }
            return result;
        }
    }
}
