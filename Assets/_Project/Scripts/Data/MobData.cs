using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Mob data. One asset = one mob type; the prefab decides which behaviour components it has.
    /// Created in the editor: Create → RunicRealm → Mob Data.
    /// </summary>
    [CreateAssetMenu(fileName = "MobData", menuName = "RunicRealm/Mob Data")]
    public class MobData : ScriptableObject
    {
        public string displayName = "New Mob";

        [Tooltip("Prefab with a Mob component plus behaviour components (movement, attack)")]
        public Mob prefab;

        [Tooltip("Uniform scale of the prefab (size scale: tiny → giant)")]
        [Min(0.05f)]
        public float size = 1f;

        [Header("Survival")]
        [Min(1f)] public float maxHealth = 20f;
        [Range(0f, 1f)] public float dodgeChance = 0f;
        [Range(0f, 1f)] public float damageResistance = 0f;

        [Header("Movement")]
        [Tooltip("Units per second")]
        [Min(0f)] public float moveSpeed = 4f;

        [Header("Contact attack")]
        [Min(0f)] public float contactDamage = 10f;

        [Tooltip("Seconds between hits while touching the player")]
        [Min(0.05f)] public float contactInterval = 0.75f;

        [Tooltip("Attack ignores the player's dodge (High floor mobs)")]
        public bool ignoresDodge;

        [Tooltip("Attack ignores the player's damage resistance (High floor mobs)")]
        public bool ignoresResistance;

        [Header("Drop")]
        [Tooltip("Charm XP dropped on death")]
        [Min(0f)] public float charmXp = 1f;

        [Tooltip("The drop is charmXp × (mob strength ^ this). 1 = XP grows as fast as the mob's strength, 0 = fixed XP")]
        [Min(0f)] public float xpStrengthExponent = 1f;

        [Tooltip("Pickup object that carries the XP")]
        public XpOrb xpOrbPrefab;
    }
}
