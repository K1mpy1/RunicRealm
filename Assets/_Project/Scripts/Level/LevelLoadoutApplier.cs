using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Puts the characters chosen on the preparation screen onto the floors of the level scene.
    /// Runs before every other script (execution order −1000), so the characters already have their
    /// data when FloorManager hands out the starting runes. If the level scene was started directly
    /// (no preparation screen), the characters set in the scene stay.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class LevelLoadoutApplier : MonoBehaviour
    {
        [Tooltip("The level's floors (any order: each one is matched by its FloorData tier)")]
        [SerializeField] private Floor[] floors;

        private void Awake()
        {
            if (!LevelLoadout.IsSet)
            {
                Debug.Log("[LevelLoadoutApplier] No preparation screen choice: using the characters set in the scene");
                return;
            }

            foreach (Floor floor in floors)
            {
                if (floor == null || floor.Data == null || floor.Character == null) continue;

                int tier = (int)floor.Data.tier;
                CharacterData character = LevelLoadout.Characters[tier];
                if (character == null) continue;

                // Priority first: CharacterStats only fills it from the character's default when it is empty
                floor.Character.GetComponent<CharacterStats>().ArtifactPriority = LevelLoadout.Priorities[tier];
                floor.Character.SetData(character);
                Debug.Log($"[LevelLoadoutApplier] {floor.Data.displayName}: {character.displayName}, " +
                          $"artifact priority {StatNames.Of(LevelLoadout.Priorities[tier])}");
            }
        }
    }
}
