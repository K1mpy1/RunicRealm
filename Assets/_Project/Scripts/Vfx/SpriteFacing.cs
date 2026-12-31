using UnityEngine;

namespace RunicRealm
{
    /// <summary>
    /// Turns a drawn picture (it faces right) to the side its owner moves to.
    /// Added only to mobs and characters that have their own picture.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFacing : MonoBehaviour
    {
        private const float MinSpeed = 0.4f; // units per second; slower moves do not turn the picture

        private SpriteRenderer sprite;
        private float lastX;

        private void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            lastX = transform.position.x;
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f) return; // paused
            float speed = (transform.position.x - lastX) / Time.deltaTime;
            lastX = transform.position.x;
            if (Mathf.Abs(speed) > MinSpeed) sprite.flipX = speed < 0f;
        }
    }
}
