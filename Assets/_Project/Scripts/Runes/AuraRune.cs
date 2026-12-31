using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Rune mode "always active": UpdateAura runs every frame while the rune exists.
    /// Concrete auras (fire aura, slowing aura, ...) subclass this; Stats.cooldown can be used
    /// as the interval between damage ticks, Stats.radius as the aura size.
    /// </summary>
    public abstract class AuraRune : RuneBehaviour
    {
        public override string CooldownLabel => Loc.T("hits every", "удар раз в");

        private void Update()
        {
            UpdateAura(Time.deltaTime);
        }

        protected abstract void UpdateAura(float deltaTime);
    }
}
