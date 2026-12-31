using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Charm XP dropped by a mob. Lies on the ground until a PickupCollector pulls it in,
    /// then flies to the collector and adds its amount on arrival.
    /// </summary>
    public class XpOrb : MonoBehaviour
    {
        private static readonly List<XpOrb> active = new List<XpOrb>();

        /// <summary>All orbs currently in the scene.</summary>
        public static IReadOnlyList<XpOrb> Active => active;

        [Tooltip("Flight speed toward the collector (visual feel)")]
        [Min(0f)]
        [SerializeField] private float flySpeed = 14f;

        [Tooltip("Distance at which the orb counts as collected")]
        [Min(0.01f)]
        [SerializeField] private float collectDistance = 0.4f;

        public float Amount { get; private set; }
        public bool IsAttracted => collector != null;

        private CharmExperience collector;
        private Transform destination;
        private float multiplier = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => active.Clear();

        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);

        public void Init(float amount)
        {
            Amount = amount;
            if (TryGetComponent(out SpriteRenderer sprite))
            {
                sprite.sprite = VfxSprites.Crystal;
                sprite.sharedMaterial = VfxSprites.LineMaterial;
            }
            transform.localScale *= 1.9f; // the crystal is a part of the sprite, the rest is its halo
        }

        /// <summary>Start flying to the character; the XP goes into the shared bar on arrival.</summary>
        /// <param name="xpMultiplier">The collecting character's charm XP gain stat.</param>
        public void Attract(CharmExperience target, Transform destination, float xpMultiplier = 1f)
        {
            collector = target;
            multiplier = xpMultiplier;
            this.destination = destination;
        }

        private void Update()
        {
            if (collector == null || destination == null) return;

            Vector3 targetPos = destination.position;
            transform.position = Vector3.MoveTowards(transform.position, targetPos, flySpeed * Time.deltaTime);

            if ((transform.position - targetPos).sqrMagnitude <= collectDistance * collectDistance)
            {
                collector.Add(Amount * multiplier);
                Destroy(gameObject);
            }
        }
    }
}
