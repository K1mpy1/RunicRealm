using System;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// The charm XP bar. Collected XP (multiplied by the charm-XP bonus) fills the bar;
    /// when it is full, BarFilled fires (a charm choice follows), the bar empties and
    /// the next fill needs more XP. Numbers come from CharmConfig via CharmSystem.
    /// </summary>
    [RequireComponent(typeof(CharmSystem))]
    public class CharmExperience : MonoBehaviour
    {
        private CharmSystem charms;

        /// <summary>XP in the bar now.</summary>
        public float Current { get; private set; }

        /// <summary>XP needed to fill the bar this time.</summary>
        public float Required { get; private set; } = 1f;

        /// <summary>How many times the bar has been filled so far.</summary>
        public int Fills { get; private set; }

        /// <summary>Bar fill, 0..1.</summary>
        public float Fraction => Required > 0f ? Mathf.Clamp01(Current / Required) : 0f;

        /// <summary>Fired after XP is added or the bar changes; the argument is the XP in the bar.</summary>
        public event Action<float> Changed;

        /// <summary>Fired every time the bar fills up (possibly several times in one Add).</summary>
        public event Action BarFilled;

        private void Awake()
        {
            charms = GetComponent<CharmSystem>();
            if (charms.Config == null)
            {
                Debug.LogError("CharmExperience: CharmSystem has no CharmConfig", this);
                enabled = false;
                return;
            }
            Required = charms.Config.xpForFirstCharm;
        }

        public void Add(float amount)
        {
            if (amount <= 0f || !enabled) return;

            Current += amount * charms.XpMultiplier;
            while (Current >= Required)
            {
                Current -= Required;
                Required *= charms.Config.xpRequirementGrowth;
                Fills++;
                BarFilled?.Invoke();
            }
            Changed?.Invoke(Current);
        }
    }
}
