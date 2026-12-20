using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Wave reward lying on the ground. Touching it opens the "choose 1 of 3 runes" screen.
    /// Needs a trigger collider.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class RuneReward : MonoBehaviour
    {
        [Tooltip("Spin speed in degrees per second, so the reward is easy to spot")]
        [SerializeField] private float spinSpeed = 90f;

        private static readonly System.Collections.Generic.List<RuneReward> active =
            new System.Collections.Generic.List<RuneReward>();

        /// <summary>Rewards currently lying in the scene (used by the off-screen arrow indicator).</summary>
        public static System.Collections.Generic.IReadOnlyList<RuneReward> Active => active;

        // Static lists survive Play mode restarts when domain reload is off — clear them on start
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => active.Clear();

        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);

        private bool taken;

        private void Start() => PickupGlow.Add(gameObject, new Color(0.75f, 0.5f, 1f), 4f, UiKit.Glyph("rune1"));

        private void Update()
        {
            transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (taken || !other.TryGetComponent(out PlayerController _)) return;

            taken = true;

            if (RuneChoiceScreen.Instance != null) RuneChoiceScreen.Instance.Open();
            else Debug.LogError("RuneReward: there is no RuneChoiceScreen in the scene", this);
            Destroy(gameObject);
        }
    }
}
