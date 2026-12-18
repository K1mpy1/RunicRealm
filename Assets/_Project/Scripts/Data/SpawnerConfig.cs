using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Settings for the simple test spawner. Will be replaced by WaveConfig when waves are implemented.
    /// Created in the editor: Create → RunicRealm → Spawner Config.
    /// </summary>
    [CreateAssetMenu(fileName = "SpawnerConfig", menuName = "RunicRealm/Spawner Config")]
    public class SpawnerConfig : ScriptableObject
    {
        [Tooltip("Which mob to spawn")]
        public MobData mob;

        [Tooltip("Seconds between spawns")]
        [Min(0.05f)] public float spawnInterval = 1.5f;

        [Tooltip("No new spawns while this many mobs are alive")]
        [Min(1)] public int maxAlive = 20;

        [Tooltip("Spawn distance from the player, min..max units")]
        [Min(0f)] public float minDistance = 12f;
        [Min(0f)] public float maxDistance = 18f;
    }
}
