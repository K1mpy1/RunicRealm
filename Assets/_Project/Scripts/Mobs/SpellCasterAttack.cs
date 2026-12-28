using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Mage attack: every castInterval marks one or more circles at the player's position (SpellZone).
    /// Each circle hits once after a warning delay, so the player can step out. Reusable for mages and bosses;
    /// combine with any movement (mages: ChaseMovement with a keep distance). Configured by Mob.Init().
    /// </summary>
    public class SpellCasterAttack : MonoBehaviour
    {
        private Transform target;
        private SpellSettings settings = new SpellSettings();
        private float damage;
        private bool ignoresDodge;
        private bool ignoresResistance;
        private float nextCastIn;

        public void Configure(Transform target, SpellSettings settings, float strength,
            bool ignoresDodge, bool ignoresResistance)
        {
            this.target = target;
            this.settings = settings ?? new SpellSettings();
            damage = this.settings.damage * strength;
            this.ignoresDodge = ignoresDodge;
            this.ignoresResistance = ignoresResistance;

            // Random first cast, so a group of mages does not cast in sync
            nextCastIn = Random.Range(0.3f, 1f) * this.settings.castInterval;
        }

        private void Update()
        {
            if (target == null || settings.zonePrefab == null) return;

            nextCastIn -= Time.deltaTime;
            if (nextCastIn > 0f) return;

            Vector2 targetPos = target.position;
            float maxDistance = settings.maxCastDistance;
            if (((Vector2)transform.position - targetPos).sqrMagnitude > maxDistance * maxDistance) return; // keep it ready

            nextCastIn = settings.castInterval;
            Vector2 ahead = settings.extraLeadSeconds > 0f && target.TryGetComponent(out Rigidbody2D targetBody)
                ? targetPos + targetBody.linearVelocity * settings.extraLeadSeconds : targetPos;
            for (int i = 0; i < settings.circlesPerCast; i++)
            {
                Vector2 point = i == 0 ? targetPos : ahead + Random.insideUnitCircle * settings.scatter;
                // Circles belong to the mob's floor, so they freeze together with it
                SpellZone zone = Instantiate(settings.zonePrefab, point, Quaternion.identity, transform.parent);
                zone.Init(settings, new DamageInfo(damage, ignoresDodge, ignoresResistance, gameObject));
            }
        }
    }
}
