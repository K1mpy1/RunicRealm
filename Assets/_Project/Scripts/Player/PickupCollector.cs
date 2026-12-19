using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Pulls in XP orbs that come within the character's pickup radius (CharacterStats).
    /// The orb then flies to the character and adds its XP to CharmExperience.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PickupCollector : MonoBehaviour
    {
        [Tooltip("The charm XP bar shared by all characters (on the Level object)")]
        [SerializeField] private CharmExperience experience;

        private PlayerController player;

        public float Radius => player != null && player.Stats != null ? player.Stats.Get(StatType.PickupRadius) : 0f;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
        }

        private void Update()
        {
            if (experience == null) return;

            float radiusSqr = Radius * Radius;
            Vector2 position = transform.position;

            foreach (XpOrb orb in XpOrb.Active)
            {
                if (orb.IsAttracted) continue;
                if (((Vector2)orb.transform.position - position).sqrMagnitude <= radiusSqr) orb.Attract(experience, transform, player.Stats.Get(StatType.CharmXpGain));
            }
        }

        // Pickup radius in the Scene view when the player is selected
        private void OnDrawGizmosSelected()
        {
            if (player == null) player = GetComponent<PlayerController>();
            Gizmos.color = new Color(0.4f, 1f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, Radius);
        }
    }
}
