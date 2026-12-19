using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Briefly tints the sprite when its Health takes damage (red) or dodges (white). Visual feedback only.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(SpriteRenderer))]
    public class DamageFlash : MonoBehaviour
    {
        [SerializeField] private Color hitColor = new Color(1f, 0.25f, 0.25f);
        [SerializeField] private Color dodgeColor = Color.white;
        [Min(0f)]
        [SerializeField] private float duration = 0.12f;

        private Health health;
        private SpriteRenderer sprite;
        private Color baseColor;
        private float flashEndTime;

        private void Awake()
        {
            health = GetComponent<Health>();
            sprite = GetComponent<SpriteRenderer>();
            baseColor = sprite.color;
        }

        private void OnEnable()
        {
            health.Damaged += OnDamaged;
            health.Dodged += OnDodged;
        }

        private void OnDisable()
        {
            health.Damaged -= OnDamaged;
            health.Dodged -= OnDodged;
        }

        /// <summary>Change the normal (non-flashing) color, e.g. when a mob gets its wave tint.</summary>
        public void SetBaseColor(Color color)
        {
            if (sprite == null) sprite = GetComponent<SpriteRenderer>(); // may run before Awake
            baseColor = color;
            sprite.color = color;
        }

        private void OnDamaged(float amount) => Flash(hitColor);
        private void OnDodged() => Flash(dodgeColor);

        private void Flash(Color color)
        {
            sprite.color = color;
            flashEndTime = Time.time + duration;
        }

        private void Update()
        {
            if (Time.time >= flashEndTime && sprite.color != baseColor) sprite.color = baseColor;
        }
    }
}
