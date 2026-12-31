using System.Collections.Generic;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Mob data. One asset = one mob type; the prefab decides which behaviour components it has.
    /// Created in the editor: Create → RunicRealm → Mob Data.
    /// </summary>
    [CreateAssetMenu(fileName = "MobData", menuName = "RunicRealm/Mob Data")]
    public class MobData : ScriptableObject
    {
        [Tooltip("Name shown in the bestiary (and on the HP bar of a boss)")]
        public string displayName = "New Mob";

        [Tooltip("A sentence or two for the bestiary; numbers and abilities are listed there automatically")]
        [TextArea] public string description;

        /// <summary>Name in the language of the game (displayName is the text of the asset itself).</summary>
        public string Title => Loc.Title("Mob", this, displayName);
        public string Summary => Loc.Summary("Mob", this, description);

        [Tooltip("Prefab with a Mob component plus behaviour components (movement, attack)")]
        public Mob prefab;

        [Tooltip("Uniform scale of the prefab. Size scale used by the mob tables: tiny 0.5 · small 0.75 · medium 1 · large 1.4 · huge 1.9 · hefty 2.5 · giant 3.2")]
        [Min(0.05f)]
        public float size = 1f;

        [Tooltip("Sprite color. The wave tint is multiplied into it, so the mob keeps its hue (e.g. the trail type of a Flash)")]
        public Color color = Color.white;

        [Tooltip("Picture of the mob, facing right. Empty = a figure drawn in code. Its sides must be equal; size and rules are in Art/SPRITES.md")]
        public Sprite sprite;

        [Header("Survival")]
        [Min(1f)] public float maxHealth = 20f;
        /// <summary>healthGrowth of a mob nobody has tuned yet.</summary>
        public const float DefaultHealthGrowth = 0.7f;

        [Tooltip("How fast HP follows the wave strength: weak mobs 0.5 (always die in a few hits), ordinary 0.7, elites 0.9, bosses 1.1")]
        [Range(0f, 1.5f)] public float healthGrowth = DefaultHealthGrowth;

        [Range(0f, 1f)] public float dodgeChance = 0f;
        [Range(0f, 1f)] public float damageResistance = 0f;

        [Tooltip("How strongly slows, stuns, pushes and \"part of max HP\" damage of runes act on this mob: 1 = fully, 0.25 = a boss")]
        [Range(0f, 1f)] public float controlFactor = 1f;

        [Header("Movement")]
        [Tooltip("Units per second")]
        [Min(0f)] public float moveSpeed = 4f;

        [Tooltip("ChaseMovement: the mob stops coming closer than this and backs off (ranged mobs, mages). 0 = runs into the player")]
        [Min(0f)] public float keepDistance = 0f;

        [Tooltip("ChaseMovement, ZigzagMovement: how the mob surrounds the player instead of joining one clump behind them")]
        public CrowdSettings crowd = new CrowdSettings();

        [Header("Contact attack")]
        [Min(0f)] public float contactDamage = 10f;

        [Tooltip("Seconds between hits while touching the player")]
        [Min(0.05f)] public float contactInterval = 0.75f;

        [Tooltip("Attack ignores the player's dodge (High floor mobs)")]
        public bool ignoresDodge;

        [Tooltip("Attack ignores the player's damage resistance (High floor mobs)")]
        public bool ignoresResistance;

        [Header("Behaviour (used only if the prefab has the matching component)")]
        [Tooltip("ZigzagMovement")]
        public ZigzagSettings zigzag = new ZigzagSettings();

        [Tooltip("DashMovement")]
        public DashSettings dash = new DashSettings();

        [Tooltip("ShooterAttack")]
        public ShooterSettings shooter = new ShooterSettings();

        [Tooltip("TrailEmitter")]
        public TrailSettings trail = new TrailSettings();

        [Tooltip("SpellCasterAttack")]
        public SpellSettings spell = new SpellSettings();

        [Tooltip("FlankMovement")]
        public FlankSettings flank = new FlankSettings();

        [Tooltip("DeathRune")]
        public DeathRuneSettings deathRune = new DeathRuneSettings();

        [Tooltip("RuneThrower")]
        public ThrowSettings thrower = new ThrowSettings();

        [Tooltip("WallCaster")]
        public WallSettings wall = new WallSettings();

        [Tooltip("DeathSplit")]
        public SplitSettings split = new SplitSettings();

        [Tooltip("BossPhases: attack phases in order, they replace 'shooter' and 'spell' above. Empty = no phases")]
        public List<BossPhase> phases = new List<BossPhase>();

        [Header("Drop")]
        [Tooltip("Charm XP dropped on death")]
        [Min(0f)] public float charmXp = 1f;

        [Tooltip("The drop is charmXp × (mob strength ^ this). 1 = XP grows as fast as the mob's strength, 0 = fixed XP")]
        [Min(0f)] public float xpStrengthExponent = 1f;

        [Tooltip("Pickup object that carries the XP")]
        public XpOrb xpOrbPrefab;
    }
}
