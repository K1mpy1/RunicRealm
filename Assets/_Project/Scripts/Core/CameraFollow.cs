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

        private Vector3 velocity; // internal state for SmoothDamp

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
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
        }

        private void SnapToTarget()
        {
            transform.position = new Vector3(target.position.x, target.position.y, transform.position.z);
            velocity = Vector3.zero;
        }
    }
}
