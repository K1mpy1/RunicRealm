using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// A place on the ground made by a rune (ZoneRune, the puddle of AreaProjectile): hits everyone inside every
    /// tickSeconds and may pull mobs to its center. As a mine it waits and explodes once under the first mob.
    /// Draws itself; the prefab only holds the numbers below.
    /// </summary>
    public class RuneZone : MonoBehaviour
    {
        private const float FadeSeconds = 0.4f;
        private const float MineSize = 0.7f;

        [Tooltip("Seconds between the hits on mobs inside")]
        [Min(0.05f)] [SerializeField] private float tickSeconds = 0.5f;

        [Tooltip("A mine: does nothing until a mob steps on it, then hits everyone within the radius once and disappears")]
        [SerializeField] private bool isMine;

        private RuneHit hit;
        private float radius, left, pullSpeed, tickTimer;
        private Color color;
        private SpriteRenderer disc, circle;

        /// <param name="pullSpeed">Speed of pulling mobs to the center, units per second; 0 = no pull.</param>
        /// <param name="element">Pattern of the zone.</param>
        public void Init(RuneHit hit, float radius, float seconds, float pullSpeed, Color color,
            RuneElement element = RuneElement.Mist)
        {
            this.hit = hit;
            this.radius = radius;
            this.pullSpeed = pullSpeed;
            this.color = color;
            left = seconds;

            float shown = isMine ? MineSize : radius * 2f;
            disc = VfxSprites.Child("Disc", transform, isMine ? VfxSprites.Glow : VfxSprites.AuraDisc, Color.clear, 2, shown);
            if (!isMine) disc.sharedMaterial = VfxMaterials.Zone(element, danger: false);
            circle = VfxSprites.Child("Circle", transform, isMine ? VfxSprites.Crystal : VfxSprites.MagicCircle, Color.clear, 2, shown);
            Animate();
        }

        // Own timer: it stops when the floor is frozen
        private void Update()
        {
            if (disc == null) return;
            left -= Time.deltaTime;
            if (left <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            Animate();

            tickTimer -= Time.deltaTime;
            if (tickTimer > 0f) return;

            if (isMine)
            {
                if (IsStepped()) Explode();
                return;
            }
            tickTimer = tickSeconds;
            HitAll();
        }

        private void FixedUpdate()
        {
            if (pullSpeed <= 0f || disc == null) return;
            Vector2 center = transform.position;
            foreach (Mob mob in Mob.FindNearest(center, radius, int.MaxValue))
            {
                Vector2 toCenter = center - (Vector2)mob.transform.position;
                // Slower near the center, so mobs do not jump over it
                MobStatus.Of(mob).Pull(Vector2.ClampMagnitude(toCenter * 4f, 1f) * pullSpeed);
            }
        }

        private bool IsStepped()
        {
            foreach (Mob mob in Mob.FindNearest(transform.position, 3f, int.MaxValue))
            {
                if (Vector2.Distance(mob.transform.position, transform.position) <= (MineSize + mob.Data.size) * 0.5f) return true;
            }
            return false;
        }

        private void Explode()
        {
            BattleFx.Get().Explosion(transform.position, radius, color);
            HitAll();
            Destroy(gameObject);
        }

        private void HitAll()
        {
            foreach (Mob mob in Mob.FindNearest(transform.position, radius, int.MaxValue)) hit.Apply(mob, transform.position);
        }

        private void Animate()
        {
            float alpha = Mathf.Clamp01(left / FadeSeconds);
            disc.color = VfxSprites.WithAlpha(color, (isMine ? 0.6f : 0.4f) * alpha);
            circle.color = VfxSprites.WithAlpha(isMine ? Color.Lerp(color, Color.white, 0.4f) : color, (isMine ? 0.9f : 0.4f) * alpha);
            circle.transform.Rotate(0f, 0f, (pullSpeed > 0f ? -220f : 20f) * Time.deltaTime);
        }
    }
}
