using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// One floor of the level: its data, its character and its WaveManager.
    /// An inactive floor is frozen WITHOUT SetActive: its scripts are disabled and its physics bodies
    /// stop simulating, so everything stays exactly where it was (and still renders for the mirror preview).
    /// Put it on the floor root; mobs, pickups and projectiles of the floor must be its children.
    /// </summary>
    public class Floor : MonoBehaviour
    {
        [SerializeField] private FloorData data;
        [SerializeField] private PlayerController character;
        [SerializeField] private WaveManager waves;

        private struct SavedBody
        {
            public Rigidbody2D body;
            public Vector2 velocity;
            public float angularVelocity;
        }

        private readonly List<MonoBehaviour> frozenScripts = new List<MonoBehaviour>();
        private readonly List<SavedBody> frozenBodies = new List<SavedBody>();
        private readonly List<Collider2D> overlaps = new List<Collider2D>();

        public FloorData Data => data;
        public PlayerController Character => character;
        public WaveManager Waves => waves;

        public bool IsActive { get; private set; } = true;

        /// <summary>Stops everything on the floor until Unfreeze.</summary>
        public void Freeze()
        {
            if (!IsActive) return;
            IsActive = false;

            frozenScripts.Clear();
            foreach (MonoBehaviour script in GetComponentsInChildren<MonoBehaviour>())
            {
                if (script == this || !script.enabled) continue;
                frozenScripts.Add(script);
                script.enabled = false;
            }

            frozenBodies.Clear();
            foreach (Rigidbody2D body in GetComponentsInChildren<Rigidbody2D>())
            {
                if (!body.simulated) continue;
                frozenBodies.Add(new SavedBody
                {
                    body = body,
                    velocity = body.linearVelocity,
                    angularVelocity = body.angularVelocity
                });
                body.simulated = false;
            }
        }

        /// <summary>Continues the floor exactly where it stopped.</summary>
        public void Unfreeze()
        {
            if (IsActive) return;
            IsActive = true;

            // Bodies first: scripts that re-enable may read the velocity
            foreach (SavedBody saved in frozenBodies)
            {
                if (saved.body == null) continue; // destroyed while frozen
                saved.body.simulated = true;
                saved.body.linearVelocity = saved.velocity;
                saved.body.angularVelocity = saved.angularVelocity;
            }
            frozenBodies.Clear();

            foreach (MonoBehaviour script in frozenScripts)
            {
                if (script != null) script.enabled = true;
            }
            frozenScripts.Clear();
        }

        /// <summary>Is this world point inside the floor's arena (with a margin from the barriers)?</summary>
        public bool ContainsPoint(Vector2 point, float margin)
        {
            Vector2 center = transform.position;
            Vector2 half = data.arenaSize / 2f - Vector2.one * margin;
            return Mathf.Abs(point.x - center.x) <= half.x && Mathf.Abs(point.y - center.y) <= half.y;
        }

        /// <summary>Is there no wall or obstacle this close to the point? Mobs (moving bodies) and triggers do not count.</summary>
        public bool IsFree(Vector2 point, float radius)
        {
            Physics2D.OverlapCircle(point, radius, ContactFilter2D.noFilter, overlaps);
            foreach (Collider2D other in overlaps)
            {
                bool moving = other.attachedRigidbody != null && other.attachedRigidbody.bodyType != RigidbodyType2D.Static;
                if (!other.isTrigger && !moving) return false;
            }
            return true;
        }
    }
}
