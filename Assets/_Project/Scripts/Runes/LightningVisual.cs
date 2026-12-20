using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Short-lived jagged line used to show a lightning strike: a white core, a wide colored glow and a side branch.
    /// Fades out and destroys itself after a moment. Needs a LineRenderer on the same object.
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

        private LineRenderer core, glow, branch;
        private Color color;
        private float timeLeft = 1f;

        public void Show(Vector2 from, Vector2 to, Color color)
        {
            this.color = color;
            core = GetComponent<LineRenderer>();
            core.sharedMaterial = VfxSprites.LineMaterial; // made in code, so the prefab does not depend on a material asset
            glow = CreateLine("Glow", 4f, core.sortingOrder - 1);
            branch = CreateLine("Branch", 0.5f, core.sortingOrder);

            var points = new Vector3[segments + 1];
            Jagged(points, from, to, jitter);
            Apply(core, points);
            Apply(glow, points);

            // The branch leaves the bolt somewhere in its lower half
            Vector2 start = points[Random.Range(segments / 2, segments)];
            var offset = new Vector2(Random.Range(0.8f, 1.8f) * (Random.value < 0.5f ? -1f : 1f), Random.Range(-1.4f, -0.5f));
            var side = new Vector3[4];
            Jagged(side, start, start + offset, jitter * 0.4f);
            Apply(branch, side);

            BattleFx fx = BattleFx.Get();
            fx.Hit(to, color, 8);
            fx.Ring(to, 0.9f, VfxSprites.WithAlpha(color, 0.8f), 0.25f);

            timeLeft = lifetime;
            Fade();
        }

        private LineRenderer CreateLine(string lineName, float widthFactor, int sortingOrder)
        {
            var go = new GameObject(lineName);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = VfxSprites.LineMaterial;
            line.startWidth = core.startWidth * widthFactor;
            line.endWidth = core.endWidth * widthFactor;
            line.numCapVertices = core.numCapVertices;
            line.numCornerVertices = 2;
            line.sortingOrder = sortingOrder;
            return line;
        }

        private static void Jagged(Vector3[] points, Vector2 from, Vector2 to, float jitter)
        {
            Vector2 direction = (to - from).normalized, sideways = new Vector2(-direction.y, direction.x);
            int last = points.Length - 1;
            for (int i = 0; i <= last; i++)
            {
                Vector2 point = Vector2.Lerp(from, to, i / (float)last);
                if (i > 0 && i < last) point += sideways * Random.Range(-jitter, jitter);
                points[i] = point;
            }
        }

        private static void Apply(LineRenderer line, Vector3[] points)
        {
            line.useWorldSpace = true;
            line.positionCount = points.Length;
            line.SetPositions(points);
        }

        private void Fade()
        {
            float life = Mathf.Clamp01(timeLeft / lifetime);
            SetColor(core, Color.Lerp(color, Color.white, 0.75f), life);
            SetColor(branch, Color.Lerp(color, Color.white, 0.5f), life);
            SetColor(glow, color, life * 0.3f);
        }

        private static void SetColor(LineRenderer line, Color color, float alpha) =>
            line.startColor = line.endColor = VfxSprites.WithAlpha(color, alpha);

        // Own timer instead of Destroy(go, delay): it stops when the floor is frozen
        private void Update()
        {
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f) Destroy(gameObject);
            else if (core != null) Fade();
        }
    }
}
