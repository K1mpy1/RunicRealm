using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// All talents of the game, in the order they are shown. A bought talent is open for every character, each of them has one chosen.
    /// The asset lies in Resources/Talents, so menus and the battle find it without a link in the scene.
    /// </summary>
    [CreateAssetMenu(fileName = "Talents", menuName = "RunicRealm/Talent Roster")]
    public class TalentRoster : ScriptableObject
    {
        public List<TalentData> talents = new List<TalentData>();

        private static TalentRoster current;

        /// <summary>The talents of the game; null (with an error) if the asset is missing.</summary>
        public static TalentRoster Current
        {
            get
            {
                if (current != null) return current;
                current = Resources.Load<TalentRoster>("Talents");
                if (current == null)
                    Debug.LogError("TalentRoster: Resources/Talents is missing. Run the menu RunicRealm → Build Talents");
                return current;
            }
        }

        public static bool IsOpen(TalentData talent) => talent != null && (talent.unlockedAtStart || SaveSystem.IsUnlocked(talent));

        /// <summary>The talent chosen for this character; nothing chosen yet = the first open one.</summary>
        public static TalentData Of(CharacterData character)
        {
            if (character == null || Current == null) return null;
            string chosen = SaveSystem.TalentOf(character);
            return Current.talents.Find(t => IsOpen(t) && t.Id == chosen) ?? Current.talents.Find(IsOpen);
        }
    }
}
