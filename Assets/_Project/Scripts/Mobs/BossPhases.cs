using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Switches a boss between attack phases by its remaining HP (MobData.phases). Entering a phase gives the
    /// attack components on the same object that phase's numbers, so a new boss is data, not code.
    /// Configured by Mob.Init().
    /// </summary>
    [RequireComponent(typeof(Mob), typeof(Health))]
    public class BossPhases : MonoBehaviour
    {
        private Mob mob;
        private Health health;
        private Transform target;
        private List<BossPhase> phases;

        /// <summary>Index of the current phase, 0 = the first one.</summary>
        public int Current { get; private set; } = -1;
        public IReadOnlyList<BossPhase> Phases => phases;

        private void Awake()
        {
            mob = GetComponent<Mob>();
            health = GetComponent<Health>();
        }

        private void OnEnable() => health.Damaged += OnDamaged;
        private void OnDisable() => health.Damaged -= OnDamaged;

        public void Configure(Transform target, List<BossPhase> phases)
        {
            this.target = target;
            this.phases = phases;
            Current = -1;
            if (phases != null && phases.Count > 0) Enter(0);
        }

        private void OnDamaged(float amount)
        {
            if (phases == null || health.Current <= 0f) return;

            // The last phase whose threshold is already passed (one big hit may skip a phase); never goes back
            float fraction = health.Current / health.Max;
            int next = Current;
            for (int i = Current + 1; i < phases.Count; i++)
            {
                if (fraction <= phases[i].startsAtHealth) next = i;
            }
            if (next != Current) Enter(next);
        }

        private void Enter(int index)
        {
            Current = index;
            BossPhase phase = phases[index];
            MobData data = mob.Data;

            if (TryGetComponent(out ChaseMovement chase))
                chase.Configure(target, data.moveSpeed * phase.moveSpeedMultiplier, data.keepDistance, data.crowd);
            if (TryGetComponent(out ShooterAttack shooter))
                shooter.Configure(target, phase.shooter, mob.DamageFactor, data.ignoresDodge, data.ignoresResistance);
            if (TryGetComponent(out SpellCasterAttack caster))
                caster.Configure(target, phase.spell, mob.DamageFactor, data.ignoresDodge, data.ignoresResistance);
            if (TryGetComponent(out DamageFlash flash)) flash.SetBaseColor((data.sprite != null ? Color.white : data.color) * phase.tint);

            Debug.Log($"[BossPhases] {data.displayName}: phase {index + 1} / {phases.Count}", this);
        }
    }
}
