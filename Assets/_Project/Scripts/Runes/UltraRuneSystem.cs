using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Creation of ultra runes. Slots open by the number of waves completed on the whole level
    /// (BalanceConfig.ultraWaveThresholds). While a slot is free and at least one recipe is complete, an altar stands on
    /// the active floor. The player draws the symbol there with one try: a failed drawing breaks the altar, and a new one
    /// appears a while later; a good one merges the runes of the recipe. Lives on the Level object next to RuneSystem.
    /// </summary>
    public class UltraRuneSystem : MonoBehaviour
    {
        private const int PlacementAttempts = 60;

        [Tooltip("Has the list of all ultra runes")]
        [SerializeField] private RunePool pool;
        [SerializeField] private RuneSystem runes;

        [Tooltip("Wave thresholds of the slots and the altar's numbers")]
        [SerializeField] private BalanceConfig balance;
        [SerializeField] private LevelProgress levelProgress;
        [SerializeField] private FloorManager floorManager;
        [SerializeField] private UltraAltar altarPrefab;

        /// <summary>Every floor has its own altar: like everything else it waits there while the player is away.</summary>
        private class FloorAltar
        {
            public UltraAltar altar;
            public float wait; // seconds until the next one may appear
        }

        private readonly Dictionary<Floor, FloorAltar> altars = new Dictionary<Floor, FloorAltar>();
        private readonly List<UltraRuneData> ready = new List<UltraRuneData>();
        private int debugSlots;

        /// <summary>Ultra runes created on this level.</summary>
        public int Created { get; private set; }

        public int MaxSlots => balance.ultraWaveThresholds.Length;

        public int OpenSlots
        {
            get
            {
                int open = 0;
                foreach (int waves in balance.ultraWaveThresholds)
                {
                    if (levelProgress.TotalWavesCompleted >= waves) open++;
                }
                return Mathf.Min(MaxSlots, open + debugSlots);
            }
        }

        /// <summary>Waves completed on the level needed for the next slot; 0 = all slots are open.</summary>
        public int NextSlotWaves
        {
            get
            {
                int next = 0;
                foreach (int waves in balance.ultraWaveThresholds)
                {
                    if (waves > levelProgress.TotalWavesCompleted && (next == 0 || waves < next)) next = waves;
                }
                return next;
            }
        }

        public int WavesCompleted => levelProgress.TotalWavesCompleted;
        public IReadOnlyList<UltraRuneData> All => pool.ultraRunes;

        private void Awake()
        {
            if (pool != null && runes != null && balance != null && levelProgress != null && floorManager != null && altarPrefab != null) return;
            Debug.LogError("UltraRuneSystem: a reference is not assigned (menu RunicRealm → Add Ultra Runes sets them)", this);
            enabled = false;
        }

        private void Update()
        {
            Floor floor = floorManager.ActiveFloor;
            if (floor == null || Time.timeScale <= 0f) return;
            if (!altars.TryGetValue(floor, out FloorAltar place)) altars.Add(floor, place = new FloorAltar());

            FindReady(floor);
            if (place.altar != null)
            {
                // Its runes were used up on another floor, or the last slot was taken there
                if (ready.Count == 0) Destroy(place.altar.gameObject);
                return;
            }

            place.wait -= Time.deltaTime;
            if (ready.Count == 0 || place.wait > 0f) return;
            if (TryFindPoint(floor, out Vector2 point)) Place(floor, place, point); // no free point: try again on the next frame
        }

        /// <summary>Ultra runes that can be created right now on this floor.</summary>
        private void FindReady(Floor floor)
        {
            ready.Clear();
            if (Created >= OpenSlots) return;
            foreach (UltraRuneData ultra in pool.ultraRunes)
            {
                if (ultra != null && runes.HasRecipe(ultra) && RunePool.FitsHere(ultra, floor.Data, floor.Character.Data)) ready.Add(ultra);
            }
        }

        private void Place(Floor floor, FloorAltar place, Vector2 point)
        {
            place.altar = Instantiate(altarPrefab, point, Quaternion.identity, floor.transform);
            place.altar.Touched += () => Open(place);
            BattleFx.Get().Ring(point, 4f, UltraAltar.Color, 0.6f);
            BattleFx.Get().Text((Vector2)floor.Character.transform.position + Vector2.up * 1.5f, Loc.T("An altar of ultra runes has appeared", "Появился алтарь ультрарун"), UltraAltar.Color, 1.3f);
            Debug.Log($"[UltraRuneSystem] An altar appeared at {point}, ready: {string.Join(", ", ready.ConvertAll(u => u.displayName))}");
        }

        private void Open(FloorAltar place)
        {
            if (RuneChoiceScreen.Instance == null)
            {
                Debug.LogError("UltraRuneSystem: there is no RuneChoiceScreen in the scene", this);
                return;
            }
            FindReady(floorManager.ActiveFloor);
            RuneChoiceScreen.Instance.OpenAltar(ready, balance.ultraAltarRespawnSeconds, drawn => OnDrawn(place, drawn));
        }

        /// <param name="drawn">The recognized ultra rune, or null if the drawing failed.</param>
        private void OnDrawn(FloorAltar place, UltraRuneData drawn)
        {
            place.wait = balance.ultraAltarRespawnSeconds;
            if (drawn == null || !runes.Merge(drawn))
            {
                place.altar.Break();
                Debug.Log("[UltraRuneSystem] The drawing failed: the altar broke");
                return;
            }

            Created++;
            place.altar.Finish(drawn.color);
            SaveSystem.Discover(drawn);
            Debug.Log($"[UltraRuneSystem] Created: {drawn.displayName} ({Created} / {MaxSlots})");
        }

        /// <summary>A free point near the character, away from the barriers and obstacles.</summary>
        private bool TryFindPoint(Floor floor, out Vector2 point)
        {
            Vector2 origin = floor.Character.transform.position;
            for (int i = 0; i < PlacementAttempts; i++)
            {
                Vector2 direction = Quaternion.Euler(0f, 0f, Random.value * 360f) * Vector2.right;
                point = origin + direction * Random.Range(balance.ultraAltarMinDistance, balance.ultraAltarMaxDistance);
                if (floor.ContainsPoint(point, balance.ultraAltarClearance) && floor.IsFree(point, balance.ultraAltarClearance)) return true;
            }
            point = default;
            return false;
        }

        // Right-click the component header in Play mode: no need to play 10 waves to see an altar
        [ContextMenu("Debug: Open A Slot And Give A Recipe")]
        private void DebugGiveRecipe()
        {
            if (!Application.isPlaying) return;
            Floor floor = floorManager.ActiveFloor;
            List<UltraRuneData> possible = pool.ultraRunes.FindAll(u => u != null && RunePool.FitsHere(u, floor.Data, floor.Character.Data)
                && runes.GetLevel(u) == 0 && !u.recipe.Exists(i => runes.IsUsedUp(i.rune)));
            if (possible.Count == 0) return;

            if (Created >= OpenSlots) debugSlots++;
            foreach (RuneIngredient ingredient in possible[Random.Range(0, possible.Count)].recipe)
            {
                while (runes.GetLevel(ingredient.rune) < ingredient.level && runes.AddOrLevelUp(ingredient.rune)) { }
            }
        }
    }
}
