using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Leaves a magic trail (TrailZone pieces) behind the mob while Emitting is true.
    /// DashMovement switches it on during a dash; without a DashMovement it emits all the time.
    /// Every time emitting starts, a new trail begins (matters for the once-per-trail Lightning).
    /// Configured by Mob.Init(); all numbers are in TrailSettings.
    /// </summary>
    public class TrailEmitter : MonoBehaviour
    {
        private TrailSettings settings = new TrailSettings();
        private float strength = 1f;
        private bool ignoresDodge;
        private bool ignoresResistance;

        private bool emitting;
        private Vector2 lastDrop;
        private TrailZone.SharedState trail;

        public bool Emitting
        {
            get => emitting;
            set
            {
                if (value && !emitting)
                {
                    trail = new TrailZone.SharedState(); // a fresh trail
                    lastDrop = transform.position;
                    Drop(lastDrop);
                }
                emitting = value;
            }
        }

        public void Configure(TrailSettings settings, float strength, bool ignoresDodge, bool ignoresResistance)
        {
            this.settings = settings ?? new TrailSettings();
            this.strength = strength;
            this.ignoresDodge = ignoresDodge;
            this.ignoresResistance = ignoresResistance;

            // Without a dash the mob leaves a trail wherever it goes
            Emitting = !TryGetComponent(out DashMovement _);
        }

        private void Update()
        {
            if (!emitting) return;

            // Fast mobs can cover several spacings in one frame: drop pieces along the way
            Vector2 position = transform.position;
            while (Vector2.Distance(lastDrop, position) >= settings.spacing)
            {
                lastDrop = Vector2.MoveTowards(lastDrop, position, settings.spacing);
                Drop(lastDrop);
            }
        }

        private void Drop(Vector2 point)
        {
            if (settings.zonePrefab == null) return;

            // Pieces belong to the mob's floor, so they freeze together with it
            TrailZone zone = Instantiate(settings.zonePrefab, point, Quaternion.identity, transform.parent);
            zone.Init(settings, strength, ignoresDodge, ignoresResistance, trail);
        }
    }
}
