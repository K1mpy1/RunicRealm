using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// A ball thrown at a point on the ground: flies there in an arc over everything, then explodes and damages
    /// all mobs within the radius. The landing point is marked during the flight. Created by AreaStrikeRune.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class AreaProjectile : MonoBehaviour
    {
        [Tooltip("How much bigger the ball looks at the top of its flight (cosmetic)")]
        [Min(0f)] [SerializeField] private float arcGrowth = 0.6f;

        [Tooltip("Seconds between the puffs of the burning tail (cosmetic)")]
        [Min(0.005f)] [SerializeField] private float emberInterval = 0.02f;

        [Header("Puddle (optional)")]
        [Tooltip("Zone left at the landing point; empty = only the explosion")]
        [SerializeField] private RuneZone puddlePrefab;
        [Min(0f)] [SerializeField] private float puddleSeconds = 3f;
        [Tooltip("Damage of one tick of the puddle as a part of the explosion: 0.2 = 20%")]
        [Range(0f, 1f)] [SerializeField] private float puddleDamageShare = 0.2f;

        private Vector2 from, to;
        private float duration = 1f, elapsed, radius, emberTimer, size;
        private RuneHit hit;
        private Color color;
        private RuneElement element;
        private SpriteRenderer marker;

        public void Launch(Vector2 from, Vector2 to, float speed, float radius, RuneHit hit, Color color,
            RuneElement element = RuneElement.Mist)
        {
            this.from = from;
            this.to = to;
            this.radius = radius;
            this.hit = hit;
            this.color = color;
            this.element = element;
            duration = Mathf.Max(0.15f, Vector2.Distance(from, to) / Mathf.Max(0.1f, speed));
            size = transform.localScale.x;

            var body = GetComponent<SpriteRenderer>();
            body.sprite = VfxSprites.Crystal;
            body.color = Color.Lerp(color, Color.white, 0.55f);
            VfxSprites.Child("Glow", transform, VfxSprites.Glow, VfxSprites.WithAlpha(color, 0.8f), body.sortingOrder - 1, 2.4f);

            marker = VfxSprites.Child("Landing Marker", transform.parent, VfxSprites.MagicCircle, VfxSprites.WithAlpha(color, 0.4f), 2, radius * 2f);
            marker.transform.position = to;
        }

        // Own timer: it stops when the floor is frozen
        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            transform.position = Vector2.Lerp(from, to, t);
            transform.localScale = Vector3.one * (size * (1f + arcGrowth * Mathf.Sin(t * Mathf.PI)));

            for (emberTimer += Time.deltaTime; emberTimer >= emberInterval; emberTimer -= emberInterval)
                BattleFx.Get().Ember(transform.position, color, size * 0.8f);

            if (t >= 1f) Explode();
        }

        private void Explode()
        {
            BattleFx.Get().Explosion(to, radius, color);
            foreach (Mob mob in Mob.FindNearest(to, radius, int.MaxValue)) hit.Apply(mob, to);
            if (puddlePrefab != null)
                Instantiate(puddlePrefab, to, Quaternion.identity, transform.parent).Init(
                    new RuneHit(hit.damage * puddleDamageShare, hit.effects, hit.source), radius, puddleSeconds, 0f, color, element);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (marker != null) Destroy(marker.gameObject);
        }
    }
}
