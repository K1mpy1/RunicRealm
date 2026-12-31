using System;
using System.Collections.Generic;

namespace RunicRealm
{
    /// <summary>
    /// Everything kept between levels and game launches, exactly as written to the JSON file.
    /// Characters are stored by CharacterData.Id and stats by name, so reordering enums or lists is safe.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public List<string> unlockedCharacters = new List<string>();
        public List<CharacterSave> characters = new List<CharacterSave>();

        /// <summary>UltraRuneData.Id of every ultra rune created at least once: their recipes are open in the bestiary.</summary>
        public List<string> discoveredUltraRunes = new List<string>();
    }

    /// <summary>Progress of one character.</summary>
    [Serializable]
    public class CharacterSave
    {
        public string id;
        public List<string> completedLevels = new List<string>();
        public List<SavedStat> meltedStats = new List<SavedStat>();
    }

    /// <summary>One permanent bonus; the same stat and kind is stored once, summed.</summary>
    [Serializable]
    public class SavedStat
    {
        public string stat;
        public string kind;
        public float value;
    }
}
