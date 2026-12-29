using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// A character's wall: a straight row of stones. Mobs that touch it are pushed back out and hit once per
    /// hitSeconds, enemy bullets stop. The character walks through it freely. Created by WallRune; draws itself.
    /// </summary>
    public class RuneWall : MonoBehaviour
    {
        private const float FadeSeconds = 0.3f;

        [Tooltip("Thickness of the wall, units")]
        [Min(0.2f)] [SerializeField] private float thickness = 0.9f;

        [Tooltip("A mob at the wall is hit once per this many seconds")]
        [Min(0.05f)] [SerializeField] private float hitSeconds = 0.6f;

        private readonly List<SpriteRenderer> stones = new List<SpriteRenderer>();
        private readonly Dictionary<Mob, float> nextHit = new Dictionary<Mob, float>();
        private readonly List<EnemyProjectile> bullets = new List<EnemyProjectile>();
        private RuneHit hit;
        private Vector2 outward, along;
        private float halfLength, pushSpeed, left, clock;
        private Color color;

        /// <param name="outward">The side the mobs are held on (away from the character).</param>
        public void Init(RuneHit hit, Vector2 outward, float halfLength, float seconds, float pushSpeed, Color color)
        {
            this.hit = hit;
            this.outward = outward;
            this.halfLength = halfLength;
            this.pushSpeed = pushSpeed;
            this.color = color;
            along = Vector2.Perpendicular(outward);
            left = seconds;

            int count = Mathf.Max(2, Mathf.RoundToInt(halfLength * 2f / (thickness * 0.8f)));
            for (int i = 0; i < count; i++)
            {
                SpriteRenderer stone = VfxSprites.Child("Stone", transform, VfxSprites.Stone, color, 7, thickness * Random.Range(1f, 1.3f));
                stone.transform.position = (Vector2)transform.position + along * Mathf.Lerp(-halfLength, halfLength, i / (count - 1f));
                stone.transform.rotation = Quaternion.Euler(0f, 0f, Random.value * 360f);
                stones.Add(stone);
            }
            BattleFx.Get().StoneBurst(transform.position, halfLength * 0.6f, color, 6);
        }

        // Own timer: it stops when the floor is frozen
        private void Update()
        {
            clock += Time.deltaTime;
            left -= Time.deltaTime;
            if (left <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            foreach (SpriteRenderer stone in stones) stone.color = VfxSprites.WithAlpha(color, Mathf.Clamp01(left / FadeSeconds));

            bullets.Clear();
            bullets.AddRange(EnemyProjectile.Active); // a copy: a stopped bullet leaves the list
            foreach (EnemyProjectile bullet in bullets)
            {
                if (bullet == null || !Touches(bullet.transform.position, 0.2f, out _)) continue;
                BattleFx.Get().Hit(bullet.transform.position, color, 3);
                bullet.Block();
            }

            Vector2 center = transform.position;
            foreach (Mob mob in Mob.FindNearest(center, halfLength + 3f, int.MaxValue))
            {
                if (!Touches(mob.transform.position, mob.Data.size * 0.5f, out _)) continue;
                if (nextHit.TryGetValue(mob, out float readyAt) && clock < readyAt) continue;
                nextHit[mob] = clock + hitSeconds;
                hit.Apply(mob, (Vector2)mob.transform.position - outward);
            }
        }

        // Mobs set their velocity in FixedUpdate, so the wall moves them there as well
        private void FixedUpdate()
        {
            foreach (Mob mob in Mob.FindNearest(transform.position, halfLength + 3f, int.MaxValue))
            {
                if (!Touches(mob.transform.position, mob.Data.size * 0.5f, out float side)) continue;
                if (!mob.TryGetComponent(out Rigidbody2D body)) continue;

                // A mob that is already behind the wall leaves it on that side, it is not dragged back through
                float sign = side >= -thickness * 0.5f ? 1f : -1f;
                float need = (thickness + mob.Data.size) * 0.5f - side * sign;
                body.position += outward * (sign * Mathf.Min(need, pushSpeed * Time.fixedDeltaTime));
            }
        }

        /// <param name="side">Distance from the wall's middle line, + = on the outer side.</param>
        private bool Touches(Vector2 point, float bodyRadius, out float side)
        {
            Vector2 offset = point - (Vector2)transform.position;
            side = Vector2.Dot(offset, outward);
            return Mathf.Abs(Vector2.Dot(offset, along)) <= halfLength + bodyRadius && Mathf.Abs(side) <= thickness * 0.5f + bodyRadius;
        }
    }
}
