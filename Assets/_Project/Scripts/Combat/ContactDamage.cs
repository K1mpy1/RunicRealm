using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Deals damage to the player while touching them, at most once per interval.
    /// Reusable for any mob that "rams" the player. Configured by Mob.Init().
    /// </summary>
    public class ContactDamage : MonoBehaviour
    {
        [Tooltip("Only objects with this tag take contact damage")]
        [SerializeField] private string targetTag = "Player";

        private float damage;
        private float interval;
        private bool ignoresDodge;
        private bool ignoresResistance;
        private float nextHitTime;

        /// <summary>While true, touching the target deals no damage (e.g. a flanker between its attacks).</summary>
        public bool Suspended { get; set; }

        /// <summary>Fired every time the mob reaches the target with a hit (also when the hit is dodged).</summary>
        public event System.Action HitTarget;

        public void Configure(float damage, float interval, bool ignoresDodge, bool ignoresResistance)
        {
            this.damage = damage;
            this.interval = interval;
            this.ignoresDodge = ignoresDodge;
            this.ignoresResistance = ignoresResistance;
        }

        // Stay (not Enter): a mob pressed against the player keeps hitting every interval
        private void OnCollisionStay2D(Collision2D collision)
        {
            if (Suspended || Time.time < nextHitTime) return;
            if (!collision.gameObject.CompareTag(targetTag)) return;
            if (!collision.gameObject.TryGetComponent(out Health target)) return;

            target.TakeDamage(new DamageInfo(damage, ignoresDodge, ignoresResistance, gameObject));
            nextHitTime = Time.time + interval;
            HitTarget?.Invoke();
        }
    }
}
