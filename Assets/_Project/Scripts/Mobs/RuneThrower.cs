using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Trapper attack: every throwInterval sends a RuneShard ahead of the running player; it leaves a long-lasting
    /// effect zone. Zones pile up on the player's route, so circling in one place stops working.
    /// Combine with any movement. Configured by Mob.Init().
    /// </summary>
    public class RuneThrower : MonoBehaviour
    {
        private Transform target;
        private Rigidbody2D targetBody;
        private ThrowSettings settings = new ThrowSettings();
        private float damageFactor = 1f;
        private bool ignoresDodge;
        private bool ignoresResistance;
        private float nextThrowIn;

        public void Configure(Transform target, ThrowSettings settings, float damageFactor, bool ignoresDodge, bool ignoresResistance)
        {
            this.target = target;
            this.settings = settings ?? new ThrowSettings();
            this.damageFactor = damageFactor;
            this.ignoresDodge = ignoresDodge;
            this.ignoresResistance = ignoresResistance;
            targetBody = target != null ? target.GetComponent<Rigidbody2D>() : null;

            // Random first throw, so several trappers do not throw in sync
            nextThrowIn = Random.Range(0.3f, 1f) * this.settings.throwInterval;
        }

        private void Update()
        {
            if (target == null || settings.shardPrefab == null) return;

            nextThrowIn -= Time.deltaTime;
            if (nextThrowIn > 0f) return;

            Vector2 from = transform.position;
            Vector2 player = target.position;
            if ((player - from).sqrMagnitude > settings.maxDistance * settings.maxDistance) return; // keep it ready

            nextThrowIn = settings.throwInterval;
            Vector2 velocity = targetBody != null ? targetBody.linearVelocity : Vector2.zero;
            // The shard belongs to the mob's floor, so it freezes together with it
            RuneShard shard = Instantiate(settings.shardPrefab, from, Quaternion.identity, transform.parent);
            shard.Launch(from, player + velocity * settings.leadSeconds, settings.flightSeconds, settings.zone,
                damageFactor, ignoresDodge, ignoresResistance);
        }
    }
}
