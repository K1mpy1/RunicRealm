using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Base of every rune archetype. RuneSystem spawns the prefab as a child of the character
    /// and calls Init; the archetype reads its numbers for the current level from RuneData.
    /// Subclass CooldownRune or AuraRune, not this class directly.
    /// </summary>
    public abstract class RuneBehaviour : MonoBehaviour
    {
        public RuneData Data { get; private set; }
        public int Level { get; private set; }

        /// <summary>The character that owns the rune (damage source).</summary>
        protected GameObject Owner { get; private set; }

        protected RuneLevelStats Stats => Data.GetLevel(Level);

        public void Init(GameObject owner, RuneData data, int level)
        {
            Owner = owner;
            Data = data;
            Level = level;
            OnInit();
        }

        public void SetLevel(int level)
        {
            Level = Mathf.Clamp(level, 1, Data.MaxLevel);
            OnLevelChanged();
        }

        protected virtual void OnInit() { }
        protected virtual void OnLevelChanged() { }
    }
}
