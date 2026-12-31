using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// One spell circle: a warning that grows from the center for warningSeconds, then hits every character
    /// (tag Player) inside the radius once, flashes and disappears. Created by SpellCasterAttack.
    /// The prefab is a unit circle sprite; the circle scales itself to the spell radius.
    /// </summary>
    public class SpellZone : MonoBehaviour
    {
        [Tooltip("The inner sprite that grows to show how soon the hit comes")]
        [SerializeField] private Transform fill;

        [Tooltip("Seconds the circle stays visible after the hit")]
        [Min(0f)] [SerializeField] private float flashSeconds = 0.2f;

        private SpellSettings settings;
        private DamageInfo damage;
        private float elapsed;
        private bool hit;

        public void Init(SpellSettings settings, DamageInfo damage)
        {
            this.settings = settings;
            this.damage = damage;
            transform.localScale = Vector3.one * (settings.radius * 2f);

            if (TryGetComponent(out SpriteRenderer outline))
            {
                outline.color = settings.color;
                outline.sharedMaterial = VfxMaterials.Zone(RuneElement.Mist, danger: true);
            }
            if (fill != null && fill.TryGetComponent(out SpriteRenderer inner))
            {
                inner.sharedMaterial = VfxMaterials.Zone(RuneElement.Mist, danger: true);
                inner.color = new Color(settings.color.r, settings.color.g, settings.color.b, settings.color.a * 1.5f);
            }
            UpdateFill();
        }

        // Own timer: it stops when the floor is frozen
        private void Update()
        {
            if (settings == null) return;
            elapsed += Time.deltaTime;

            if (!hit)
            {
                UpdateFill();
                if (elapsed >= settings.warningSeconds) Hit();
            }
            else if (elapsed >= settings.warningSeconds + flashSeconds)
            {
                Destroy(gameObject);
            }
        }

        private void UpdateFill()
        {
            if (fill == null) return;
            float t = Mathf.Clamp01(elapsed / settings.warningSeconds);
            fill.localScale = Vector3.one * t;
        }

        private void Hit()
        {
            hit = true;
            foreach (Collider2D other in Physics2D.OverlapCircleAll(transform.position, settings.radius))
            {
                if (other.CompareTag("Player") && other.TryGetComponent(out Health health)) health.TakeDamage(damage);
            }

            // Flash: a bright full circle
            if (TryGetComponent(out SpriteRenderer outline))
                outline.color = new Color(settings.color.r, settings.color.g, settings.color.b, 0.85f);
            if (fill != null) fill.gameObject.SetActive(false);
        }
    }
}
