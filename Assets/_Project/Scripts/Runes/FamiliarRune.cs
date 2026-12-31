using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Archetype "familiars": Stats.projectileCount spirits hover around the character, each fires its own projectile
    /// at a nearby mob once per Stats.cooldown.
    /// </summary>
    public class FamiliarRune : AuraRune
    {
        [Tooltip("What a spirit fires")]
        [SerializeField] private Projectile projectilePrefab;

        [Tooltip("How far from the character the spirits hover, units")]
        [Min(0.5f)] [SerializeField] private float hoverRadius = 1.7f;

        [Tooltip("Size of a spirit, units")]
        [Min(0.1f)] [SerializeField] private float spiritSize = 0.55f;

        private class Spirit
        {
            public Transform body;
            public float shotIn;
        }

        private readonly List<Spirit> spirits = new List<Spirit>();
        private float clock;

        public override string CountLabel => Loc.T("spirits", "духов");
        public override string CooldownLabel => Loc.T("shoots every", "выстрел раз в");

        protected override void OnInit() => Rebuild();
        protected override void OnLevelChanged() => Rebuild();

        private void Rebuild()
        {
            RuneLevelStats stats = Stats;
            while (spirits.Count < Mathf.Max(1, stats.projectileCount))
            {
                SpriteRenderer body = VfxSprites.Child("Spirit", transform, VfxSprites.Crystal, Color.Lerp(Data.color, Color.white, 0.4f), 13, spiritSize);
                VfxSprites.Child("Glow", body.transform, VfxSprites.Glow, VfxSprites.WithAlpha(Data.color, 0.7f), 12, 2.6f);
                // They fire one after another, not all at once
                spirits.Add(new Spirit { body = body.transform, shotIn = stats.cooldown * Random.Range(0.2f, 1f) });
            }
        }

        protected override void UpdateAura(float deltaTime)
        {
            RuneLevelStats stats = Stats;
            clock += deltaTime;
            List<Mob> targets = null;

            for (int i = 0; i < spirits.Count; i++)
            {
                Spirit spirit = spirits[i];
                float angle = (clock * 40f + i * 360f / spirits.Count) * Mathf.Deg2Rad;
                float bob = Mathf.Sin(clock * 3f + i * 1.7f) * 0.15f;
                spirit.body.localPosition = new Vector3(Mathf.Cos(angle) * hoverRadius, Mathf.Sin(angle) * hoverRadius + bob, 0f);

                spirit.shotIn -= deltaTime;
                if (spirit.shotIn > 0f || projectilePrefab == null) continue;

                targets ??= Mob.FindNearest(transform.position, stats.range, spirits.Count);
                if (targets.Count == 0) continue; // ready, waits for a target
                spirit.shotIn = stats.cooldown;

                Mob target = targets[i % targets.Count];
                Vector2 from = spirit.body.position;
                Projectile shot = Instantiate(projectilePrefab, from, Quaternion.identity, SpawnRoot);
                shot.Launch(((Vector2)target.transform.position - from).normalized, stats.projectileSpeed, stats.range, Hit(stats), Data.color, target);
            }
        }
    }
}
