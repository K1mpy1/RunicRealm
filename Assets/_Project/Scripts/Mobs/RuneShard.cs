using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// A rune flying from a mob to its landing point (a straight line, fixed flight time, spinning).
    /// The landing point is marked on the ground during the flight. On landing it leaves a round TrailZone
    /// with the configured effect and disappears. Created by DeathRune and RuneThrower.
    /// </summary>
    public class RuneShard : MonoBehaviour
    {
        [Tooltip("Ground marker of the landing point (a unit circle sprite, child of the prefab)")]
        [SerializeField] private Transform marker;

        [Tooltip("Spin speed of the flying rune, degrees per second")]
        [SerializeField] private float spinSpeed = 540f;

        private Vector2 from, to;
        private float duration = 1f;
        private float elapsed;
        private TrailSettings zone;
        private float strength;
        private bool ignoresDodge, ignoresResistance;

        public void Launch(Vector2 from, Vector2 to, float duration, TrailSettings zone, float strength,
            bool ignoresDodge, bool ignoresResistance)
        {
            this.from = from;
            this.to = to;
            this.duration = Mathf.Max(0.05f, duration);
            this.zone = zone;
            this.strength = strength;
            this.ignoresDodge = ignoresDodge;
            this.ignoresResistance = ignoresResistance;

            Color color = zone != null ? zone.color : Color.white;
            if (TryGetComponent(out SpriteRenderer sprite))
            {
                sprite.color = new Color(color.r, color.g, color.b, 1f);
                sprite.sharedMaterial = VfxMaterials.Danger;
            }

            if (marker != null)
            {
                // The marker stays on the landing point while the rune flies
                marker.SetParent(transform.parent, true);
                marker.position = new Vector3(to.x, to.y, 0f);
                marker.localScale = Vector3.one * ((zone != null ? zone.radius : 1f) * 2f);
                if (marker.TryGetComponent(out SpriteRenderer markerSprite))
                {
                    markerSprite.sharedMaterial = VfxMaterials.Danger;
                    markerSprite.color = new Color(color.r, color.g, color.b, 0.18f);
                }
            }
        }

        // Own timer: stops when the floor is frozen
        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            transform.position = Vector2.Lerp(from, to, t);
            transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

            if (t >= 1f) Explode();
        }

        private void Explode()
        {
            if (zone != null && zone.zonePrefab != null)
            {
                TrailZone area = Instantiate(zone.zonePrefab, to, Quaternion.identity, transform.parent);
                area.Init(zone, strength, ignoresDodge, ignoresResistance, new TrailZone.SharedState());
            }

            if (marker != null) Destroy(marker.gameObject);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            // Destroyed some other way (e.g. scene unload): don't leave the marker behind
            if (marker != null && marker.parent != transform) Destroy(marker.gameObject);
        }
    }
}
