using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// All characters of the game and which of them are available from the start.
    /// The others are bought in the shop for shards (ShopPage) and stay unlocked in the save.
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
            [Tooltip("Price in the shop, shards (for characters that are not unlocked at the start)")]
            [Min(0)] public int price;
        }

        [Tooltip("For testing: every character can be picked. Is not written to the save, so turning it off locks them again")]
        public bool everyoneUnlockedForTesting;

        public List<Entry> characters = new List<Entry>();

        /// <summary>Characters the player can pick now.</summary>
        public List<CharacterData> Unlocked() => Collect(everyoneUnlockedForTesting);

        /// <summary>Characters that are really unlocked, without the testing switch (this is what goes into the save).</summary>
        public List<CharacterData> UnlockedForGood() => Collect(false);

        private List<CharacterData> Collect(bool everyone)
        {
            var result = new List<CharacterData>();
            foreach (Entry entry in characters)
            {
                if (entry == null || entry.character == null || result.Contains(entry.character)) continue;
                if (everyone || entry.unlockedAtStart || SaveSystem.IsUnlocked(entry.character)) result.Add(entry.character);
            }
            return result;
        }
    }
}
