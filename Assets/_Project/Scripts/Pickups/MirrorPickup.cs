using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// The mirror as an item lying on the ground. Touching it gives the level the ability to travel
    /// between floors (for good, on all floors). Like a rune reward it is shown by an arrow when off screen.
    /// Needs a trigger collider.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class MirrorPickup : MonoBehaviour
    {
        private static readonly List<MirrorPickup> active = new List<MirrorPickup>();

        /// <summary>Mirrors currently lying in the scene (used by the off-screen arrow indicator).</summary>
        public static IReadOnlyList<MirrorPickup> Active => active;

        /// <summary>Fired when a character picks the mirror up.</summary>
        public static event Action Collected;

        [Tooltip("Gentle bobbing so the item is easy to spot (cosmetic)")]
        [SerializeField] private float bobHeight = 0.25f;
        [SerializeField] private float bobSpeed = 3f;

        private Vector3 basePosition;
        private bool taken;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            active.Clear();
            Collected = null;
        }

        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);

        private void Start()
        {
            basePosition = transform.position;
            if (TryGetComponent(out SpriteRenderer sprite)) sprite.sprite = VfxSprites.Body(BodyShape.Hex); // a cut pane
            PickupGlow.Add(gameObject, new Color(0.55f, 0.85f, 1f), 5f);
        }

        private void Update()
        {
            transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (taken || !other.TryGetComponent(out PlayerController _)) return;

            taken = true;
            Collected?.Invoke();
            Destroy(gameObject);
        }
    }
}
