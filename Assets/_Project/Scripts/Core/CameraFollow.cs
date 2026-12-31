using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Camera smoothly follows a target (the character). Attach to Main Camera.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        [Tooltip("What to follow (the character)")]
        [SerializeField] private Transform target;

        [Tooltip("Catch-up time in seconds: lower = snappier camera, higher = softer")]
        [Min(0f)]
        [SerializeField] private float smoothTime = 0.15f;

        private const float ShakeFade = 1.6f; // units of strength lost per second

        private Vector3 velocity; // internal state for SmoothDamp
        private Vector3 shakeOffset, snapOffset;
        private Vector3 viewOffset;
        private float shake;

        /// <summary>The camera stops only at multiples of this, units (one big pixel, see ScreenLook); 0 = anywhere.</summary>
        public float PixelSize { get; set; }

        /// <summary>Shakes the camera; a weaker shake never replaces a stronger one.</summary>
        /// <param name="strength">Biggest offset in units.</param>
        public void Shake(float strength) => shake = Mathf.Max(shake, strength);

        /// <summary>Moves the view aside at once, without affecting the following (the swipe between floors).</summary>
        public void SetViewOffset(Vector3 offset)
        {
            transform.position += offset - viewOffset;
            viewOffset = offset;
        }

        /// <summary>Change the target (useful when switching floors).</summary>
        public void SetTarget(Transform newTarget, bool snap = false)
        {
            target = newTarget;
            if (snap && target != null) SnapToTarget();
        }

        private void Start()
        {
            if (target != null) SnapToTarget();
        }

        // LateUpdate runs after the character has already moved this frame
        private void LateUpdate()
        {
            if (target == null) return;

            // Keep the camera's Z, otherwise the 2D scene won't be visible
            Vector3 desired = new Vector3(target.position.x, target.position.y, transform.position.z);
            // The shake is added on top of the smooth position, so it never leaks into the following itself
            Vector3 smooth = Vector3.SmoothDamp(transform.position - shakeOffset - snapOffset - viewOffset, desired, ref velocity, smoothTime);
            shake = Mathf.MoveTowards(shake, 0f, ShakeFade * Time.deltaTime);
            shakeOffset = Time.timeScale > 0f ? (Vector3)(Random.insideUnitCircle * shake) : Vector3.zero;
            snapOffset = SnapOffset(smooth + shakeOffset + viewOffset);
            transform.position = smooth + shakeOffset + viewOffset + snapOffset;
        }

        private Vector3 SnapOffset(Vector3 position)
        {
            if (PixelSize <= 0f) return Vector3.zero;
            return new Vector3(Mathf.Round(position.x / PixelSize) * PixelSize - position.x,
                Mathf.Round(position.y / PixelSize) * PixelSize - position.y, 0f);
        }

        private void SnapToTarget()
        {
            transform.position = new Vector3(target.position.x, target.position.y, transform.position.z) + viewOffset;
            velocity = shakeOffset = snapOffset = Vector3.zero;
            shake = 0f;
        }
    }
}
