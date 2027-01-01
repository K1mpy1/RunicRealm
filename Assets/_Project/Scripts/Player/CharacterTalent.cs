using UnityEngine;
using UnityEngine.InputSystem;

namespace RunicRealm
{
    /// <summary>
    /// The talent of a character, used with Space (see TalentData). Added by PlayerController.
    /// A frozen floor disables this script, so only the active character reacts and the cooldown waits together with the floor.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(Health))]
    public class CharacterTalent : MonoBehaviour
    {
        private PlayerController controller;
        private Health health;
        private StatusEffects statuses;
        private float cooldownLeft;

        public TalentData Talent { get; private set; }
        public float CooldownLeft => cooldownLeft;

        /// <summary>1 right after the use, 0 = ready.</summary>
        public float CooldownFraction => Talent != null ? Mathf.Clamp01(cooldownLeft / Talent.cooldown) : 0f;

        public void Initialize(TalentData talent)
        {
            controller = GetComponent<PlayerController>();
            health = GetComponent<Health>();
            statuses = GetComponent<StatusEffects>();
            Talent = talent;
            cooldownLeft = 0f;
        }

        private void Update()
        {
            // timeScale 0 means another screen (choice, pause, mirror) is open
            if (Talent == null || Time.timeScale <= 0f) return;
            if (cooldownLeft > 0f) cooldownLeft -= Time.deltaTime;
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) TryUse();
        }

        /// <summary>False = not ready, stunned or there is nothing to heal; the cooldown is not spent then.</summary>
        public bool TryUse()
        {
            if (Talent == null || cooldownLeft > 0f || health.IsDead || statuses != null && statuses.IsStunned) return false;
            if (OnlyHeals && health.Current >= health.Max) return false;

            cooldownLeft = Talent.cooldown;
            Vector2 center = transform.position;
            BattleFx fx = BattleFx.Get();

            if (Talent.ghostSeconds > 0f) health.ProtectFor(Talent.ghostSeconds);
            if (Talent.hardenSeconds > 0f)
            {
                health.HardenFor(Talent.hardenSeconds);
                fx.StoneBurst(center, 1.2f, Talent.color, 8);
            }
            if (Talent.dashDistance > 0f)
            {
                controller.Dash(Talent.dashDistance, Talent.dashSeconds);
                fx.Ring(center, 1.2f, Talent.color, 0.25f);
                fx.Sparks(center, Talent.color, 10, 6f, 0.3f);
            }
            if (Talent.healShare > 0f)
            {
                float healed = health.Heal(health.Max * Talent.healShare);
                fx.Text(center, $"+{healed:0}", Talent.color, 1.4f);
                fx.Ring(center, 1.6f, Talent.color, 0.4f);
                fx.Sparks(center, Talent.color, 12, 4f, 0.3f);
            }
            if (Talent.radius > 0f)
            {
                foreach (Mob mob in Mob.FindNearest(center, Talent.radius, int.MaxValue))
                    MobStatus.Of(mob).Apply(Talent.effects, 0f, (Vector2)mob.transform.position - center, gameObject);
                fx.Ring(center, Talent.radius, Talent.color, 0.4f);
                fx.Ring(center, Talent.radius * 0.65f, VfxSprites.WithAlpha(Talent.color, 0.5f), 0.5f);
            }
            return true;
        }

        private bool OnlyHeals => Talent.healShare > 0f && Talent.dashDistance <= 0f && Talent.ghostSeconds <= 0f
                                  && Talent.hardenSeconds <= 0f && Talent.radius <= 0f;
    }
}
