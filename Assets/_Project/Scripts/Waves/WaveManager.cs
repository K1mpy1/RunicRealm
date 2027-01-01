using System;
using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Runs the waves of one floor:
    /// - each wave spawns its mobs gradually, in groups (several mobs at once, each in its own place);
    /// - when nextWaveStartThreshold of a wave is killed, the next wave starts (waves overlap);
    /// - when rewardThreshold is killed, the rune reward drops where that last mob died;
    /// - when waveCompleteThreshold is killed, the wave is completed (counters, transitions, boss);
    /// - mobs still alive from a completed wave join the next wave but keep their own strength.
    /// - after the last wave the floor's boss appears (with its escort); killing it is reported to LevelProgress.
    /// Place it on the floor's arena object (the arena center is this object's position).
    /// </summary>
    public class WaveManager : MonoBehaviour
    {
        [SerializeField] private FloorData floorData;
        [SerializeField] private BalanceConfig balance;

        [Tooltip("Who the mobs chase")]
        [SerializeField] private Health player;

        [Tooltip("Reward dropped when a wave is completed")]
        [SerializeField] private RuneReward rewardPrefab;

        [Tooltip("Level-wide wave counter (used for mob strength growth)")]
        [SerializeField] private LevelProgress levelProgress;

        /// <summary>Runtime state of one wave.</summary>
        private class WaveRuntime
        {
            public int Number;
            public WaveDefinition Definition;
            public Queue<MobData> Pending;
            public float NextSpawnTime;
            public int GroupsSpawned;
            public int NextGroupSize; // rolled in advance: the group waits until there is room for all of it

            public int Planned;       // mobs this wave spawns itself
            public int TransferredIn; // leftovers inherited from the previous wave
            public int Killed;
            public bool NextStarted;
            public bool RewardDropped;
            public bool Completed;

            /// <summary>Mobs this wave spawned itself that are still alive (leftovers included).</summary>
            public int SpawnedAlive;

            /// <summary>After completion: the wave that took over this wave's leftovers.</summary>
            public WaveRuntime MergedInto;

            public readonly List<Mob> Alive = new List<Mob>();
            public int Total => Planned + TransferredIn;
        }

        private float floorTime;
        private Vector2 lastPlayerPos;
        private Vector2 playerVelocity;

        private readonly List<WaveRuntime> waves = new List<WaveRuntime>();
        private readonly Dictionary<Mob, WaveRuntime> owners = new Dictionary<Mob, WaveRuntime>();

        private WaveConfig config;

        /// <summary>Waves of this floor on the chosen level of the campaign (found once: the level cannot change during play).</summary>
        private WaveConfig Config => config != null ? config : config = LevelLoadout.WavesOf(floorData);

        public int WaveCount => Config != null ? Config.waves.Length : 0;

        /// <summary>Number of the newest wave that has started (shown in the UI).</summary>
        public int CurrentWave { get; private set; }

        public int CompletedWaves { get; private set; }

        public event Action<int> WaveStarted;
        public event Action<int> WaveCompleted;
        public event Action AllWavesCompleted;

        /// <summary>Fired when the boss appears.</summary>
        public event Action<Mob> BossSpawned;

        /// <summary>Fired when the boss dies.</summary>
        public event Action BossDefeated;

        /// <summary>The floor's boss while it is alive.</summary>
        public Mob Boss { get; private set; }

        /// <summary>All waves are done and the boss is coming or fighting.</summary>
        public bool BossStage { get; private set; }
        public bool IsBossDefeated { get; private set; }

        private float bossSpawnAt = -1f;
        private readonly Queue<MobData> escortPending = new Queue<MobData>();
        private float nextEscortTime;

        /// <summary>Directions (degrees around the player) already used by the group being spawned.</summary>
        private readonly List<float> groupAngles = new List<float>();
        private float bossStrength = 1f;

        private readonly List<Mob> stragglers = new List<Mob>();
        private float nextRegroupAt;

        private void Start()
        {
            if (Config == null || balance == null || player == null)
            {
                Debug.LogError("WaveManager: the floor has no waves (LevelData, FloorData.waveConfig), or BalanceConfig or player is not assigned", this);
                enabled = false;
                return;
            }
            lastPlayerPos = player.transform.position;
            StartWave(1);
        }

        private void Update()
        {
            if (player.IsDead) return;
            floorTime += Time.deltaTime; // the floor's own clock: it does not run while the floor is frozen
            TrackPlayerVelocity();
            RegroupStragglers();

            // Gradual spawn: every active wave releases one group of mobs per interval
            for (int i = 0; i < waves.Count; i++)
            {
                WaveRuntime wave = waves[i];
                if (wave.Pending.Count == 0 || floorTime < wave.NextSpawnTime) continue;

                // Never more than maxAliveWaveFraction of the wave's mobs on the field at once
                int cap = Mathf.Max(1, Mathf.FloorToInt(wave.Planned * balance.maxAliveWaveFraction + 0.0001f));
                int size = Mathf.Min(wave.NextGroupSize, wave.Pending.Count, cap);

                // Dead mobs are not replaced one by one: wait until the whole group fits under the limit
                if (wave.SpawnedAlive + size > cap) continue;

                wave.NextSpawnTime = floorTime + Config.GroupInterval(wave.Number);
                wave.GroupsSpawned++;
                wave.NextGroupSize = Config.RollGroupSize(wave.Number, wave.GroupsSpawned);

                groupAngles.Clear();
                for (int n = 0; n < size; n++) Spawn(wave, wave.Pending.Dequeue(), PickSpawnPoint());
            }

            UpdateBossStage();
        }

        // ---------- Mobs left behind ----------

        /// <summary>
        /// The player outruns most mobs, so a run in any direction would leave the whole wave behind them. Mobs that
        /// fell behind off screen on the crowded side come back from the emptiest one, HP and wave unchanged.
        /// </summary>
        private void RegroupStragglers()
        {
            if (Config.regroupInterval <= 0f || floorTime < nextRegroupAt) return;
            nextRegroupAt = floorTime + Config.regroupInterval;
            if (playerVelocity.sqrMagnitude < 1f || owners.Count <= Config.fewMobsThreshold) return;

            Vector2 playerPos = player.transform.position;
            stragglers.Clear();
            foreach (Mob mob in owners.Keys)
            {
                if (mob == null || mob.TryGetComponent(out DashMovement _)) continue; // a dash would leave its trail across the map
                Vector2 offset = (Vector2)mob.transform.position - playerPos;
                if (Vector2.Dot(offset, playerVelocity) >= 0f) continue; // ahead of the player: it will meet them
                if (offset.magnitude < OffscreenDistance(playerPos, offset.normalized) + mob.transform.localScale.x * 0.5f) continue;
                if (SideShare(offset, playerPos) > Config.regroupSideShare) stragglers.Add(mob);
            }

            groupAngles.Clear();
            for (int i = 0; i < stragglers.Count && i < Config.regroupPerCheck; i++) stragglers[i].Relocate(PickSpawnPoint());
        }

        /// <summary>Share of the living mobs within 90° of this direction from the player.</summary>
        private float SideShare(Vector2 direction, Vector2 playerPos)
        {
            int same = 0;
            foreach (Mob mob in owners.Keys)
            {
                if (mob != null && Vector2.Dot((Vector2)mob.transform.position - playerPos, direction) > 0f) same++;
            }
            return (float)same / owners.Count;
        }

        private void StartWave(int number)
        {
            if (number < 1 || number > WaveCount || number <= CurrentWave) return;

            WaveDefinition definition = Config.waves[number - 1];
            List<MobData> mobs = BuildSpawnList(definition, Config.firstBasicMobs);

            var wave = new WaveRuntime
            {
                Number = number,
                Definition = definition,
                Pending = new Queue<MobData>(mobs),
                Planned = mobs.Count,
                NextSpawnTime = floorTime,
                NextGroupSize = Config.RollGroupSize(number, 0),
            };
            waves.Add(wave);
            CurrentWave = number;
            WaveStarted?.Invoke(number);

            // An empty wave in the config completes immediately instead of blocking progress
            if (wave.Planned == 0) CompleteWave(wave, player.transform.position);
        }

        /// <summary>Expands "mob × count" entries into one shuffled list; the first few are always the wave's basic (first) type.</summary>
        private static List<MobData> BuildSpawnList(WaveDefinition definition, int firstBasicMobs)
        {
            var list = new List<MobData>();
            foreach (WaveEntry entry in definition.mobs)
            {
                if (entry.mob == null || entry.mob.prefab == null) continue;
                for (int i = 0; i < entry.count; i++) list.Add(entry.mob);
            }

            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }

            // Swap basic mobs to the front of the shuffled list
            MobData basic = definition.mobs.Find(e => e.mob != null && e.mob.prefab != null).mob;
            for (int i = 0; i < firstBasicMobs && i < list.Count; i++)
            {
                int found = list.IndexOf(basic, i);
                if (found < 0) break;
                (list[i], list[found]) = (list[found], list[i]);
            }
            return list;
        }

        /// <summary>Waves completed on all floors together (the "b" part of mob strength).</summary>
        public int LevelWaves => levelProgress != null ? levelProgress.TotalWavesCompleted : CompletedWaves;

        /// <summary>Strength multiplier mobs of this floor wave get if they spawned right now (the level's own multiplier included).</summary>
        public float StrengthOf(int waveNumber) => balance.MobStrength(waveNumber, LevelWaves) * LevelLoadout.MobStrength;

        private void Spawn(WaveRuntime wave, MobData data, Vector2 position)
        {
            Mob mob = Instantiate(data.prefab, position, Quaternion.identity, transform);
            // Strength is fixed when the mob spawns: (1 + a)^floorWave × (1 + b)^levelWaves × the level's multiplier, so mobs
            // that spawn after the player returns from another floor already include the waves cleared meanwhile
            float strength = StrengthOf(wave.Number);
            mob.Init(data, player.transform, strength, wave.Definition.tint,
                balance.MobHealthFactor(strength, data.healthGrowth) * floorData.WaveHealthFactor(wave.Number),
                balance.MobDamageFactor(strength), balance.CrowdTeamwork(wave.Number));

            // A mob spawned after its wave was completed belongs to the wave that took over
            WaveRuntime owner = Resolve(wave);
            if (owner != wave) owner.TransferredIn++;
            Assign(mob, owner);

            wave.SpawnedAlive++;
            mob.Health.Died += () =>
            {
                wave.SpawnedAlive--;
                OnMobKilled(mob);
            };
        }

        private void OnMobKilled(Mob mob)
        {
            if (!owners.TryGetValue(mob, out WaveRuntime wave)) return;

            owners.Remove(mob);
            wave.Alive.Remove(mob);
            wave.Killed++;

            if (!wave.NextStarted && wave.Killed >= Threshold(wave.Total, balance.nextWaveStartThreshold))
            {
                wave.NextStarted = true;
                StartWave(wave.Number + 1);
            }

            if (wave.Killed >= Threshold(wave.Total, balance.rewardThreshold)) DropReward(wave, mob.transform.position);

            if (!wave.Completed && wave.Killed >= Threshold(wave.Total, balance.waveCompleteThreshold))
            {
                CompleteWave(wave, mob.transform.position);
            }
        }

        /// <summary>Drops the wave's rune reward, once per wave.</summary>
        private void DropReward(WaveRuntime wave, Vector3 position)
        {
            if (wave.RewardDropped) return;
            wave.RewardDropped = true;

            if (rewardPrefab != null) Instantiate(rewardPrefab, position, Quaternion.identity, transform);
            else Debug.LogWarning("WaveManager: rewardPrefab is not assigned, no reward will drop", this);
            Debug.Log($"[WaveManager] Wave {wave.Number} reward at {position}");
        }

        private void CompleteWave(WaveRuntime wave, Vector3 rewardPosition)
        {
            wave.Completed = true;
            CompletedWaves++;
            if (levelProgress != null) levelProgress.ReportWaveCompleted();

            // Normally dropped earlier (rewardThreshold); a completed wave never ends without a reward
            DropReward(wave, rewardPosition);
            Debug.Log($"[WaveManager] Wave {wave.Number} completed");

            if (!wave.NextStarted)
            {
                wave.NextStarted = true;
                StartWave(wave.Number + 1);
            }

            // Leftovers join the next wave (their strength stays as it was at spawn)
            WaveRuntime next = waves.Find(w => w.Number == wave.Number + 1);
            if (next != null)
            {
                wave.MergedInto = next;
                foreach (Mob mob in wave.Alive)
                {
                    owners[mob] = next;
                    next.Alive.Add(mob);
                    next.TransferredIn++;
                }
                wave.Alive.Clear();
            }

            WaveCompleted?.Invoke(wave.Number);
            if (CompletedWaves >= WaveCount && !BossStage)
            {
                AllWavesCompleted?.Invoke();
                BeginBossStage();
            }
        }

        // ---------- Boss ----------

        private void BeginBossStage()
        {
            BossStage = true;
            if (Config.boss == null || Config.boss.prefab == null)
            {
                Debug.Log("[WaveManager] All waves done; this floor has no boss", this);
                return;
            }

            // The boss is one stage after the last wave: it uses the strength of wave (last + 1)
            bossStrength = StrengthOf(WaveCount + 1);
            bossSpawnAt = floorTime + balance.bossStageDelay;

            foreach (WaveEntry entry in Config.bossEscort)
            {
                if (entry.mob == null || entry.mob.prefab == null) continue;
                for (int i = 0; i < entry.count; i++) escortPending.Enqueue(entry.mob);
            }
            Debug.Log($"[WaveManager] All waves done: the boss comes in {balance.bossStageDelay:0.#} s", this);
        }

        private void UpdateBossStage()
        {
            if (bossSpawnAt >= 0f && floorTime >= bossSpawnAt)
            {
                bossSpawnAt = -1f;
                SpawnBoss();
            }

            // The escort comes in groups after the boss
            if (Boss != null && escortPending.Count > 0 && floorTime >= nextEscortTime)
            {
                nextEscortTime = floorTime + Config.GroupInterval(WaveCount + 1);
                int size = Mathf.Min(Config.RollGroupSize(WaveCount + 1, 0), escortPending.Count);
                groupAngles.Clear();
                for (int n = 0; n < size; n++)
                {
                    MobData data = escortPending.Dequeue();
                    Mob escort = Instantiate(data.prefab, PickSpawnPoint(), Quaternion.identity, transform);
                    escort.Init(data, player.transform, bossStrength, null,
                        balance.MobHealthFactor(bossStrength, data.healthGrowth), balance.MobDamageFactor(bossStrength));
                }
            }
        }

        private void SpawnBoss()
        {
            MobData data = Config.boss;
            groupAngles.Clear();
            Boss = Instantiate(data.prefab, PickSpawnPoint(), Quaternion.identity, transform);
            Boss.Init(data, player.transform, bossStrength, null,
                balance.MobHealthFactor(bossStrength, data.healthGrowth), balance.MobDamageFactor(bossStrength));
            nextEscortTime = floorTime;

            Mob boss = Boss;
            boss.Health.Died += () => OnBossDied(boss.transform.position);
            Debug.Log($"[WaveManager] Boss {data.displayName} appeared (strength ×{bossStrength:0.00})", this);
            BossSpawned?.Invoke(boss);
        }

        private void OnBossDied(Vector3 position)
        {
            Boss = null;
            IsBossDefeated = true;
            if (rewardPrefab != null) Instantiate(rewardPrefab, position, Quaternion.identity, transform);
            if (levelProgress != null) levelProgress.ReportBossKilled();
            BossDefeated?.Invoke();
        }

        /// <summary>How many kills out of total reach the fraction (at least 1).</summary>
        private static int Threshold(int total, float fraction)
        {
            // Small epsilon: 20 × 0.95f is 18.9999… in float math, which would floor to 18
            int needed = Mathf.FloorToInt(total * fraction + 0.0001f);
            return Mathf.Clamp(needed, 1, Mathf.Max(1, total));
        }

        private void Assign(Mob mob, WaveRuntime wave)
        {
            owners[mob] = wave;
            wave.Alive.Add(mob);
        }

        private static WaveRuntime Resolve(WaveRuntime wave)
        {
            while (wave.MergedInto != null) wave = wave.MergedInto;
            return wave;
        }

        /// <summary>
        /// Picks the emptiest side of the player (fewest mobs). If there are almost no mobs,
        /// picks the side the player is heading to instead. Mobs of one group get different sides (groupAngles).
        /// </summary>
        private Vector2 PickSpawnPoint()
        {
            Vector2 playerPos = player.transform.position;
            int sectors = Mathf.Max(3, Config.sectorCount);
            float step = 360f / sectors;

            int[] counts = new int[sectors];
            int total = 0;
            foreach (Mob mob in owners.Keys)
            {
                if (mob == null) continue;
                Vector2 offset = (Vector2)mob.transform.position - playerPos;
                if (offset.sqrMagnitude < 0.0001f) continue;
                int sector = SectorOf(offset, step, sectors);
                counts[sector]++;
                total++;
            }

            float angle = -1f;
            bool fewMobs = total <= Config.fewMobsThreshold;
            if (fewMobs && groupAngles.Count == 0 && playerVelocity.sqrMagnitude > 0.01f)
            {
                // Almost no mobs: spawn ahead of the player, with a bit of spread
                float heading = Mathf.Atan2(playerVelocity.y, playerVelocity.x) * Mathf.Rad2Deg;
                float spread = Config.headingSpreadDegrees;
                angle = Mathf.Repeat(heading + UnityEngine.Random.Range(-spread, spread), 360f); // negative = "no direction" below
            }
            else
            {
                // Emptiest sector; ties are broken randomly. Sectors facing a wall are skipped.
                // Sides already taken by this group are skipped too, unless nothing else is left.
                var candidates = new List<int>();
                for (int pass = 0; pass < 2 && candidates.Count == 0; pass++)
                {
                    int best = int.MaxValue;
                    for (int s = 0; s < sectors; s++)
                    {
                        float center = (s + 0.5f) * step;
                        if (pass == 0 && IsTakenByGroup(center)) continue;
                        if (!IsInsideArena(playerPos + Direction(center) * OffscreenDistance(playerPos, Direction(center)))) continue;
                        if (counts[s] < best) { best = counts[s]; candidates.Clear(); }
                        if (counts[s] == best) candidates.Add(s);
                    }
                }

                if (candidates.Count > 0)
                {
                    int chosen = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                    angle = (chosen + UnityEngine.Random.value) * step;
                }
            }

            if (angle < 0f) angle = UnityEngine.Random.value * 360f; // everything blocked: any direction

            // Near a wall the clamped point can end up on screen: retry other directions a few times
            Vector2 point = playerPos;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector2 direction = Direction(angle);
                float distance = OffscreenDistance(playerPos, direction)
                               + UnityEngine.Random.Range(0f, Config.offscreenDepth);
                point = ClampToArena(playerPos + direction * distance);
                if (!IsVisible(point)) break;
                angle = UnityEngine.Random.value * 360f;
            }
            groupAngles.Add(angle);
            return point;
        }

        private bool IsTakenByGroup(float angle)
        {
            foreach (float used in groupAngles)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(used, angle)) < Config.groupSpacingDegrees) return true;
            }
            return false;
        }

        private Vector2 ClampToArena(Vector2 point)
        {
            Vector2 arenaCenter = transform.position;
            Vector2 half = floorData.arenaSize / 2f - Vector2.one * Config.edgeMargin;
            point.x = Mathf.Clamp(point.x, arenaCenter.x - half.x, arenaCenter.x + half.x);
            point.y = Mathf.Clamp(point.y, arenaCenter.y - half.y, arenaCenter.y + half.y);
            return point;
        }

        /// <summary>Half size of the visible area in world units (falls back to the old ring if no camera).</summary>
        private bool TryGetViewHalfSize(out Vector2 center, out Vector2 half)
        {
            Camera cam = Camera.main;
            if (cam == null || !cam.orthographic)
            {
                center = Vector2.zero;
                half = Vector2.zero;
                return false;
            }
            center = cam.transform.position;
            half = new Vector2(cam.orthographicSize * cam.aspect, cam.orthographicSize);
            return true;
        }

        /// <summary>Distance from the player along direction until the point is off screen (+ margin).</summary>
        private float OffscreenDistance(Vector2 playerPos, Vector2 direction)
        {
            if (!TryGetViewHalfSize(out Vector2 camCenter, out Vector2 half))
                return Config.maxSpawnDistance;

            half += Vector2.one * Config.offscreenMargin;
            Vector2 offset = playerPos - camCenter;
            float tx = Mathf.Abs(direction.x) > 0.0001f
                ? (half.x - Mathf.Sign(direction.x) * offset.x) / Mathf.Abs(direction.x) : float.MaxValue;
            float ty = Mathf.Abs(direction.y) > 0.0001f
                ? (half.y - Mathf.Sign(direction.y) * offset.y) / Mathf.Abs(direction.y) : float.MaxValue;
            return Mathf.Max(0f, Mathf.Min(tx, ty));
        }

        private bool IsVisible(Vector2 point)
        {
            if (!TryGetViewHalfSize(out Vector2 camCenter, out Vector2 half)) return false;
            Vector2 d = point - camCenter;
            return Mathf.Abs(d.x) < half.x && Mathf.Abs(d.y) < half.y;
        }

        private static Vector2 Direction(float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        }

        private static int SectorOf(Vector2 offset, float step, int sectors)
        {
            float angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
            if (angle < 0f) angle += 360f;
            return Mathf.Min(sectors - 1, (int)(angle / step));
        }

        private bool IsInsideArena(Vector2 point)
        {
            Vector2 center = transform.position;
            Vector2 half = floorData.arenaSize / 2f - Vector2.one * Config.edgeMargin;
            return Mathf.Abs(point.x - center.x) <= half.x && Mathf.Abs(point.y - center.y) <= half.y;
        }

        /// <summary>Smoothed player velocity, measured from position changes.</summary>
        private void TrackPlayerVelocity()
        {
            Vector2 pos = player.transform.position;
            if (Time.deltaTime > 0f)
            {
                Vector2 instant = (pos - lastPlayerPos) / Time.deltaTime;
                playerVelocity = Vector2.Lerp(playerVelocity, instant, 1f - Mathf.Exp(-8f * Time.deltaTime));
            }
            lastPlayerPos = pos;
        }
    }
}
