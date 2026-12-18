using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Pulls in XP orbs that come within the character's pickup radius (from CharacterData).
    /// The orb then flies to the character and adds its XP to CharmExperience.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(CharmExperience))]
    public class PickupCollector : MonoBehaviour
    {
        private PlayerController player;
        private CharmExperience experience;

        public float Radius => player.Data != null ? player.Data.pickupRadius : 0f;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            experience = GetComponent<CharmExperience>();
        }

        private void Update()
        {
            float radiusSqr = Radius * Radius;
            Vector2 position = transform.position;

            foreach (XpOrb orb in XpOrb.Active)
            {
                if (orb.IsAttracted) continue;
                if (((Vector2)orb.transform.position - position).sqrMagnitude <= radiusSqr) orb.Attract(experience);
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
