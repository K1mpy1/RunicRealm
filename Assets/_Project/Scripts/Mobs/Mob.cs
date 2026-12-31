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

        /// <summary>Moves the mob to another place (off screen); it then attacks from there.</summary>
        public void Relocate(Vector2 point)
        {
            transform.position = point;
            if (TryGetComponent(out Rigidbody2D body)) body.position = point;
            if (TryGetComponent(out ChaseMovement chase)) chase.TakeSide();
            if (TryGetComponent(out ZigzagMovement zigzag)) zigzag.TakeSide();
        }

        public bool IsBoss => TryGetComponent(out BossPhases _);

        /// <summary>Strength multiplier this mob was spawned with; HP, damage and XP are derived from it.</summary>
        public float Strength { get; private set; } = 1f;

        /// <summary>Multiplier of everything this mob hurts with: touch, bullets, spells, zones.</summary>
        public float DamageFactor { get; private set; } = 1f;

        /// <summary>How well this mob surrounds the player with the others, 0..1.</summary>
        public float Teamwork { get; private set; } = 1f;

        /// <param name="strength">Wave growth; fixed for the mob's whole life.</param>
        /// <param name="tint">Optional color, e.g. to tell waves apart.</param>
        /// <param name="healthFactor">Multiplier for HP; negative = same as strength.</param>
        /// <param name="damageFactor">Multiplier for damage; negative = same as strength.</param>
        /// <param name="teamwork">How well the mob surrounds the player with the others, 0..1 (BalanceConfig.CrowdTeamwork).</param>
        public void Init(MobData data, Transform target, float strength = 1f, Color? tint = null,
            float healthFactor = -1f, float damageFactor = -1f, float teamwork = 1f)
        {
            Data = data;
            Strength = strength;
            Teamwork = teamwork;
            DamageFactor = damageFactor >= 0f ? damageFactor : strength;
            transform.localScale = Vector3.one * data.size;

            Health.Initialize(data.maxHealth * (healthFactor >= 0f ? healthFactor : strength), data.dodgeChance, data.damageResistance);
            Health.Died += OnDied;

            // Behaviour components are optional: a mob gets only the ones on its prefab
            if (TryGetComponent(out ChaseMovement chase)) chase.Configure(target, data.moveSpeed, data.keepDistance, data.crowd, teamwork);
            if (TryGetComponent(out ZigzagMovement zigzag)) zigzag.Configure(target, data.moveSpeed, data.zigzag, data.crowd, teamwork);
            if (TryGetComponent(out DashMovement dash)) dash.Configure(target, data.dash);
            if (TryGetComponent(out ShooterAttack shooter))
                shooter.Configure(target, data.shooter, DamageFactor, data.ignoresDodge, data.ignoresResistance);
            if (TryGetComponent(out TrailEmitter trail))
                trail.Configure(data.trail, DamageFactor, data.ignoresDodge, data.ignoresResistance);
            if (TryGetComponent(out DeathRune deathRune))
                deathRune.Configure(target, data.deathRune, DamageFactor, data.ignoresDodge, data.ignoresResistance);
            if (TryGetComponent(out RuneThrower thrower))
                thrower.Configure(target, data.thrower, DamageFactor, data.ignoresDodge, data.ignoresResistance);
            if (TryGetComponent(out WallCaster waller)) waller.Configure(target, data.wall);
            if (TryGetComponent(out DeathSplit split)) split.Configure(target, data.split);
            if (TryGetComponent(out FlankMovement flank)) flank.Configure(target, data.moveSpeed, data.flank);
            if (TryGetComponent(out SpellCasterAttack caster))
                caster.Configure(target, data.spell, DamageFactor, data.ignoresDodge, data.ignoresResistance);
            if (TryGetComponent(out ContactDamage contact))
                contact.Configure(data.contactDamage * DamageFactor, data.contactInterval,
                    data.ignoresDodge, data.ignoresResistance);

            // Mob color × wave tint; a white-colored mob without a tint keeps the prefab color. A drawn picture has its own colors
            if ((tint.HasValue || data.color != Color.white || data.sprite != null) && TryGetComponent(out SpriteRenderer sprite))
            {
                Color finalColor = (data.sprite != null ? Color.white : data.color) * (tint ?? Color.white);
                sprite.color = finalColor;
                if (TryGetComponent(out DamageFlash flash)) flash.SetBaseColor(finalColor);
            }

            gameObject.AddComponent<MobVisual>().Init(this, data.sprite,
                data.sprite != null || !TryGetComponent(out SpriteRenderer body) ? data.color : body.color);

            // Last: the first phase overrides the attack numbers and the color set above
            if (TryGetComponent(out BossPhases bossPhases)) bossPhases.Configure(target, data.phases);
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

        /// <summary>Up to <paramref name="count"/> different living mobs within range, chosen by the targeting rule.</summary>
        public static List<Mob> Find(Vector2 position, float range, int count, MobTargeting targeting)
        {
            if (targeting == MobTargeting.Nearest) return FindNearest(position, range, count);

            List<Mob> result = FindNearest(position, range, int.MaxValue);
            if (targeting == MobTargeting.Strongest)
            {
                result.Sort((a, b) => b.Health.Current.CompareTo(a.Health.Current));
            }
            else
            {
                // Partial shuffle: a random mob among those not picked yet
                for (int i = 0; i < Mathf.Min(count, result.Count); i++)
                {
                    int pick = Random.Range(i, result.Count);
                    (result[i], result[pick]) = (result[pick], result[i]);
                }
            }
            if (result.Count > count) result.RemoveRange(count, result.Count - count);
            return result;
        }

        private void OnDied()
        {
            if (Data.xpOrbPrefab != null && Data.charmXp > 0f)
            {
                // The orb belongs to the mob's floor, so it freezes together with it
                XpOrb orb = Instantiate(Data.xpOrbPrefab, transform.position, Quaternion.identity, transform.parent);
                // Stronger mobs (later waves) drop more XP
                orb.Init(Data.charmXp * Mathf.Pow(Strength, Data.xpStrengthExponent));
            }
            Destroy(gameObject);
        }
    }
}
