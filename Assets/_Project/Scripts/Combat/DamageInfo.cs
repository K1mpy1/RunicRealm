using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// One instance of incoming damage: how much, and which defenses it bypasses.
    /// High-floor mobs set both pierce flags.
    /// </summary>
    public struct DamageInfo
    {
        public float amount;
        public bool ignoresDodge;
        public bool ignoresResistance;
        public GameObject source;

        public DamageInfo(float amount, bool ignoresDodge = false, bool ignoresResistance = false,
            GameObject source = null)
        {
            this.amount = amount;
            this.ignoresDodge = ignoresDodge;
            this.ignoresResistance = ignoresResistance;
            this.source = source;
        }
    }
}
