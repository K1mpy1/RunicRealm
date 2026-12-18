using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Root component of every mob. Takes MobData and pushes the numbers into the
    /// behaviour components on the same object (Health, movement, attacks).
    /// On death drops charm XP and destroys itself. Keeps a list of living mobs for targeting.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class Mob : MonoBehaviour
    {
        private static readonly List<Mob> active = new List<Mob>();

        /// <summary>All mobs currently in the scene.</summary>
        public static IReadOnlyList<Mob> Active => active;

        public MobData Data { get; private set; }
        public Health Health { get; private set; }

        // Static lists survive Play mode restarts when domain reload is off — clear them on start
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => active.Clear();

        private void Awake()
        {
            Health = GetComponent<Health>();
        }

        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);

        public void Init(MobData data, Transform target)
        {
            Data = data;
            transform.localScale = Vector3.one * data.size;

            Health.Initialize(data.maxHealth, data.dodgeChance, data.damageResistance);
            Health.Died += OnDied;

            // Behaviour components are optional: a mob gets only the ones on its prefab
            if (TryGetComponent(out ChaseMovement chase)) chase.Configure(target, data.moveSpeed);
            if (TryGetComponent(out ContactDamage contact))
                contact.Configure(data.contactDamage, data.contactInterval, data.ignoresDodge, data.ignoresResistance);
        }

        /// <summary>Up to <paramref name="count"/> living mobs within range, nearest first.</summary>
        public static List<Mob> FindNearest(Vector2 position, float range, int count)
        {
            var result = new List<Mob>();
            float rangeSqr = range * range;

            foreach (Mob mob in active)
            {
                if (mob.Health.IsDead) continue;
                if (((Vector2)mob.transform.position - position).sqrMagnitude <= rangeSqr) result.Add(mob);
            }

            result.Sort((a, b) =>
                ((Vector2)a.transform.position - position).sqrMagnitude
                .CompareTo(((Vector2)b.transform.position - position).sqrMagnitude));

            if (result.Count > count) result.RemoveRange(count, result.Count - count);
            return result;
        }

        private void OnDied()
        {
            if (Data.xpOrbPrefab != null && Data.charmXp > 0f)
            {
                XpOrb orb = Instantiate(Data.xpOrbPrefab, transform.position, Quaternion.identity);
                orb.Init(Data.charmXp);
            }
            Destroy(gameObject);
        }
    }
}
