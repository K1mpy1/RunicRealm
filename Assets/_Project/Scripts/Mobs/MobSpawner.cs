using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Simple test spawner: every interval spawns a mob on a ring around the player, inside the arena.
    /// Place it on the arena object (the arena center is this object's position).
    /// </summary>
    public class MobSpawner : MonoBehaviour
    {
        [SerializeField] private SpawnerConfig config;

        [Tooltip("Arena size is read from here, so mobs never spawn behind the barriers")]
        [SerializeField] private FloorData floorData;

        [Tooltip("Who the mobs chase")]
        [SerializeField] private Health player;

        [Tooltip("Keep spawn points this far away from the barriers")]
        [Min(0f)]
        [SerializeField] private float edgeMargin = 2f;

        private readonly List<Mob> alive = new List<Mob>();
        private float nextSpawnTime;

        private void Start()
        {
            if (config != null) nextSpawnTime = Time.time + config.spawnInterval;
        }

        private void Update()
        {
            if (config == null || config.mob == null || player == null || player.IsDead) return;
            if (Time.time < nextSpawnTime) return;

            nextSpawnTime = Time.time + config.spawnInterval;

            alive.RemoveAll(m => m == null); // destroyed mobs become null
            if (alive.Count >= config.maxAlive) return;

            Spawn();
        }

        private void Spawn()
        {
            Vector2 position = PickSpawnPoint();
            Mob mob = Instantiate(config.mob.prefab, position, Quaternion.identity, transform);
            mob.Init(config.mob, player.transform);
            alive.Add(mob);
        }

        private Vector2 PickSpawnPoint()
        {
            Vector2 direction = Random.insideUnitCircle.normalized;
            if (direction == Vector2.zero) direction = Vector2.right;

            float distance = Random.Range(config.minDistance, config.maxDistance);
            Vector2 point = (Vector2)player.transform.position + direction * distance;

            // Clamp into the arena, so a mob never appears inside or behind a wall
            Vector2 center = transform.position;
            Vector2 half = floorData.arenaSize / 2f - Vector2.one * edgeMargin;
            point.x = Mathf.Clamp(point.x, center.x - half.x, center.x + half.x);
            point.y = Mathf.Clamp(point.y, center.y - half.y, center.y + half.y);
            return point;
        }
    }
}
