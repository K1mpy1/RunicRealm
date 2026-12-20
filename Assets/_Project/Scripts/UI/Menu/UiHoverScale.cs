using UnityEngine;
using UnityEngine.EventSystems;

namespace RunicRealm
{
    /// <summary>Grows the element a little while the mouse is over it. Uses unscaled time, so it works on pause.</summary>
    public class UiHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private float hoverScale = 1.04f;
        [SerializeField] private float speed = 14f;

        private float target = 1f;

        public void OnPointerEnter(PointerEventData eventData) => target = hoverScale;
        public void OnPointerExit(PointerEventData eventData) => target = 1f;

        private void OnDisable()
        {
            target = 1f;
            transform.localScale = Vector3.one;
        }

        private void Update() => transform.localScale =
            Vector3.one * Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
    }
}
