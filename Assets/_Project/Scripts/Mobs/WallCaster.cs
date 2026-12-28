using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Mason attack: every castInterval raises a short curved wall (StonePillar) across the player's way.
    /// The wall itself does not hurt, it breaks the running route. Combine with any movement. Configured by Mob.Init().
    /// </summary>
    public class WallCaster : MonoBehaviour
    {
        private Transform target;
        private Rigidbody2D targetBody;
        private WallSettings settings = new WallSettings();
        private float nextCastIn;

        public void Configure(Transform target, WallSettings settings)
        {
            this.target = target;
            this.settings = settings ?? new WallSettings();
            targetBody = target != null ? target.GetComponent<Rigidbody2D>() : null;

            // Random first cast, so several masons do not cast in sync
            nextCastIn = Random.Range(0.3f, 1f) * this.settings.castInterval;
        }

        private void Update()
        {
            if (target == null || settings.pillarPrefab == null) return;

            nextCastIn -= Time.deltaTime;
            if (nextCastIn > 0f) return;

            Vector2 player = target.position;
            Vector2 velocity = targetBody != null ? targetBody.linearVelocity : Vector2.zero;
            // A standing player has no way to cut; the wall waits until they run
            if (velocity.sqrMagnitude < 1f) return;
            if (((Vector2)transform.position - player).sqrMagnitude > settings.maxDistance * settings.maxDistance) return;

            nextCastIn = settings.castInterval;
            Raise(player + velocity * settings.warningSeconds, velocity.normalized);
        }

        private void Raise(Vector2 reach, Vector2 forward)
        {
            Vector2 center = reach + forward * settings.distanceAhead;
            Vector2 side = new Vector2(-forward.y, forward.x);
            for (int i = 0; i < settings.pillars; i++)
            {
                float offset = (i - (settings.pillars - 1) / 2f) * settings.spacing;
                Vector2 point = center + side * offset - forward * (offset * offset * settings.curve);
                // Stones belong to the mob's floor, so they freeze together with it
                Instantiate(settings.pillarPrefab, point, Quaternion.identity, transform.parent).Init(settings);
            }
        }
    }
}
