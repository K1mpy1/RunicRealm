using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Floor data. For now only the arena size; waves, mobs and unique runes will be added later.
    /// Created in the editor: Create → RunicRealm → Floor Data.
    /// </summary>
    [CreateAssetMenu(fileName = "FloorData", menuName = "RunicRealm/Floor Data")]
    public class FloorData : ScriptableObject
    {
        [Tooltip("Floor name shown in the UI")]
        public string displayName = "New Floor";

        [Header("Arena")]
            [Tooltip("Size of the playable area inside the barriers, in units")]
        public Vector2 arenaSize = new Vector2(100f, 100f);

        [Tooltip("Thickness of the barriers along the edges")]
        [Min(0.1f)]
        public float wallThickness = 2f;

        [Header("Waves")]
        [Tooltip("Waves of this floor")]
        public WaveConfig waveConfig;
    }
}
