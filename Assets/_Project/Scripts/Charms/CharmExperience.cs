using System;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Collected charm XP. For now only accumulates; the "bar full → choose 1 of 2 charms"
    /// logic will be added together with CharmSystem.
    /// </summary>
    public class CharmExperience : MonoBehaviour
    {
        public float Current { get; private set; }

        /// <summary>Fired after XP is added; the argument is the new total.</summary>
        public event Action<float> Changed;

        public void Add(float amount)
        {
            if (amount <= 0f) return;
            Current += amount;
            Changed?.Invoke(Current);
        }
    }
}
