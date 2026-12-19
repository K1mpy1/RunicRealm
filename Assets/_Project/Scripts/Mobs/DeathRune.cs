using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// "A rune inside": when the mob dies, a RuneShard flies out toward the player's position (a bit past it)
    /// and explodes there into a round effect zone. Reusable for any mob; configured by Mob.Init().
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class DeathRune : MonoBehaviour
    {
        private Transform target;
        private DeathRuneSettings settings;
        private float strength = 1f;
        private bool ignoresDodge;
        private bool ignoresResistance;
        private bool released;

        public void Configure(Transform target, DeathRuneSettings settings, float strength,
            bool ignoresDodge, bool ignoresResistance)
        {
            this.target = target;
            this.settings = settings;
            this.strength = strength;
            this.ignoresDodge = ignoresDodge;
            this.ignoresResistance = ignoresResistance;
            GetComponent<Health>().Died += Release;
        }

        private void Release()
        {
            if (released || settings == null || settings.shardPrefab == null || target == null) return;
            released = true;

            Vector2 from = transform.position;
            Vector2 toPlayer = (Vector2)target.position - from;
            Vector2 direction = toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Random.insideUnitCircle.normalized;
            Vector2 landing = (Vector2)target.position + direction * settings.overshoot;

            // The shard belongs to the floor (the mob is about to be destroyed), so it freezes with the floor
            RuneShard shard = Instantiate(settings.shardPrefab, from, Quaternion.identity, transform.parent);
            shard.Launch(from, landing, settings.flightSeconds, settings.zone, strength, ignoresDodge, ignoresResistance);
        }
    }
}
