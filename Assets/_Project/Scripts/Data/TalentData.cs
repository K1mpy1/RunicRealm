using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// A talent: the skill a character uses with Space. It does everything whose numbers are not 0, so a new talent
    /// is only a new asset (add it to Resources/Talents). Created in the editor: Create → RunicRealm → Talent Data.
    /// </summary>
    [CreateAssetMenu(fileName = "TalentData", menuName = "RunicRealm/Talent Data")]
    public class TalentData : ScriptableObject
    {
        [Tooltip("Permanent id in the save file. Empty = the asset's file name; before renaming the file, write its old name here")]
        [SerializeField] private string saveId;

        /// <summary>How this talent is called in the save file.</summary>
        public string Id => string.IsNullOrEmpty(saveId) ? name : saveId;

        [Tooltip("Name shown in the UI")]
        public string displayName = "New Talent";

        [Tooltip("What it does, without numbers: they are added from the fields below")]
        [TextArea] public string description;

        /// <summary>Name in the language of the game (displayName is the text of the asset itself).</summary>
        public string Title => Loc.Title("Talent", this, displayName);
        public string Summary => Loc.Summary("Talent", this, description);

        public Color color = Color.white;

        [Tooltip("The sign: a few straight lines, each is x1, y1, x2, y2 (from −1 to 1)")]
        public Vector4[] symbol = new Vector4[0];

        [Header("Shop")]
        [Tooltip("Every character has it without buying")]
        public bool unlockedAtStart;

        [Tooltip("Price in the shop, shards")]
        [Min(0)] public int price = 200;

        [Header("Skill (0 = the part is off)")]
        [Tooltip("Seconds until it can be used again. Runs only while the character's floor is active; charms and stats do not change it")]
        [Min(0.1f)] public float cooldown = 10f;

        [Tooltip("Dash: how far, units")]
        [Min(0f)] public float dashDistance;

        [Tooltip("Dash: how long it takes, seconds")]
        [Min(0.02f)] public float dashSeconds = 0.18f;

        [Tooltip("Seconds without damage while walking through mobs")]
        [Min(0f)] public float ghostSeconds;

        [Tooltip("Seconds without damage; mobs still stand in the way")]
        [Min(0f)] public float hardenSeconds;

        [Tooltip("Restores this part of max HP: 0.2 = 20%")]
        [Range(0f, 1f)] public float healShare;

        [Tooltip("Mobs this close get the effects below, units")]
        [Min(0f)] public float radius;

        [Tooltip("Push, slow, stun and vulnerability work here; bosses and giants resist them (MobData.controlFactor). Damage effects do nothing")]
        public RuneEffects effects;
    }
}
