using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Briefly colors the body when its Health takes damage (red) or dodges (white). Visual feedback only;
    /// the flash itself is drawn by BodyFx.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(SpriteRenderer))]
    public class DamageFlash : MonoBehaviour
    {
        [SerializeField] private Color hitColor = new Color(1f, 0.25f, 0.25f);
        [SerializeField] private Color dodgeColor = Color.white;
        [Min(0f)]
        [SerializeField] private float duration = 0.12f;

        private Health health;
        private BodyFx body;

        private void Awake()
        {
            health = GetComponent<Health>();
            body = BodyFx.Of(gameObject);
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
        public void SetBaseColor(Color color) => GetComponent<SpriteRenderer>().color = color;

        private void OnDamaged(float amount) => body.Flash(hitColor, duration);
        private void OnDodged() => body.Flash(dodgeColor, duration);
    }
}
