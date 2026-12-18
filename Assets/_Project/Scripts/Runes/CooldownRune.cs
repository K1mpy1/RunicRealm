using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Rune mode "once per cooldown": counts down and calls TryActivate.
    /// If there is nothing to hit (TryActivate returns false), it retries every frame
    /// instead of wasting the cooldown.
    /// </summary>
    public abstract class CooldownRune : RuneBehaviour
    {
        private float timer;

        protected override void OnInit()
        {
            timer = Stats.cooldown;
        }

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;

            timer = TryActivate() ? Stats.cooldown : 0f;
        }

        /// <summary>Do the rune's action. Return false if it could not fire (e.g. no target).</summary>
        protected abstract bool TryActivate();
    }
}
