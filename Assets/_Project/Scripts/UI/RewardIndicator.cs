using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// Screen-edge arrows pointing at wave rewards, the mirror, artifacts and the altar that are off screen.
    /// One arrow per reward; an arrow hides when its reward is visible.
    /// Put it on the Canvas (the canvas rect is where the arrows are placed).
    /// </summary>
    public class RewardIndicator : MonoBehaviour
    {
        [Tooltip("Arrow image (pointing up). Copied once per reward; keep this one disabled")]
        [SerializeField] private Image arrowTemplate;

        [Tooltip("Distance from the screen edge to the arrow center, in canvas pixels")]
        [Min(0f)] [SerializeField] private float edgeMargin = 80f;

        [Tooltip("The same distance from the top edge: bigger, so the arrows do not cover the wave title")]
        [Min(0f)] [SerializeField] private float topMargin = 170f;

        [Tooltip("Arrow pulse speed (cosmetic)")]
        [SerializeField] private float pulseSpeed = 6f;

        [Tooltip("Arrow color for the mirror item (rune rewards use the template's color)")]
        [SerializeField] private Color mirrorColor = new Color(0.6f, 0.9f, 1f);

        private readonly List<Image> arrows = new List<Image>();
        private RectTransform canvasRect;

        private void Awake()
        {
            canvasRect = (RectTransform)transform;
            if (arrowTemplate != null) arrowTemplate.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            Camera cam = Camera.main;
            int used = 0;

            if (cam != null && arrowTemplate != null && Time.timeScale > 0f) // on pause and in the floor preview they would only confuse
            {
                IReadOnlyList<RuneReward> rewards = RuneReward.Active;
                for (int i = 0; i < rewards.Count; i++)
                {
                    if (TryPlaceArrow(GetArrow(used), cam, rewards[i].transform.position, arrowTemplate.color)) used++;
                }

                // The mirror item is shown the same way, with its own color
                IReadOnlyList<MirrorPickup> mirrors = MirrorPickup.Active;
                for (int i = 0; i < mirrors.Count; i++)
                {
                    if (TryPlaceArrow(GetArrow(used), cam, mirrors[i].transform.position, mirrorColor)) used++;
                }

                // Artifacts: the arrow has the color of the rarity
                IReadOnlyList<ArtifactPickup> artifacts = ArtifactPickup.Active;
                for (int i = 0; i < artifacts.Count; i++)
                {
                    if (TryPlaceArrow(GetArrow(used), cam, artifacts[i].transform.position, artifacts[i].Color)) used++;
                }

                IReadOnlyList<UltraAltar> altars = UltraAltar.Active;
                for (int i = 0; i < altars.Count; i++)
                {
                    if (TryPlaceArrow(GetArrow(used), cam, altars[i].transform.position, UltraAltar.Color)) used++;
                }
            }

            for (int i = used; i < arrows.Count; i++) arrows[i].gameObject.SetActive(false);
        }

        /// <summary>Positions the arrow on the screen edge toward the target. False = target is visible.</summary>
        private bool TryPlaceArrow(Image arrow, Camera cam, Vector3 worldPosition, Color color)
        {
            arrow.color = color;
            Vector3 viewport = cam.WorldToViewportPoint(worldPosition);
            bool visible = viewport.z > 0f && viewport.x > 0f && viewport.x < 1f && viewport.y > 0f && viewport.y < 1f;
            if (visible)
            {
                arrow.gameObject.SetActive(false);
                return false;
            }

            // Direction from the screen center to the target, in canvas units
            Vector2 size = canvasRect.rect.size;
            Vector2 direction = new Vector2((viewport.x - 0.5f) * size.x, (viewport.y - 0.5f) * size.y);
            if (viewport.z < 0f) direction = -direction; // behind the camera: mirrored
            if (direction.sqrMagnitude < 0.0001f) direction = Vector2.up;

            // Scale the direction so the arrow lands on the inner border of the screen
            Vector2 half = size / 2f - Vector2.one * edgeMargin;
            if (direction.y > 0f) half.y = size.y / 2f - topMargin;
            float scale = Mathf.Min(
                half.x / Mathf.Max(0.0001f, Mathf.Abs(direction.x)),
                half.y / Mathf.Max(0.0001f, Mathf.Abs(direction.y)));

            var rect = (RectTransform)arrow.transform;
            rect.anchoredPosition = direction * scale;
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
            rect.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(Time.unscaledTime * pulseSpeed));
            arrow.gameObject.SetActive(true);
            return true;
        }

        private Image GetArrow(int index)
        {
            while (arrows.Count <= index)
            {
                Image copy = Instantiate(arrowTemplate, transform);
                copy.name = "Reward Arrow";
                copy.transform.SetSiblingIndex(arrowTemplate.transform.GetSiblingIndex()); // under the pause and choice panels
                arrows.Add(copy);
            }
            return arrows[index];
        }
    }
}
