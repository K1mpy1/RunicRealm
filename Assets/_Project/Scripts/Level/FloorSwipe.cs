using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Swipe between floors: the old floor slides off the screen while the new one slides in after it.
    /// A picture of the old floor is taken first; it moves on its own canvas under the HUD, and the camera, already
    /// at the new floor, moves by the same distance, so the two views look like one strip.
    /// Added to the camera by FloorManager. Uses unscaled time: the game is paused during the preview.
    /// </summary>
    [RequireComponent(typeof(Camera), typeof(CameraFollow))]
    public class FloorSwipe : MonoBehaviour
    {
        private const float EdgeHeight = 6f;              // the line between the two floors, in pixels
        private const float LongestFrame = 1f / 30f;      // a slow frame must not swallow the animation

        private Camera view;
        private CameraFollow follow;
        private GameObject canvasObject;
        private RectTransform canvasRect;
        private RawImage picture;
        private Image edge;
        private RenderTexture texture;

        private int direction;
        private float duration, elapsed;

        private void Awake()
        {
            view = GetComponent<Camera>();
            follow = GetComponent<CameraFollow>();
            enabled = false; // Update is needed only during a swipe
        }

        private void OnDestroy()
        {
            ReleaseTexture();
            if (canvasObject != null) Destroy(canvasObject);
        }

        /// <summary>Moves the camera to the target with a swipe.</summary>
        /// <param name="toHigherFloor">True: the new floor comes from above, false: from below.</param>
        /// <param name="edgeColor">Color of the line between the floors.</param>
        public void Play(Transform target, bool toHigherFloor, float seconds, Color edgeColor)
        {
            follow.SetViewOffset(Vector3.zero); // a swipe that is still running ends here
            if (seconds <= 0f || !TakePicture())
            {
                follow.SetTarget(target, snap: true);
                Stop();
                return;
            }

            follow.SetTarget(target, snap: true);
            direction = toHigherFloor ? 1 : -1;
            duration = seconds;
            elapsed = 0f;

            // The line lies on the side of the picture where the new floor comes from
            RectTransform line = edge.rectTransform;
            line.anchorMin = new Vector2(0f, toHigherFloor ? 1f : 0f);
            line.anchorMax = new Vector2(1f, toHigherFloor ? 1f : 0f);
            line.sizeDelta = new Vector2(0f, EdgeHeight);
            line.anchoredPosition = Vector2.zero;
            edge.color = edgeColor;

            canvasObject.SetActive(true);
            enabled = true;
            Apply(0f);
        }

        private void Update()
        {
            elapsed += Mathf.Min(Time.unscaledDeltaTime, LongestFrame);
            if (elapsed >= duration)
            {
                Stop();
                return;
            }
            Apply(Mathf.SmoothStep(0f, 1f, elapsed / duration));
        }

        /// <param name="progress">0 = the old floor fills the screen, 1 = the new one.</param>
        private void Apply(float progress)
        {
            float worldHeight = view.orthographicSize * 2f;
            follow.SetViewOffset(new Vector3(0f, -direction * worldHeight * (1f - progress), 0f));
            picture.rectTransform.anchoredPosition = new Vector2(0f, -direction * canvasRect.rect.height * progress);
        }

        private void Stop()
        {
            follow.SetViewOffset(Vector3.zero);
            if (canvasObject != null) canvasObject.SetActive(false);
            ReleaseTexture();
            enabled = false;
        }

        /// <summary>Draws what the camera sees now into the picture. False = not supported, swipe is skipped.</summary>
        private bool TakePicture()
        {
            var request = new RenderPipeline.StandardRequest();
            if (!RenderPipeline.SupportsRenderRequest(view, request)) return false;

            ReleaseTexture();
            // A format without alpha: the picture must be solid whatever the sprites write there
            texture = RenderTexture.GetTemporary(view.pixelWidth, view.pixelHeight, 24, RenderTextureFormat.RGB111110Float);
            request.destination = texture;
            RenderPipeline.SubmitRenderRequest(view, request);

            if (canvasObject == null) BuildCanvas();
            picture.texture = texture;
            return true;
        }

        private void ReleaseTexture()
        {
            if (texture == null) return;
            if (picture != null) picture.texture = null;
            RenderTexture.ReleaseTemporary(texture);
            texture = null;
        }

        private void BuildCanvas()
        {
            canvasObject = new GameObject("Floor Swipe Canvas", typeof(RectTransform), typeof(Canvas));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -1; // above the world, under the HUD
            canvasRect = (RectTransform)canvasObject.transform;

            picture = UiKit.Stretch(UiKit.Group("Old Floor", canvasRect)).gameObject.AddComponent<RawImage>();
            picture.raycastTarget = false;
            edge = UiKit.Image("Edge", picture.transform, null, Color.white);
        }
    }
}
