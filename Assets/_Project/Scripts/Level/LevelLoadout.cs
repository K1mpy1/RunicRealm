using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// The choices made before a level: which level of the campaign is played, which character stands on which floor and
    /// the artifact priority of each. Static, so it survives loading the level scene (and restarting it).
    /// The arrays are indexed by (int)FloorTier: 0 = Low, 1 = Middle, 2 = High.
    /// </summary>
    public static class LevelLoadout
    {
        public const int FloorCount = 3;

        public static readonly CharacterData[] Characters = new CharacterData[FloorCount];
        public static readonly ArtifactType[] Priorities = new ArtifactType[FloorCount];

        private static LevelData level;

        /// <summary>False when the level scene is started directly (then the scene's own characters are used).</summary>
        public static bool IsSet { get; private set; }

        /// <summary>The chosen level. Nothing chosen (a scene started directly) = the first level of the campaign.</summary>
        public static LevelData Level
        {
            get
            {
                if (level != null) return level;
                CampaignData campaign = CampaignData.Current;
                return campaign != null && campaign.levels.Count > 0 ? campaign.levels[0] : null;
            }
        }

        /// <summary>Number of the chosen level in the campaign, from 1.</summary>
        public static int LevelNumber => CampaignData.Current != null ? Mathf.Max(0, CampaignData.Current.IndexOf(Level)) + 1 : 1;

        /// <summary>Strength multiplier of all mobs of the chosen level.</summary>
        public static float MobStrength => Level != null ? Level.mobStrength : 1f;

        public static void SelectLevel(LevelData chosen) => level = chosen;

        /// <summary>Waves of this floor on the chosen level.</summary>
        public static WaveConfig WavesOf(FloorData floor)
        {
            if (floor == null) return null;
            WaveConfig waves = Level != null ? Level.WavesOf(floor.tier) : null;
            return waves != null ? waves : floor.waveConfig;
        }

        public static void Set(CharacterData[] characters, ArtifactType[] priorities)
        {
            for (int i = 0; i < FloorCount; i++)
            {
                Characters[i] = characters[i];
                Priorities[i] = priorities[i];
            }
            IsSet = true;
        }

        // Statics survive Play mode restarts when domain reload is off — clear them on start
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsSet = false;
            level = null;
            for (int i = 0; i < FloorCount; i++)
            {
                Characters[i] = null;
                Priorities[i] = ArtifactType.None;
            }
        }
    }
}
