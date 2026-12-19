using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Short-lived jagged line used to show a lightning strike. Draws itself between two points
    /// and destroys itself after a moment. Needs a LineRenderer on the same object.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class LightningVisual : MonoBehaviour
    {
        [Tooltip("How long the bolt stays visible, seconds")]
        [Min(0.02f)] [SerializeField] private float lifetime = 0.15f;

        [Tooltip("Number of line segments")]
        [Min(2)] [SerializeField] private int segments = 8;

        [Tooltip("How far the middle points deviate sideways, in units")]
        [Min(0f)] [SerializeField] private float jitter = 0.5f;

        private float timeLeft = 1f;

        public void Show(Vector2 from, Vector2 to)
        {
            var line = GetComponent<LineRenderer>();
            line.useWorldSpace = true;

            // A material made in code, so the prefab does not depend on a material asset
            if (line.sharedMaterial == null) line.material = new Material(Shader.Find("Sprites/Default"));

            Vector2 direction = (to - from).normalized;
            Vector2 sideways = new Vector2(-direction.y, direction.x);

            line.positionCount = segments + 1;
            for (int i = 0; i <= segments; i++)
            {
                Vector2 point = Vector2.Lerp(from, to, i / (float)segments);
                if (i > 0 && i < segments) point += sideways * Random.Range(-jitter, jitter);
                line.SetPosition(i, new Vector3(point.x, point.y, 0f));
            }

            timeLeft = lifetime;
        }

        // Own timer instead of Destroy(go, delay): it stops when the floor is frozen
        private void Update()
        {
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f) Destroy(gameObject);
        }
    }
}
