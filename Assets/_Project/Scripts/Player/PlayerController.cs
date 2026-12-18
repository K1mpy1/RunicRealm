using UnityEngine;
using UnityEngine.InputSystem;

namespace RunicRealm
{
    /// <summary>
    /// 2D top-down character movement via Rigidbody2D.
    /// Input is read from the Move action (new Input System); speed comes from CharacterData.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public class PlayerController : MonoBehaviour
    {
        [Tooltip("Character data (movement speed is taken from here)")]
        [SerializeField] private CharacterData characterData;

        [Tooltip("Movement action: InputSystem_Actions → Player/Move")]
        [SerializeField] private InputActionReference moveAction;

        private Rigidbody2D body;
        private Vector2 moveInput;

        public CharacterData Data => characterData;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();

            // Top-down: no gravity, and collisions must not rotate the character
            body.gravityScale = 0f;
            body.freezeRotation = true;

            // Survival stats come from the character data
            if (characterData != null)
            {
                GetComponent<Health>().Initialize(
                    characterData.maxHealth, characterData.dodgeChance, characterData.damageResistance);
            }
        }

        private void OnEnable()
        {
            if (moveAction != null) moveAction.action.Enable();
        }

        private void OnDisable()
        {
            if (moveAction != null) moveAction.action.Disable();
        }

        private void Update()
        {
            // Read input every frame; ClampMagnitude keeps diagonal movement from being faster
            moveInput = moveAction != null
                ? Vector2.ClampMagnitude(moveAction.action.ReadValue<Vector2>(), 1f)
                : Vector2.zero;
        }

        private void FixedUpdate()
        {
            // Physics runs in FixedUpdate: set the velocity and let the engine handle wall collisions
            float speed = characterData != null ? characterData.moveSpeed : 0f;
            body.linearVelocity = moveInput * speed;
        }
    }
}
