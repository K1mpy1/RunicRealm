using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Archetype "thorns": when the character is hit (also when a shield takes the hit), everyone within Stats.radius
    /// is hit back, at most once per Stats.cooldown.
    /// </summary>
    public class RetaliationRune : AuraRune
    {
        private float readyIn;
        private bool wasHit;

        public override string CooldownLabel => Loc.T("at most every", "не чаще раза в");

        protected override void OnOwnerChanged(GameObject previous, GameObject current)
        {
            if (previous != null && previous.TryGetComponent(out Health old))
            {
                old.Damaged -= OnHurt;
                old.Absorbed -= OnHurt;
            }
            if (current != null && current.TryGetComponent(out Health health))
            {
                health.Damaged += OnHurt;
                health.Absorbed += OnHurt;
            }
        }

        // The answer waits for UpdateAura: the hit may come while other code goes through the list of mobs
        private void OnHurt(float amount) => wasHit = true;

        protected override void UpdateAura(float deltaTime)
        {
            readyIn -= deltaTime;
            if (!wasHit || readyIn > 0f)
            {
                wasHit = false;
                return;
            }
            wasHit = false;

            RuneLevelStats stats = Stats;
            readyIn = stats.cooldown;
            Vector2 center = transform.position;
            BattleFx fx = BattleFx.Get();
            fx.Ring(center, stats.radius, Data.color, 0.3f);
            fx.Sparks(center, Data.color, 16, stats.radius * 6f, 0.4f);

            RuneHit hit = Hit(stats);
            foreach (Mob mob in Mob.FindNearest(center, stats.radius, int.MaxValue)) hit.Apply(mob, center);
        }
    }
}
