using System;
using UnityEngine;

namespace RunicRealm
{
    /// <summary>How a mob behaves in a crowd (CrowdSteering, used by ChaseMovement and ZigzagMovement).</summary>
    [Serializable]
    public class CrowdSettings
    {
        [Tooltip("While far away the mob heads this far to its own side of the player instead of straight at them, so the crowd surrounds the player. 0 = straight")]
        [Min(0f)] public float encircleRadius = 7f;

        [Tooltip("Closer than this the mob goes straight at the player")]
        [Min(0f)] public float commitDistance = 3.5f;

        [Tooltip("The mob's side = the side it appeared on ± this many degrees")]
        [Range(0f, 180f)] public float slotJitterDegrees = 40f;

        [Tooltip("How fast the mob gives up a crowded side for a free one, degrees around the player per second (0 = keeps its side)")]
        [Min(0f)] public float spreadDegreesPerSecond = 60f;

        [Tooltip("The mob aims where a running player will be this many seconds later (cuts circles). 0 = at the current position")]
        [Min(0f)] public float leadSeconds = 0.45f;

        [Tooltip("1 = every mob uses a random part of the lead (0..100%), 0 = all use the full lead")]
        [Range(0f, 1f)] public float leadRandomness = 1f;

        [Tooltip("Free space the mob tries to keep to its neighbours, units")]
        [Min(0f)] public float separationGap = 0.7f;

        [Tooltip("How strongly it keeps that space (0 = ignores the neighbours)")]
        [Range(0f, 2f)] public float separationStrength = 0.9f;
    }

    /// <summary>Zigzag movement numbers (ZigzagMovement component).</summary>
    [Serializable]
    public class ZigzagSettings
    {
        [Tooltip("Max deviation from the straight line to the target, degrees (bigger = wider zigzag)")]
        [Range(0f, 80f)] public float angleDegrees = 30f;

        [Tooltip("Seconds of straight movement before the mob turns to the other side (short = small zigzags)")]
        [Min(0.05f)] public float legSeconds = 0.6f;

        [Tooltip("How fast the heading swings between the two sides, degrees per second")]
        [Min(1f)] public float turnSpeed = 600f;
    }

    /// <summary>Aimed dash numbers (DashMovement component): stand still, aim, fly through the target point.</summary>
    [Serializable]
    public class DashSettings
    {
        [Tooltip("Seconds from the start of one dash to the start of the next")]
        [Min(0.5f)] public float dashInterval = 4f;

        [Tooltip("Seconds of aiming before the dash (the aim line is visible)")]
        [Min(0.1f)] public float aimSeconds = 2f;

        [Tooltip("The aim point freezes this long before the dash, so the player can dodge. 0 = tracks until the very end")]
        [Min(0f)] public float aimLockSeconds = 0.35f;

        [Tooltip("Dash speed, units per second")]
        [Min(1f)] public float dashSpeed = 24f;

        [Tooltip("The mob flies this far past the aim point")]
        [Min(0f)] public float overshoot = 3f;

        [Tooltip("Aim line width, units")]
        [Min(0.01f)] public float aimLineWidth = 0.12f;

        [Tooltip("Aim line color")]
        public Color aimColor = new Color(1f, 0.3f, 0.3f, 0.7f);
    }

    /// <summary>Shooting numbers (ShooterAttack component).</summary>
    [Serializable]
    public class ShooterSettings
    {
        [Tooltip("Bullet prefab (has an EnemyProjectile)")]
        public EnemyProjectile projectilePrefab;

        [Tooltip("Seconds between shots")]
        [Min(0.1f)] public float fireInterval = 1.5f;

        [Tooltip("Bullet speed, units per second")]
        [Min(0.1f)] public float bulletSpeed = 9f;

        [Tooltip("Bullet damage at strength x1 (multiplied by the mob's strength)")]
        [Min(0f)] public float bulletDamage = 8f;

        [Tooltip("Seconds until a bullet disappears (range = speed × lifetime)")]
        [Min(0.1f)] public float bulletLifetime = 4f;

        [Tooltip("The mob only shoots when the target is closer than this (so bullets do not come from off screen)")]
        [Min(1f)] public float maxFireDistance = 15f;

        [Tooltip("Bullets per shot. Several bullets fan out evenly over spreadDegrees, centered on the player")]
        [Min(1)] public int bulletsPerShot = 1;

        [Tooltip("Fan width for several bullets, degrees (360 = a ring around the mob)")]
        [Range(0f, 360f)] public float spreadDegrees = 0f;

        [Tooltip("0 = aims at the current position. 1 = aims exactly where the player will be if they keep running the same way")]
        [Range(0f, 1f)] public float leadFactor = 0f;
    }

    public enum TrailType
    {
        Ice,       // slows, small damage over time
        Fire,      // damage over time that keeps burning after leaving the trail
        Lightning, // one instant hit + stun, once per whole trail
        Void,      // slows and reduces the player's damage
    }

    /// <summary>Numbers of the magic trail a mob leaves behind (TrailEmitter + TrailZone components).</summary>
    [Serializable]
    public class TrailSettings
    {
        public TrailType type = TrailType.Ice;

