using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RunicRealm
{
    /// <summary>
    /// Owns the three floors: which one is active, the mirror item, and floor transitions.
    /// - All floors exist in the scene at once; inactive ones are frozen (see Floor).
    /// - After N waves on the starting floor the mirror drops there as an item. Picking it up unlocks
    ///   floor transitions on all floors for the rest of the level.
    /// - Using the mirror (press E anywhere): the game pauses, characters are invulnerable,
    ///   a preview of the target floor is shown; pressing E again cycles the target (Low → Middle → High → …)
    ///   and restarts the timer; when the timer runs out the transition happens.
    ///   Choosing the current floor cancels (free). A real transition costs one of the limited
    ///   transitions, which come back when any wave is completed. Leaving a floor whose boss is dead is free.
    /// </summary>
    public class FloorManager : MonoBehaviour
    {
        [Tooltip("Floors in cycle order: Low, Middle, High")]
        [SerializeField] private Floor[] floors;

        [Tooltip("Index of the floor the level starts on (1 = Middle)")]
        [SerializeField] private int startFloorIndex = 1;

        [SerializeField] private RuneSystem runes;
        [SerializeField] private BalanceConfig balance;
        [SerializeField] private LevelProgress levelProgress;
        [SerializeField] private CameraFollow cameraFollow;

        [Tooltip("The mirror item dropped on the starting floor (has a MirrorPickup)")]
        [SerializeField] private GameObject mirrorPrefab;

        private int targetIndex;
        private FloorSwipe swipe;
        private bool arrivalProtectionReady; // earned by completing a wave, spent by the next transition

        public IReadOnlyList<Floor> Floors => floors;
        public Floor ActiveFloor { get; private set; }
        public int ActiveIndex => Array.IndexOf(floors, ActiveFloor);

        /// <summary>The mirror item has dropped (lies on the starting floor).</summary>
        public bool MirrorSpawned { get; private set; }

        /// <summary>The mirror was picked up: E opens floor transitions on any floor, for good.</summary>
        public bool TravelUnlocked { get; private set; }
        public int TransitionsUsed { get; private set; }
        public int TransitionsLeft =>
            balance != null ? Mathf.Max(0, balance.maxTransitionsWithoutWave - TransitionsUsed) : 0;

        /// <summary>
        /// The active floor's boss is dead: no waves are left there to win transitions back,
        /// so leaving it costs nothing (otherwise the player could get stuck on it).
        /// </summary>
        public bool FreeTravel => ActiveFloor != null && ActiveFloor.Waves != null && ActiveFloor.Waves.IsBossDefeated;

        public bool IsPreviewing { get; private set; }
        public Floor PreviewTarget { get; private set; }

        /// <summary>The floor on the screen: the previewed one during the preview, otherwise the active one.</summary>
        public Floor ViewedFloor => PreviewTarget != null ? PreviewTarget : ActiveFloor;

        public float PreviewTimeLeft { get; private set; }
        public float TimerFraction =>
            balance != null && balance.transitionTimer > 0f ? Mathf.Clamp01(PreviewTimeLeft / balance.transitionTimer) : 0f;

        /// <summary>Fired when another floor becomes the active one (also once at the start).</summary>
        public event Action<Floor> ActiveFloorChanged;

        /// <summary>Fired when the remaining transitions change or the mirror is picked up.</summary>
        public event Action TransitionsChanged;

        /// <summary>Fired when E is pressed but no transitions are left.</summary>
        public event Action TransitionDenied;

        private void Start()
        {
            if (floors == null || floors.Length == 0 || balance == null || runes == null || cameraFollow == null)
            {
                Debug.LogError("FloorManager: floors, BalanceConfig, RuneSystem or CameraFollow is not assigned", this);
                enabled = false;
                return;
            }

            startFloorIndex = Mathf.Clamp(startFloorIndex, 0, floors.Length - 1);
            ActiveFloor = floors[startFloorIndex];

            // Freeze first, so no inactive floor ever runs a frame
            for (int i = 0; i < floors.Length; i++)
            {
                if (i != startFloorIndex) floors[i].Freeze();
            }

            var characters = new List<PlayerController>();
            foreach (Floor floor in floors) characters.Add(floor.Character);
            runes.Initialize(characters, ActiveFloor.Character);

            cameraFollow.SetTarget(ActiveFloor.Character.transform, snap: true);
            swipe = cameraFollow.gameObject.AddComponent<FloorSwipe>();
            cameraFollow.gameObject.AddComponent<ScreenLook>().Init(this);

            ActiveFloor.Waves.WaveStarted += OnStartFloorWaveStarted;
            if (levelProgress != null) levelProgress.WavesCompletedChanged += OnAnyWaveCompleted;
            MirrorPickup.Collected += OnMirrorCollected;

            ActiveFloorChanged?.Invoke(ActiveFloor);
        }

        private void OnDestroy()
        {
            if (floors != null && startFloorIndex < floors.Length && floors[startFloorIndex] != null
                && floors[startFloorIndex].Waves != null)
                floors[startFloorIndex].Waves.WaveStarted -= OnStartFloorWaveStarted;
            if (levelProgress != null) levelProgress.WavesCompletedChanged -= OnAnyWaveCompleted;
            MirrorPickup.Collected -= OnMirrorCollected;

            if (IsPreviewing) Time.timeScale = 1f;
        }

        // ---------- Mirror ----------

        private void OnStartFloorWaveStarted(int waveNumber)
        {
            if (MirrorSpawned) return;
            if (waveNumber >= balance.mirrorAppearsAtWave) SpawnMirror();
        }

        /// <summary>The mirror drops once as an item on the starting floor, 20–25 units from its character.</summary>
        private void SpawnMirror()
        {
            MirrorSpawned = true;
            Floor floor = floors[startFloorIndex];
            Vector2 point = FindMirrorPoint(floor);
            Instantiate(mirrorPrefab, point, Quaternion.identity, floor.transform);
            Debug.Log($"[FloorManager] The mirror appeared at {point}");
        }

        /// <summary>Picking the mirror up unlocks floor transitions for the rest of the level.</summary>
        private void OnMirrorCollected()
        {
            if (TravelUnlocked) return;
            TravelUnlocked = true;
            Debug.Log("[FloorManager] Mirror collected: floor transitions unlocked");
            TransitionsChanged?.Invoke();
        }

        /// <summary>A reachable point 20–25 units from the floor's character, inside the arena.</summary>
        private Vector2 FindMirrorPoint(Floor floor)
        {
            Vector2 origin = floor.Character.transform.position;

            for (int attempt = 0; attempt < 80; attempt++)
            {
                Vector2 direction = UnityEngine.Random.insideUnitCircle.normalized;
                if (direction == Vector2.zero) continue;

                Vector2 point = origin + direction * UnityEngine.Random.Range(balance.mirrorMinDistance, balance.mirrorMaxDistance);
                if (floor.ContainsPoint(point, balance.mirrorEdgeMargin)) return point;
            }

            // Fallback (tiny arena): toward the arena center, clamped inside
            Vector2 center = floor.transform.position;
            Vector2 toCenter = center - origin;
            Vector2 fallback = origin + (toCenter.sqrMagnitude > 0.01f ? toCenter.normalized : Vector2.right) * balance.mirrorMinDistance;
            Vector2 half = floor.Data.arenaSize / 2f - Vector2.one * balance.mirrorEdgeMargin;
            fallback.x = Mathf.Clamp(fallback.x, center.x - half.x, center.x + half.x);
            fallback.y = Mathf.Clamp(fallback.y, center.y - half.y, center.y + half.y);
            return fallback;
        }

        private void OnAnyWaveCompleted(int totalWaves)
        {
            arrivalProtectionReady = true;
            if (TransitionsUsed == 0) return;
            TransitionsUsed = 0;
            TransitionsChanged?.Invoke();
        }

        // ---------- Using the mirror ----------

        private void Update()
        {
            bool pressed = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;

            if (IsPreviewing)
            {
                UpdatePreview(pressed);
                return;
            }

            // timeScale 0 means another screen (choice, pause, defeat) is open
            if (!TravelUnlocked || Time.timeScale <= 0f || !pressed) return;

            if (TransitionsLeft > 0 || FreeTravel) BeginPreview();
            else TransitionDenied?.Invoke();
        }

        private void BeginPreview()
        {
            IsPreviewing = true;
            Time.timeScale = 0f;
            SetInvulnerable(true);

            targetIndex = (ActiveIndex + 1) % floors.Length;
            PreviewTimeLeft = balance.transitionTimer;
            ShowPreview();
        }

        // The timer uses unscaled time, because the game is paused (timeScale 0)
        private void UpdatePreview(bool pressed)
        {
            if (pressed)
            {
                targetIndex = (targetIndex + 1) % floors.Length;
                PreviewTimeLeft = balance.transitionTimer;
                ShowPreview();
                return;
            }

            PreviewTimeLeft -= Time.unscaledDeltaTime;
            if (PreviewTimeLeft <= 0f) EndPreview();
        }

        /// <summary>Swipes to the target floor: up to a higher floor, down to a lower one.</summary>
        private void ShowPreview()
        {
            int shownIndex = Array.IndexOf(floors, ViewedFloor);
            PreviewTarget = floors[targetIndex];
            if (targetIndex == shownIndex) return; // a level with one floor

            Color color = PreviewTarget.Data != null ? UiKit.Of(PreviewTarget.Data.tier) : Color.white;
            swipe.Play(PreviewTarget.Character.transform, targetIndex > shownIndex, balance.floorSwipeSeconds, color);
        }

        private void EndPreview()
        {
            IsPreviewing = false;
            PreviewTarget = null;
            Time.timeScale = 1f;
            SetInvulnerable(false);

            if (targetIndex == ActiveIndex)
            {
                // Cancelled: back to the own floor, the attempt is not spent
                cameraFollow.SetTarget(ActiveFloor.Character.transform, snap: true);
                return;
            }

            if (!FreeTravel)
            {
                TransitionsUsed++;
                TransitionsChanged?.Invoke();
            }
            SwitchTo(targetIndex);

            if (!arrivalProtectionReady) return;
            arrivalProtectionReady = false;
            ActiveFloor.Character.GetComponent<Health>().ProtectFor(balance.arrivalProtectionSeconds);
        }

        private void SwitchTo(int index)
        {
            Floor previous = ActiveFloor;
            Floor next = floors[index];

            // Runes move to the new character first, so freezing the old floor does not freeze them
            runes.SetActiveCharacter(next.Character);
            previous.Freeze();
            next.Unfreeze();

            ActiveFloor = next;
            cameraFollow.SetTarget(next.Character.transform, snap: true);
            ActiveFloorChanged?.Invoke(next);
        }

        private void SetInvulnerable(bool value)
        {
            foreach (Floor floor in floors) floor.Character.GetComponent<Health>().Invulnerable = value;
        }
    }
}
