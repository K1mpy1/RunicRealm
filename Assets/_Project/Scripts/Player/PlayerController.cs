using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RunicRealm
{
    /// <summary>
    /// 2D top-down character movement via Rigidbody2D.
    /// Input is read from the Move action (new Input System); speed comes from CharacterStats.
    /// The character (CharacterData) is set in the scene or by the preparation screen via SetData.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health), typeof(CharacterStats))]
    public class PlayerController : MonoBehaviour
    {
        [Tooltip("Character data; replaced by the preparation screen's choice when the level starts from it")]
        [SerializeField] private CharacterData characterData;

        [Tooltip("Movement action: InputSystem_Actions → Player/Move")]
        [SerializeField] private InputActionReference moveAction;

        private Rigidbody2D body;
        private StatusEffects statuses;
        private CharacterStats stats;
        private Vector2 moveInput, lastDirection = Vector2.right, dashVelocity;
        private float dashLeft;
        private Collider2D ownCollider;
        private Health health;
        private readonly HashSet<Collider2D> passedMobs = new HashSet<Collider2D>(); // mobs walked through right now

        public CharacterData Data => characterData;
        public CharacterStats Stats => stats;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            statuses = GetComponent<StatusEffects>(); // optional: slows and stuns from mobs
            stats = GetComponent<CharacterStats>();
            ownCollider = GetComponent<Collider2D>();
            health = GetComponent<Health>();

            // Top-down: no gravity, and collisions must not rotate the character
            body.gravityScale = 0f;
            body.freezeRotation = true;

            ApplyData();
        }

        /// <summary>Puts another character on this floor (preparation screen). Call before the level starts.</summary>
        public void SetData(CharacterData data)
        {
            characterData = data;
            if (stats != null) ApplyData(); // otherwise Awake does it
        }

        private void ApplyData()
        {
            Floor floor = GetComponentInParent<Floor>();
            FloorTier tier = floor != null && floor.Data != null ? floor.Data.tier : FloorTier.Middle;
            stats.Initialize(characterData, tier);

            if (characterData == null) return;
            name = $"Player ({characterData.displayName})";
            Color bodyColor = characterData.sprite != null ? Color.white : characterData.color;
            if (TryGetComponent(out DamageFlash flash)) flash.SetBaseColor(bodyColor);
            else if (TryGetComponent(out SpriteRenderer sprite)) sprite.color = bodyColor;

            if (!TryGetComponent(out CharacterVisual visual)) visual = gameObject.AddComponent<CharacterVisual>();
            visual.Show(characterData);

            if (!TryGetComponent(out CharacterTalent talent)) talent = gameObject.AddComponent<CharacterTalent>();
            talent.Initialize(TalentRoster.Of(characterData));
        }

        /// <summary>A fast run in the direction of the movement (standing still: where the character went last). Slows do not weaken it, walls stop it.</summary>
        public void Dash(float distance, float seconds)
        {
            dashVelocity = lastDirection * (distance / seconds);
            dashLeft = seconds;
        }

        private void OnEnable()
        {
            if (moveAction != null) moveAction.action.Enable();
        }

        // The action is shared by all three characters, and an inactive floor disables its character,
        // so the action must not be turned off here (it would stop the active character too)
        private void OnDestroy()
        {
            if (moveAction != null) moveAction.action.Disable();
        }

        private void Update()
        {
            // Read input every frame; ClampMagnitude keeps diagonal movement from being faster
            moveInput = moveAction != null
                ? Vector2.ClampMagnitude(moveAction.action.ReadValue<Vector2>(), 1f)
                : Vector2.zero;
            if (moveInput.sqrMagnitude > 0.01f) lastDirection = moveInput.normalized;
        }

        private void FixedUpdate()
        {
            // Physics runs in FixedUpdate: set the velocity and let the engine handle wall collisions
            float speed = stats.Get(StatType.MoveSpeed);
            if (statuses != null) speed *= statuses.SpeedMultiplier; // 0 while stunned
            bool dashing = dashLeft > Time.fixedDeltaTime * 0.5f; // half a step: rounding must not add one more
            body.linearVelocity = dashing ? dashVelocity : moveInput * speed;
            if (dashing) dashLeft -= Time.fixedDeltaTime;

            UpdateGhost();
        }

        /// <summary>
        /// While protected after a floor transition or during a dash the character walks through mobs (walls and stones still stop it).
        /// Checked every physics step, because new mobs can appear during the protection.
        /// </summary>
        private void UpdateGhost()
        {
            if (health.IsProtected)
            {
                foreach (Mob mob in Mob.Active)
                {
                    if (mob.TryGetComponent(out Collider2D other) && passedMobs.Add(other))
                        Physics2D.IgnoreCollision(ownCollider, other, true);
                }
            }
            else if (passedMobs.Count > 0)
            {
                foreach (Collider2D other in passedMobs)
                {
                    if (other != null) Physics2D.IgnoreCollision(ownCollider, other, false); // null = the mob died
                }
                passedMobs.Clear();
            }
        }
    }
}
