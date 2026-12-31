using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// The altar where runes merge into an ultra rune. Touching it opens the drawing screen; walking away without
    /// drawing leaves it standing. UltraRuneSystem places it and removes it. Like a reward it is shown by an arrow
    /// when off screen. Needs a trigger collider.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class UltraAltar : MonoBehaviour
    {
        public static readonly Color Color = new Color(1f, 0.55f, 0.95f);
        private static readonly Color Stone = new Color(0.42f, 0.4f, 0.5f);

        private static readonly List<UltraAltar> active = new List<UltraAltar>();

        /// <summary>Altars standing on the active floor (used by the off-screen arrow indicator).</summary>
        public static IReadOnlyList<UltraAltar> Active => active;

        [Tooltip("Diameter of the magic circle under the altar, units (cosmetic)")]
        [Min(0.5f)] [SerializeField] private float circleSize = 4f;

        /// <summary>Fired when a character touches the altar.</summary>
        public event Action Touched;

        private Transform circle;

        // Static lists survive Play mode restarts when domain reload is off — clear them on start
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => active.Clear();

        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);

        private void Start()
        {
            const int order = 7;
            circle = VfxSprites.Child("Magic Circle", transform, VfxSprites.MagicCircle, VfxSprites.WithAlpha(Color, 0.6f), 2, circleSize).transform;
            VfxSprites.Child("Base", transform, VfxSprites.Body(BodyShape.Octagon), Color.Lerp(Stone, Color.black, 0.4f), order, 1.9f);
            VfxSprites.Child("Stone", transform, VfxSprites.Body(BodyShape.Octagon), Stone, order + 1, 1.5f);
            VfxSprites.Child("Sign", transform, UiKit.Glyph("runes"), Color, order + 2, 0.75f);
            PickupGlow.Add(gameObject, Color, 5.5f);
        }

        private void Update()
        {
            if (circle != null) circle.Rotate(0f, 0f, 25f * Time.deltaTime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out PlayerController _)) Touched?.Invoke();
        }

        /// <summary>The drawing failed: the altar falls apart.</summary>
        public void Break()
        {
            BattleFx fx = BattleFx.Get();
            fx.StoneBurst(transform.position, 2f, Stone, 16);
            fx.Shake(0.1f);
            Destroy(gameObject);
        }

        /// <summary>The ultra rune is created: the altar disappears in a flash of its color.</summary>
        public void Finish(Color runeColor)
        {
            BattleFx.Get().Explosion(transform.position, 3f, runeColor);
            Destroy(gameObject);
        }
    }
}
