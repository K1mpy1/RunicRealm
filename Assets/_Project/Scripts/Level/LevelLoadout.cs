using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// The choice made on the preparation screen: which character stands on which floor and the
    /// artifact priority of each. Static, so it survives loading the level scene (and restarting it).
    /// Indexed by (int)FloorTier: 0 = Low, 1 = Middle, 2 = High.
    /// </summary>
    public static class LevelLoadout
    {
        public const int FloorCount = 3;

        public static readonly CharacterData[] Characters = new CharacterData[FloorCount];
        public static readonly ArtifactType[] Priorities = new ArtifactType[FloorCount];

        /// <summary>False when the level scene is started directly (then the scene's own characters are used).</summary>
        public static bool IsSet { get; private set; }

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
            for (int i = 0; i < FloorCount; i++)
            {
                Characters[i] = null;
                Priorities[i] = ArtifactType.None;
            }
        }
    }
}