        [Tooltip("Trail piece prefab (has a TrailZone)")]
        public TrailZone zonePrefab;

        [Tooltip("Color of the trail pieces")]
        public Color color = new Color(0.5f, 0.8f, 1f, 0.45f);

        [Header("Shape")]
        [Tooltip("How long every trail piece lasts, seconds")]
        [Min(0.1f)] public float lifetime = 3f;

        [Tooltip("A piece is dropped every this many units of travel")]
        [Min(0.1f)] public float spacing = 0.9f;

        [Tooltip("Radius of one piece, units")]
        [Min(0.1f)] public float radius = 0.8f;

        [Header("Effect")]
        [Tooltip("Ice, Fire: damage per second at strength x1 (multiplied by the mob's strength)")]
        [Min(0f)] public float damagePerSecond = 4f;

        [Tooltip("Lightning: instant damage at strength x1 (multiplied by the mob's strength)")]
        [Min(0f)] public float instantDamage = 15f;

        [Tooltip("Lightning: stun length, seconds")]
        [Min(0f)] public float stunSeconds = 1f;

        [Tooltip("Ice, Void: movement speed multiplier while affected (0.5 = half speed)")]
        [Range(0.05f, 1f)] public float slowFactor = 0.5f;

        [Tooltip("Void: multiplier of the player's outgoing damage while affected (0.6 = -40%)")]
        [Range(0.05f, 1f)] public float damageMultiplier = 0.6f;

        [Tooltip("How long the effect lasts after the last contact with the trail, seconds " +
                 "(Fire burns this long after leaving, Void debuff lasts 3 s, Ice ~0.3 s)")]
        [Min(0.05f)] public float effectDuration = 0.3f;
    }

    /// <summary>
    /// Spell numbers (SpellCasterAttack + SpellZone): the mob marks circles at the player's position,
    /// and after a delay every circle deals damage once to whoever stands inside.
    /// </summary>
    [Serializable]
    public class SpellSettings
    {
        [Tooltip("Spell circle prefab (has a SpellZone)")]
        public SpellZone zonePrefab;

        [Tooltip("Seconds between casts")]
        [Min(0.2f)] public float castInterval = 3.5f;

        [Tooltip("Seconds from the warning circle appearing to the hit (time to step out)")]
        [Min(0.1f)] public float warningSeconds = 1.2f;

        [Tooltip("Radius of one circle, units")]
        [Min(0.2f)] public float radius = 2f;

        [Tooltip("Damage of one circle at strength x1 (multiplied by the mob's strength)")]
        [Min(0f)] public float damage = 20f;

        [Tooltip("Circles per cast: the first one on the player, the others scattered around")]
        [Min(1)] public int circlesPerCast = 1;

        [Tooltip("How far from the player the extra circles land, units")]
        [Min(0f)] public float scatter = 3f;

        [Tooltip("The extra circles land around the place the player will reach in this many seconds (0 = around the player)")]
        [Min(0f)] public float extraLeadSeconds = 0f;

        [Tooltip("The mob only casts when the target is closer than this")]
        [Min(1f)] public float maxCastDistance = 14f;

        [Tooltip("Warning circle color (the hit flashes brighter)")]
        public Color color = new Color(0.75f, 0.35f, 1f, 0.35f);
    }

    /// <summary>
    /// Flanker numbers (FlankMovement): keeps away from the crowd of mobs, runs around the player to the side
    /// opposite the crowd, then attacks. A miss or a break in the hits sends it flanking again.
    /// The flanking speed is MobData.moveSpeed.
    /// </summary>
    [Serializable]
    public class FlankSettings
    {
        [Header("Flanking")]
        [Tooltip("Distance from the player at which the mob circles around")]
        [Min(1f)] public float flankDistance = 7f;

        [Tooltip("Mobs within this distance of the player count as 'the crowd' the flanker goes around")]
        [Min(1f)] public float crowdRadius = 14f;

        [Tooltip("The flanker pushes away from mobs closer than this to itself")]
        [Min(0f)] public float avoidRadius = 3f;

        [Tooltip("The attack starts when the mob is within this many degrees of the flank point (around the player)")]
        [Range(5f, 90f)] public float arriveAngle = 25f;

        [Tooltip("Attack anyway after flanking this long, seconds")]
        [Min(0.5f)] public float maxFlankSeconds = 6f;

        [Header("Attack")]
        [Tooltip("Speed while attacking = moveSpeed × this")]
        [Min(0.1f)] public float attackSpeedMultiplier = 1.2f;

        [Tooltip("The attack is a straight line to where the player stood; it flies this far past that point, units")]
        [Min(0f)] public float attackOvershoot = 3f;

        [Tooltip("Safety limit: an attack longer than this is a miss (e.g. blocked by other mobs), seconds")]
        [Min(0.1f)] public float giveUpSeconds = 1.5f;

        [Tooltip("After one hit (or a miss) the mob backs off to flankDistance and deals no damage for this long, seconds")]
        [Min(0f)] public float retreatSeconds = 1.5f;

