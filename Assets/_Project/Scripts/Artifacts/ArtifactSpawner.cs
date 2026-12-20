using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Drops artifacts on one floor: one at a time, at a random free point, a while after the previous one
    /// was picked up. The type odds depend on the floor's bonus type and its character's priority.
    /// Put it on the floor root next to Floor: when the floor freezes, the timer stops with it.
    /// </summary>
    [RequireComponent(typeof(Floor))]
    public class ArtifactSpawner : MonoBehaviour
    {
        private const int PlacementAttempts = 60;

        [SerializeField] private ArtifactConfig config;

        [Tooltip("Type odds (base / floor bonus / priority weights)")]
        [SerializeField] private BalanceConfig balance;

        [SerializeField] private ArtifactPickup pickupPrefab;

        private readonly List<Collider2D> overlaps = new List<Collider2D>();
        private Floor floor;
        private ArtifactPickup current;
        private float timeLeft;

        private void Awake()
        {
            floor = GetComponent<Floor>();
            if (config == null || balance == null || pickupPrefab == null)
            {
                Debug.LogError("ArtifactSpawner: ArtifactConfig, BalanceConfig or pickup prefab is not assigned", this);
                enabled = false;
                return;
            }
            timeLeft = config.RollInterval();
        }

        private void Update()
        {
            if (current != null) return; // the previous one is still lying there

            // The character's "artifact spawn rate" stat makes the timer run faster
            timeLeft -= Time.deltaTime * floor.Character.Stats.Get(StatType.ArtifactSpawnRate);
            if (timeLeft > 0f) return;

            // No free point this frame: try again on the next one
            if (TryFindPoint(out Vector2 point)) Spawn(point);
        }

        private void Spawn(Vector2 point)
        {
            timeLeft = config.RollInterval(); // runs only after this artifact is picked up

            ArtifactRoll? roll = config.Roll(balance, floor.Data.bonusArtifactType, floor.Character.Stats.ArtifactPriority);
            if (roll == null) return;

            current = Instantiate(pickupPrefab, point, pickupPrefab.transform.rotation, transform);
            current.Init(roll.Value, config.Of(roll.Value.rarity).color);
            Debug.Log($"[ArtifactSpawner] {floor.Data.displayName}: {roll.Value.data.displayName} ({roll.Value.rarity}) at {point}");
        }

        /// <summary>A random point inside the barriers, away from the character and not inside an obstacle.</summary>
        private bool TryFindPoint(out Vector2 point)
        {
            Vector2 center = floor.transform.position;
            Vector2 half = Vector2.Max(Vector2.zero, floor.Data.arenaSize / 2f - Vector2.one * config.edgeMargin);
            Vector2 character = floor.Character.transform.position;

            for (int i = 0; i < PlacementAttempts; i++)
            {
                point = center + new Vector2(Random.Range(-half.x, half.x), Random.Range(-half.y, half.y));
                if (Vector2.Distance(point, character) >= config.minDistanceFromCharacter && IsFree(point)) return true;
            }
            point = default;
            return false;
        }

        /// <summary>Walls and obstacles block the point; mobs (moving bodies) and triggers do not.</summary>
        private bool IsFree(Vector2 point)
        {
            Physics2D.OverlapCircle(point, config.clearRadius, ContactFilter2D.noFilter, overlaps);
            foreach (Collider2D other in overlaps)
            {
                bool moving = other.attachedRigidbody != null && other.attachedRigidbody.bodyType != RigidbodyType2D.Static;
                if (!other.isTrigger && !moving) return false;
            }
            return true;
        }
    }
}
