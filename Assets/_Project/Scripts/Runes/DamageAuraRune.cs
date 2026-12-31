using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Archetype "damage aura": always active around the character. Every Stats.cooldown seconds
    /// damages every living mob within Stats.radius. The visual circle follows the radius.
    /// With "shockwave" on, every hit is a visible blow: the circle charges up and bursts with stones (Stone Ring).
    /// </summary>
    public class DamageAuraRune : AuraRune
    {
        [Tooltip("Child object with a 1-unit circle sprite; scaled to the aura diameter")]
        [SerializeField] private Transform visual;

        [Tooltip("Every hit is shown as a separate blow with a wave and stones (for rare, strong hits)")]
        [SerializeField] private bool shockwave;

        private SpriteRenderer disc, circle;
        private float tickTimer;
        private float pulse; // 1 right after a hit, fades to 0

        protected override void OnInit()
        {
            if (visual != null && visual.TryGetComponent(out disc))
            {
                disc.sprite = VfxSprites.AuraDisc;
                disc.sharedMaterial = VfxMaterials.Zone(Data.Element, danger: false);
                circle = VfxSprites.Child("Magic Circle", visual, VfxSprites.MagicCircle, Data.color, disc.sortingOrder);
            }
            tickTimer = shockwave ? Stats.cooldown : 0f; // a blow has to charge up first
            UpdateVisual();
        }

        protected override void OnLevelChanged() => UpdateVisual();

        protected override void UpdateAura(float deltaTime)
        {
            RuneLevelStats stats = Stats;
            Animate(stats, deltaTime);

            tickTimer -= deltaTime;
            if (tickTimer > 0f) return;
            tickTimer = stats.cooldown;
            pulse = 1f;
            if (shockwave) ShowBlow(stats.radius);

            RuneHit hit = Hit(stats);
            foreach (Mob mob in Mob.FindNearest(transform.position, stats.radius, int.MaxValue))
            {
                hit.Apply(mob, transform.position);
            }
        }

        private void ShowBlow(float radius)
        {
            BattleFx fx = BattleFx.Get();
            fx.Ring(transform.position, radius, Data.color, 0.35f);
            fx.Ring(transform.position, radius * 0.7f, VfxSprites.WithAlpha(Data.color, 0.5f), 0.45f);
            fx.StoneBurst(transform.position, radius, Data.color, Mathf.RoundToInt(6f + radius * 3f));
            fx.Shake(0.06f);
        }

        private void Animate(RuneLevelStats stats, float deltaTime)
        {
            if (circle == null) return;
            pulse = Mathf.MoveTowards(pulse, 0f, deltaTime * 4f);
            // A blow charges: the circle gets brighter and spins faster until the hit
            float charge = shockwave ? Mathf.Clamp01(1f - tickTimer / Mathf.Max(0.05f, stats.cooldown)) : 0.5f;
            disc.color = VfxSprites.WithAlpha(Data.color, Mathf.Lerp(0.14f, 0.28f, charge) + pulse * 0.12f);
            circle.color = VfxSprites.WithAlpha(Data.color, Mathf.Lerp(0.2f, 0.6f, charge) + pulse * 0.25f);
            circle.transform.Rotate(0f, 0f, Mathf.Lerp(10f, 60f, shockwave ? charge : 0.2f) * deltaTime);
        }

        private void UpdateVisual()
        {
            if (visual != null) visual.localScale = Vector3.one * (Stats.radius * 2f);
        }
    }
}
