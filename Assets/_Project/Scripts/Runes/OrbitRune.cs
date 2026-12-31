using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Archetype "satellites": Stats.projectileCount satellites circle closely around the character (Stats.radius,
    /// flying at Stats.projectileSpeed). A satellite that touches a mob damages it (each mob at most once per
    /// Stats.cooldown) and raises a barrier at that spot: an arc that moves with the character for Stats.effectSeconds,
    /// pushes mobs out (Stats.pushSpeed) and stops enemy bullets.
    /// With Stats.blastRadius the satellite explodes instead when it touches a mob or a bullet, and is away for Stats.cooldown.
    /// </summary>
    public class OrbitRune : AuraRune
    {
        [Tooltip("Size of a satellite's body, units")]
        [Min(0.1f)] [SerializeField] private float satelliteSize = 0.5f;

        [Tooltip("How far the barrier stands outside the satellites' circle, units")]
        [Min(0f)] [SerializeField] private float barrierOffset = 0.45f;

        [Tooltip("Barriers and satellites also stop enemy bullets")]
        [SerializeField] private bool blocksBullets = true;

        private class Shield
        {
            public float angle; // degrees
            public float left;
            public SpriteRenderer sprite;
        }

        private class Satellite
        {
            public SpriteRenderer body, glow;
            public float readyIn; // until it explodes again, or until it stops a bullet again
        }

        private readonly List<Satellite> satellites = new List<Satellite>();
        private readonly List<Shield> shields = new List<Shield>();
        private readonly Dictionary<Mob, float> nextHit = new Dictionary<Mob, float>();
        private readonly List<EnemyProjectile> bullets = new List<EnemyProjectile>();
        private float clock, angle;

        public override string CountLabel => Loc.T("satellites", "спутников");
        public override string EffectLabel => Loc.T("barrier", "барьер");

        private float ShieldRadius(RuneLevelStats stats) => stats.radius + barrierOffset;

        protected override void OnInit() => Rebuild();
        protected override void OnLevelChanged() => Rebuild();

        private void Rebuild()
        {
            int count = Mathf.Max(1, Stats.projectileCount);
            while (satellites.Count < count)
            {
                SpriteRenderer body = VfxSprites.Child("Satellite", transform, VfxSprites.Body(BodyShape.Hex), Color.clear, 12, satelliteSize);
                SpriteRenderer glow = VfxSprites.Child("Glow", body.transform, VfxSprites.Glow, Color.clear, 11, 3f);
                var satellite = new Satellite { body = body, glow = glow };
                Show(satellite, 1f);
                satellites.Add(satellite);
            }
        }

        /// <param name="charge">1 = ready: full size and bright; below 1 = faded and still growing back.</param>
        private void Show(Satellite satellite, float charge)
        {
            bool ready = charge >= 1f;
            satellite.body.transform.localScale = Vector3.one * (satelliteSize * (ready ? 1f : Mathf.Lerp(0.3f, 0.75f, charge)));
            satellite.body.color = VfxSprites.WithAlpha(Color.Lerp(Data.color, Color.white, 0.35f), ready ? 1f : 0.35f);
            satellite.glow.color = VfxSprites.WithAlpha(Data.color, ready ? 0.7f : 0f);
        }

        protected override void UpdateAura(float deltaTime)
        {
            RuneLevelStats stats = Stats;
            clock += deltaTime;
            angle = Mathf.Repeat(angle + stats.projectileSpeed / Mathf.Max(0.1f, stats.radius) * Mathf.Rad2Deg * deltaTime, 360f);

            Vector2 center = transform.position;
            float reach = satelliteSize * 0.5f;
            // A copy: a killed mob may spawn others (splitting) while we go through the list
            List<Mob> mobs = Mob.FindNearest(center, stats.radius + Mathf.Max(reach, stats.blastRadius) + 2f, int.MaxValue);
            CopyBullets();

            for (int i = 0; i < satellites.Count; i++)
            {
                Satellite satellite = satellites[i];
                float at = angle + i * 360f / satellites.Count;
                Vector2 point = center + Direction(at) * stats.radius;
                satellite.body.transform.localPosition = point - center;
                satellite.body.transform.localRotation = Quaternion.Euler(0f, 0f, angle * 2f);

                if (stats.blastRadius > 0f) UpdateExploding(satellite, point, at, reach, mobs, stats, deltaTime);
                else UpdateRamming(satellite, point, at, reach, mobs, stats, deltaTime);
            }

            UpdateShields(stats, center, deltaTime);
            if (nextHit.Count > 200) nextHit.Clear(); // forget the dead ones now and then
        }

        /// <summary>
        /// Goes through mobs and hits each one it touches, at most once per cooldown. Stops one bullet, then needs
        /// Stats.blockCooldown before the next one: until then its glow is out and bullets fly through.
        /// </summary>
        private void UpdateRamming(Satellite satellite, Vector2 point, float at, float reach, List<Mob> mobs, RuneLevelStats stats, float deltaTime)
        {
            foreach (Mob mob in mobs)
            {
                if (!Touches(mob, point, reach)) continue;
                if (nextHit.TryGetValue(mob, out float readyAt) && clock < readyAt) continue;

                nextHit[mob] = clock + stats.cooldown;
                BattleFx.Get().Hit(point, Data.color, 6);
                RaiseShield(at, stats);
                Hit(stats).Apply(mob, transform.position);
            }

            if (satellite.readyIn > 0f)
            {
                satellite.readyIn -= deltaTime;
                if (satellite.readyIn > 0f) return;
                ShowBlock(satellite, true);
            }

            EnemyProjectile bullet = bullets.Find(b => Touches(b, point, reach));
            if (bullet == null) return;

            RaiseShield(at, stats);
            Stop(bullet);
            if (stats.blockCooldown <= 0f) return;
            satellite.readyIn = stats.blockCooldown;
            ShowBlock(satellite, false);
        }

        /// <summary>The glow tells whether the satellite can stop a bullet; its body still hits mobs.</summary>
        private void ShowBlock(Satellite satellite, bool ready)
        {
            satellite.body.color = VfxSprites.WithAlpha(Color.Lerp(Data.color, Color.white, 0.35f), ready ? 1f : 0.6f);
            satellite.glow.color = VfxSprites.WithAlpha(Data.color, ready ? 0.7f : 0f);
        }

        /// <summary>
        /// The first mob or bullet it touches makes it explode: damage around, a barrier at that spot. Then the satellite
        /// restores itself for a cooldown, and mobs and bullets go through it.
        /// </summary>
        private void UpdateExploding(Satellite satellite, Vector2 point, float at, float reach, List<Mob> mobs, RuneLevelStats stats, float deltaTime)
        {
            if (satellite.readyIn > 0f)
            {
                satellite.readyIn -= deltaTime;
                Show(satellite, satellite.readyIn <= 0f ? 1f : Mathf.Min(0.99f, 1f - satellite.readyIn / Mathf.Max(0.05f, stats.cooldown)));
                if (satellite.readyIn > 0f) return;
            }

            EnemyProjectile bullet = bullets.Find(b => Touches(b, point, reach));
            if (bullet == null && !mobs.Exists(mob => Touches(mob, point, reach))) return;

            satellite.readyIn = stats.cooldown;
            Show(satellite, 0f);
            if (bullet != null) Stop(bullet);
            RaiseShield(at, stats);
            BattleFx.Get().Explosion(point, stats.blastRadius, Data.color);

            RuneHit hit = Hit(stats);
            foreach (Mob mob in mobs)
            {
                if (Touches(mob, point, stats.blastRadius)) hit.Apply(mob, transform.position);
            }
        }

        private static bool Touches(Mob mob, Vector2 point, float reach) => mob != null && !mob.Health.IsDead &&
            ((Vector2)mob.transform.position - point).magnitude <= reach + mob.Data.size * 0.5f;

        private static bool Touches(EnemyProjectile bullet, Vector2 point, float reach) => bullet != null &&
            ((Vector2)bullet.transform.position - point).magnitude <= reach + 0.2f;

        // Mobs set their velocity in FixedUpdate, so the barrier moves them there as well
        private void FixedUpdate()
        {
            if (Data == null || shields.Count == 0) return;
            RuneLevelStats stats = Stats;
            Vector2 center = transform.position;
            float edge = ShieldRadius(stats);

            foreach (Mob mob in Mob.FindNearest(center, edge + 2f, int.MaxValue))
            {
                Vector2 offset = (Vector2)mob.transform.position - center;
                float outside = edge + mob.Data.size * 0.5f, distance = offset.magnitude;
                if (distance >= outside || distance < 0.01f || !IsCovered(offset)) continue;
                if (!mob.TryGetComponent(out Rigidbody2D body)) continue;

                // Big mobs are heavier: they are pushed more slowly
                float step = stats.pushSpeed / Mathf.Max(1f, mob.Data.size) * Time.fixedDeltaTime;
                body.position += offset / distance * Mathf.Min(step, outside - distance);
            }
        }

        private void RaiseShield(float at, RuneLevelStats stats)
        {
            if (stats.effectSeconds <= 0f) return;

            // A hit next to a standing barrier renews it instead of drawing a second one over it
            Shield shield = shields.Find(s => Mathf.Abs(Mathf.DeltaAngle(s.angle, at)) < VfxSprites.BarrierHalfArc * 0.7f);
            if (shield == null)
            {
                shield = new Shield { angle = at, sprite = VfxSprites.Child("Barrier", transform, VfxSprites.Barrier, Data.color, 12) };
                shield.sprite.transform.localRotation = Quaternion.Euler(0f, 0f, at);
                shields.Add(shield);
            }
            shield.left = stats.effectSeconds;
        }

        private void UpdateShields(RuneLevelStats stats, Vector2 center, float deltaTime)
        {
            float edge = ShieldRadius(stats);
            for (int i = shields.Count - 1; i >= 0; i--)
            {
                Shield shield = shields[i];
                shield.left -= deltaTime;
                if (shield.left <= 0f)
                {
                    Destroy(shield.sprite.gameObject);
                    shields.RemoveAt(i);
                    continue;
                }
                float life = Mathf.Clamp01(shield.left / Mathf.Max(0.01f, stats.effectSeconds));
                shield.sprite.transform.localScale = Vector3.one * (edge * 2f / 0.95f * Mathf.Lerp(1f, 1.12f, Mathf.Pow(life, 4f)));
                shield.sprite.color = VfxSprites.WithAlpha(Color.Lerp(Data.color, Color.white, life * 0.4f), Mathf.Clamp01(life * 2f));
            }

            foreach (EnemyProjectile bullet in bullets)
            {
                if (bullet == null) continue;
                Vector2 offset = (Vector2)bullet.transform.position - center;
                if (offset.magnitude <= edge + 0.25f && IsCovered(offset)) Stop(bullet);
            }
        }

        private bool IsCovered(Vector2 offset)
        {
            float at = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
            foreach (Shield shield in shields)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(shield.angle, at)) <= VfxSprites.BarrierHalfArc) return true;
            }
            return false;
        }

        private void CopyBullets()
        {
            bullets.Clear();
            if (blocksBullets) bullets.AddRange(EnemyProjectile.Active);
        }

        private void Stop(EnemyProjectile bullet)
        {
            BattleFx.Get().Hit(bullet.transform.position, Data.color, 3);
            bullet.Block();
        }

        private static Vector2 Direction(float degrees) =>
            new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
    }
}
