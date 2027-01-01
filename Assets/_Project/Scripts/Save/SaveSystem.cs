using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Reads and writes the save file (save.json in Application.persistentDataPath). Loaded on first use,
    /// written after every change. The previous version is kept as save.json.bak and used if the main file is broken.
    /// </summary>
    public static class SaveSystem
    {
        private static SaveData data;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");
        private static string BackupPath => FilePath + ".bak";

        private static SaveData Data => data ??= Load();

        // Statics survive Play mode restarts when domain reload is off: read the file again every time
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => data = null;

        // ---------- Shards and the shop ----------

        public static int Shards => Data.shards;

        /// <summary>Written at once, so shards earned in a battle survive a defeat, leaving the level or a crash.</summary>
        public static void AddShards(int amount)
        {
            if (amount <= 0) return;
            Data.shards += amount;
            Save();
        }

        /// <summary>Takes the price and unlocks the character. False = not enough shards or already unlocked, nothing changes.</summary>
        public static bool TryBuy(CharacterData character, int price) =>
            character != null && TryBuy(Data.unlockedCharacters, character.Id, price);

        public static bool TryBuy(TalentData talent, int price) =>
            talent != null && TryBuy(Data.unlockedTalents, talent.Id, price);

        private static bool TryBuy(List<string> unlocked, string id, int price)
        {
            if (unlocked.Contains(id) || price < 0 || Data.shards < price) return false;
            Data.shards -= price;
            unlocked.Add(id);
            Save();
            return true;
        }

        // ---------- Talents ----------

        public static bool IsUnlocked(TalentData talent) => talent != null && Data.unlockedTalents.Contains(talent.Id);

        /// <summary>Id of the talent chosen for this character, empty if none was chosen (TalentRoster.Of finds the talent itself).</summary>
        public static string TalentOf(CharacterData character) => Find(character)?.talent ?? "";

        public static void ChooseTalent(CharacterData character, TalentData talent)
        {
            if (character == null || talent == null || TalentOf(character) == talent.Id) return;
            FindOrAdd(character).talent = talent.Id;
            Save();
        }

        // ---------- Characters ----------

        public static bool IsUnlocked(CharacterData character) =>
            character != null && Data.unlockedCharacters.Contains(character.Id);

        /// <summary>Remembers the characters as unlocked; writes the file only if something is new.</summary>
        public static void Unlock(IEnumerable<CharacterData> characters)
        {
            bool changed = false;
            foreach (CharacterData character in characters)
            {
                if (character == null || IsUnlocked(character)) continue;
                Data.unlockedCharacters.Add(character.Id);
                changed = true;
            }
            if (changed) Save();
        }

        /// <summary>Artifact type chosen for this character in the lobby or on the preparation screen.</summary>
        public static ArtifactType PriorityOf(CharacterData character) =>
            Enum.TryParse(Find(character)?.artifactPriority, out ArtifactType type) ? type : character.defaultArtifactPriority;

        public static void ChoosePriority(CharacterData character, ArtifactType type)
        {
            if (character == null || PriorityOf(character) == type) return;
            FindOrAdd(character).artifactPriority = type.ToString();
            Save();
        }

        /// <summary>Permanent bonuses this character got from melted artifacts.</summary>
        public static List<StatModifier> MeltedStats(CharacterData character)
        {
            var result = new List<StatModifier>();
            CharacterSave saved = Find(character);
            if (saved == null) return result;

            foreach (SavedStat entry in saved.meltedStats)
            {
                if (Enum.TryParse(entry.stat, out StatType stat) && Enum.TryParse(entry.kind, out StatModifierKind kind))
                    result.Add(new StatModifier(stat, kind, entry.value));
                else
                    Debug.LogWarning($"[SaveSystem] Unknown stat in the save: {entry.stat} / {entry.kind}");
            }
            return result;
        }

        public static bool HasCompleted(CharacterData character, string levelId)
        {
            CharacterSave saved = Find(character);
            return saved != null && saved.completedLevels.Contains(levelId);
        }

        /// <summary>Has the player won this level at least once, with any characters (then the next level is open)?</summary>
        public static bool IsLevelCompleted(string levelId) => Data.characters.Exists(c => c.completedLevels.Contains(levelId));

        /// <summary>Adds melted stats and marks the level as completed by this character. Call Save() afterwards.</summary>
        public static void AddLevelResult(CharacterData character, string levelId, IEnumerable<StatModifier> melted)
        {
            CharacterSave saved = FindOrAdd(character);
            foreach (StatModifier bonus in melted)
            {
                string stat = bonus.stat.ToString(), kind = bonus.kind.ToString();
                SavedStat entry = saved.meltedStats.Find(s => s.stat == stat && s.kind == kind);
                if (entry == null) saved.meltedStats.Add(entry = new SavedStat { stat = stat, kind = kind });
                entry.value += bonus.value;
            }
            if (!saved.completedLevels.Contains(levelId)) saved.completedLevels.Add(levelId);
        }

        private static CharacterSave Find(CharacterData character) =>
            character == null ? null : Data.characters.Find(c => c.id == character.Id);

        private static CharacterSave FindOrAdd(CharacterData character)
        {
            CharacterSave saved = Find(character);
            if (saved == null) Data.characters.Add(saved = new CharacterSave { id = character.Id });
            return saved;
        }

        // ---------- Ultra runes ----------

        /// <summary>Has the player created this ultra rune at least once (then its recipe is shown)?</summary>
        public static bool IsDiscovered(UltraRuneData ultra) => ultra != null && Data.discoveredUltraRunes.Contains(ultra.Id);

        /// <summary>Opens the recipe for good; writes the file only the first time.</summary>
        public static void Discover(UltraRuneData ultra)
        {
            if (ultra == null || IsDiscovered(ultra)) return;
            Data.discoveredUltraRunes.Add(ultra.Id);
            Save();
        }

        // ---------- File ----------

        /// <summary>Writes to a temporary file first, so a crash in the middle cannot ruin the existing save.</summary>
        public static void Save()
        {
            try
            {
                string temp = FilePath + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(Data, true));
                if (File.Exists(FilePath)) File.Replace(temp, FilePath, BackupPath);
                else File.Move(temp, FilePath);
                Debug.Log($"[SaveSystem] Saved: {FilePath}");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"[SaveSystem] Could not write {FilePath}: {e.Message}");
            }
        }

        /// <summary>Deletes all progress (debug menu).</summary>
        public static void DeleteAll()
        {
            File.Delete(FilePath);
            File.Delete(BackupPath);
            data = null;
        }

        private static SaveData Load()
        {
            if (TryRead(FilePath, out SaveData main)) return main;

            // Keep the unreadable file: the next Save would otherwise overwrite it
            if (File.Exists(FilePath)) TryMoveAside();

            if (TryRead(BackupPath, out SaveData backup))
            {
                Debug.LogWarning("[SaveSystem] The save was missing or broken, the previous version was loaded");
                return backup;
            }
            return new SaveData();
        }

        private static bool TryRead(string path, out SaveData result)
        {
            result = null;
            if (!File.Exists(path)) return false;
            try
            {
                result = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] Could not read {path}: {e.Message}");
            }
            return result != null;
        }

        private static void TryMoveAside()
        {
            try
            {
                string broken = FilePath + ".broken";
                File.Delete(broken);
                File.Move(FilePath, broken);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] Could not set the broken save aside: {e.Message}");
            }
        }
    }
}
