using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Rune mode "once per cooldown": counts down and calls TryActivate.
    /// If there is nothing to hit (TryActivate returns false), it retries every frame
    /// instead of wasting the cooldown.
    /// With runSpeedForFullCharge set, the rune recharges only while the character runs, the faster the better.
    /// </summary>
    public abstract class CooldownRune : RuneBehaviour
    {
        [Tooltip("0 = recharges by itself. Otherwise only while the character runs: at this speed (units per second) " +
                 "the cooldown takes its normal time, twice as fast = half the time")]
        [Min(0f)] [SerializeField] private float runSpeedForFullCharge;

        private float timer;

        private bool ChargesByRunning => runSpeedForFullCharge > 0f;
        public override string CooldownLabel => ChargesByRunning ? Loc.T("charged by running", "заряд от бега") : base.CooldownLabel;

        protected override void OnInit()
        {
            timer = Stats.cooldown;
        }

        private void Update()
        {
            if (timer > 0f) timer -= Time.deltaTime * ChargeRate();
            if (timer > 0f) return;

            timer = TryActivate() ? Stats.cooldown : 0f;
        }

        private float ChargeRate()
        {
            if (!ChargesByRunning) return 1f;
            return Owner != null && Owner.TryGetComponent(out Rigidbody2D body) ? body.linearVelocity.magnitude / runSpeedForFullCharge : 0f;
        }

        /// <summary>Do the rune's action. Return false if it could not fire (e.g. no target).</summary>
        protected abstract bool TryActivate();
    }
}
