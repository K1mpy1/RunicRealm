using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// An artifact lying on the ground. Touching it gives its bonus to the character who touched it
    /// (the one of this floor). Off screen it is shown by an arrow. Needs a trigger collider.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ArtifactPickup : MonoBehaviour
    {
        private static readonly List<ArtifactPickup> active = new List<ArtifactPickup>();

        /// <summary>Artifacts on the active floor (a frozen floor disables its own).</summary>
        public static IReadOnlyList<ArtifactPickup> Active => active;

        /// <summary>Fired when a character picks an artifact up.</summary>
        public static event Action<PlayerController, ArtifactRoll> Collected;

        [Tooltip("Recolored by rarity")]
        [SerializeField] private SpriteRenderer sprite;

        [Tooltip("Gentle bobbing so the item is easy to spot (cosmetic)")]
        [SerializeField] private float bobHeight = 0.25f;
        [SerializeField] private float bobSpeed = 3f;

        private Vector3 basePosition;
        private bool taken;

        public ArtifactRoll Artifact { get; private set; }
        public Color Color { get; private set; } = Color.white;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            active.Clear();
            Collected = null;
        }

        private void Awake() => basePosition = transform.position;
        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);

        public void Init(ArtifactRoll artifact, Color color)
        {
            Artifact = artifact;
            Color = color;
            if (sprite != null) sprite.color = color;
            PickupGlow.Add(gameObject, color, 4f, artifact.data != null ? UiKit.Glyph(UiKit.GlyphOf(artifact.data.type)) : null);
        }

        private void Update()
        {
            transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (taken || Artifact.data == null || !other.TryGetComponent(out PlayerController player)) return;
            if (!player.TryGetComponent(out CharacterArtifacts artifacts)) return;

            taken = true;
            artifacts.Add(Artifact);
            Debug.Log($"[ArtifactPickup] {(player.Data != null ? player.Data.displayName : player.name)}: " +
                      $"{Artifact.data.displayName} ({Artifact.rarity}), {Artifact.Bonus}");
            Collected?.Invoke(player, Artifact);
            Destroy(gameObject);
        }
    }
}