        [Tooltip("Sprite color multiplier while attacking, so the attack phase is visible")]
        public Color attackTint = new Color(1f, 0.55f, 0.55f);
    }

    /// <summary>
    /// A rune inside the mob (DeathRune + RuneShard): when the mob dies the rune flies out toward the player,
    /// lands a bit past where the player stood and explodes into a round zone with a trail effect
    /// (ice / fire / lightning / void — the same effects as the Flash trails).
    /// </summary>
    [Serializable]
    public class DeathRuneSettings
    {
        [Tooltip("The flying rune prefab (has a RuneShard)")]
        public RuneShard shardPrefab;

        [Tooltip("Flight time from the dead mob to the landing point, seconds")]
        [Min(0.1f)] public float flightSeconds = 1f;

        [Tooltip("The rune lands this far past the player's position (along the flight line)")]
        [Min(0f)] public float overshoot = 2f;

        [Tooltip("The zone left by the explosion: type, color, radius, how long it lasts and its effect. " +
                 "Zone prefab = the TrailZone prefab")]
        public TrailSettings zone = new TrailSettings { radius = 2.5f, lifetime = 3f };
    }

    /// <summary>
    /// Throwing runes at a living player (RuneThrower): every interval a rune flies to the spot the player is running
    /// to and leaves a long-lasting zone there, so running the same circle again leads into it.
    /// </summary>
    [Serializable]
    public class ThrowSettings
    {
        [Tooltip("Seconds between throws")]
        [Min(0.5f)] public float throwInterval = 5f;

        [Tooltip("The mob only throws when the target is closer than this")]
        [Min(1f)] public float maxDistance = 14f;

        [Tooltip("The rune lands where the running player will be this many seconds later (a standing player: right at them)")]
        [Min(0f)] public float leadSeconds = 1.4f;

        [Tooltip("The flying rune prefab (has a RuneShard)")]
        public RuneShard shardPrefab;

        [Tooltip("Flight time, seconds: the landing spot is marked meanwhile")]
        [Min(0.1f)] public float flightSeconds = 1f;

        [Tooltip("The zone it leaves: type, color, radius, how long it lasts and its effect. Zone prefab = the TrailZone prefab")]
        public TrailSettings zone = new TrailSettings { radius = 1.8f, lifetime = 7f };
    }

    /// <summary>Raising a short stone wall in front of a running player (WallCaster + StonePillar).</summary>
    [Serializable]
    public class WallSettings
    {
        [Tooltip("One stone of the wall (has a StonePillar)")]
        public StonePillar pillarPrefab;

        [Tooltip("Seconds between walls")]
        [Min(0.5f)] public float castInterval = 7f;

        [Tooltip("The mob only casts when the target is closer than this")]
        [Min(1f)] public float maxDistance = 16f;

        [Tooltip("Seconds from the mark on the ground to the solid stone (time to turn away)")]
        [Min(0.1f)] public float warningSeconds = 0.8f;

        [Tooltip("How long the wall stands, seconds")]
        [Min(0.1f)] public float lifetime = 4f;

        [Tooltip("The wall rises this far ahead of the place the player will reach during the warning, units")]
        [Min(0f)] public float distanceAhead = 2.5f;

        [Tooltip("Stones in the wall")]
        [Min(1)] public int pillars = 5;

        [Tooltip("Distance between neighbouring stones, units (smaller than the size = no gaps)")]
        [Min(0.1f)] public float spacing = 1.1f;

        [Tooltip("Diameter of one stone, units")]
        [Min(0.1f)] public float pillarSize = 1.2f;

        [Tooltip("How much the ends bend toward the player (0 = a straight wall)")]
        [Range(0f, 0.5f)] public float curve = 0.12f;

        public Color color = new Color(0.62f, 0.55f, 0.48f);
    }

    /// <summary>
    /// One attack phase of a boss (BossPhases component). An attack with an empty prefab is off in this phase.
    /// </summary>
    [Serializable]
    public class BossPhase
    {
        [Tooltip("The phase starts when the boss has this fraction of its HP left (the first phase: 1)")]
        [Range(0f, 1f)] public float startsAtHealth = 1f;

        [Tooltip("ChaseMovement speed = MobData.moveSpeed × this")]
        [Min(0f)] public float moveSpeedMultiplier = 1f;

        [Tooltip("Multiplied into the boss color, so the phase is visible")]
        public Color tint = Color.white;

        [Tooltip("ShooterAttack in this phase (empty projectile prefab = does not shoot)")]
        public ShooterSettings shooter = new ShooterSettings();

        [Tooltip("SpellCasterAttack in this phase (empty zone prefab = does not cast)")]
        public SpellSettings spell = new SpellSettings();
    }

    /// <summary>Splitting numbers (DeathSplit component): what the mob breaks into when it dies.</summary>
    [Serializable]
    public class SplitSettings
    {
        [Tooltip("Mob that appears from the dead one. Never put the same mob here: it would split forever")]
        public MobData piece;

        [Min(1)] public int count = 3;

        [Tooltip("How far from the dead mob the pieces appear, units")]
        [Min(0f)] public float scatter = 1f;
    }
}
