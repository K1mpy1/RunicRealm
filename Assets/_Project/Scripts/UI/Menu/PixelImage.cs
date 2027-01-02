using UnityEngine;
using UnityEngine.UI;

namespace RunicRealm
{
    /// <summary>
    /// The UI image of the game. A shape drawn in code is drawn again for the real size of the image, so its pixels are
    /// as big on a large portrait as on a small badge: two canvas units. Pictures made by hand are shown as they are.
    /// </summary>
    public class PixelImage : Image
    {
        /// <summary>Size of one pixel of the UI, canvas units. On a 1080p screen it equals one pixel of the battle.</summary>
        public const float PixelUnits = 2f;

        // Width of the shape in pixels, 0 = not a pixel shape
        private int Pixels
        {
            get
            {
                Sprite shown = overrideSprite;
                if (shown == null) return 0;
                Rect rect = rectTransform.rect;
                return SpriteFactory.PixelsFor(shown, Mathf.Min(rect.width, rect.height) / PixelUnits);
            }
        }

        public override Texture mainTexture
        {
            get
            {
                int pixels = Pixels;
                return pixels > 0 ? SpriteFactory.AtSize(overrideSprite, pixels).texture : base.mainTexture;
            }
        }

        // The shape takes a whole number of pixels in the middle of the image: stretched to an odd size, some of them would be wider
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            int pixels = type == Type.Simple ? Pixels : 0;
            if (pixels == 0)
            {
                base.OnPopulateMesh(mesh);
                return;
            }

            Vector2 center = rectTransform.rect.center;
            float half = pixels * PixelUnits / 2f;
            mesh.Clear();
            mesh.AddVert(new Vector3(center.x - half, center.y - half), color, new Vector2(0f, 0f));
            mesh.AddVert(new Vector3(center.x - half, center.y + half), color, new Vector2(0f, 1f));
            mesh.AddVert(new Vector3(center.x + half, center.y + half), color, new Vector2(1f, 1f));
            mesh.AddVert(new Vector3(center.x + half, center.y - half), color, new Vector2(1f, 0f));
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            SetMaterialDirty();
        }
    }
}
