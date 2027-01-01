using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// The campaign: the levels in the order they are played. A level opens when the one before it is completed.
    /// The asset lies in Resources/Campaign, so menus and the battle find it without a link in the scene.
    /// </summary>
    [CreateAssetMenu(fileName = "Campaign", menuName = "RunicRealm/Campaign")]
    public class CampaignData : ScriptableObject
    {
        [Tooltip("Levels in the order they are played; the first one is always open")]
        public List<LevelData> levels = new List<LevelData>();

        [Tooltip("For testing: every level can be played at once. Turn it off before a release")]
        public bool allLevelsOpenForTesting;

        private static CampaignData current;

        /// <summary>The campaign of the game; null (with an error) if the asset is missing.</summary>
        public static CampaignData Current
        {
            get
            {
                if (current != null) return current;
                current = Resources.Load<CampaignData>("Campaign");
                if (current == null)
                    Debug.LogError("CampaignData: Resources/Campaign is missing. Run the menu RunicRealm → Build Campaign");
                return current;
            }
        }

        public int IndexOf(LevelData level) => levels.IndexOf(level);

        /// <summary>The level after this one, or null after the last.</summary>
        public LevelData Next(LevelData level)
        {
            int index = IndexOf(level);
            return index >= 0 && index + 1 < levels.Count ? levels[index + 1] : null;
        }

        public bool IsOpen(LevelData level)
        {
            int index = IndexOf(level);
            return index == 0 || index > 0 && (allLevelsOpenForTesting || IsCompleted(level) || IsCompleted(levels[index - 1]));
        }

        public static bool IsCompleted(LevelData level) => level != null && SaveSystem.IsLevelCompleted(level.id);

        /// <summary>Waves of this floor tier on every level, in the order of the campaign.</summary>
        public List<WaveConfig> AllWavesOf(FloorTier tier)
        {
            var result = new List<WaveConfig>();
            foreach (LevelData level in levels)
            {
                WaveConfig waves = level != null ? level.WavesOf(tier) : null;
                if (waves != null) result.Add(waves);
            }
            return result;
        }
    }
}
