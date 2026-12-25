using UnityEngine;

namespace Gratta.WristMenus
{
    /// <summary>Small white sprites made once at run time: a rounded card and a soft shadow.
    /// They are drawn with an Image's color, so one texture serves every panel and color.</summary>
    internal static class UiSprites
    {
        static Sprite rounded, shadow;

        public static Sprite Rounded
        {
            get
            {
                if (rounded == null)
                    rounded = MakeRounded();
                return rounded;
            }
        }

        public static Sprite Shadow
        {
            get
            {
                if (shadow == null)
                    shadow = MakeShadow();
                return shadow;
            }
        }

        static Sprite MakeRounded()
        {
            const int size = 64;
            const float radius = 18f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f - size / 2f;
                    float py = y + 0.5f - size / 2f;
                    float qx = Mathf.Abs(px) - (size / 2f - radius);
                    float qy = Mathf.Abs(py) - (size / 2f - radius);
                    float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
                    float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
                    float distance = outside + inside - radius;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - distance) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            return Make("WristMenus rounded", 64, pixels, new Vector4(20f, 20f, 20f, 20f));
        }

        static Sprite MakeShadow()
        {
            const int size = 96;
            const float blur = 16f;
            const float half = 28f;   // the solid card inside the 96 px texture
            const float radius = 16f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f - size / 2f;
                    float py = y + 0.5f - size / 2f;
                    float qx = Mathf.Abs(px) - (half - radius);
                    float qy = Mathf.Abs(py) - (half - radius);
                    float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
                    float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
                    float distance = outside + inside - radius;
                    float t = Mathf.Clamp01(1f - distance / blur);
                    float a = t * t * (3f - 2f * t);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            return Make("WristMenus shadow", 96, pixels, new Vector4(36f, 36f, 36f, 36f));
        }

        static Sprite Make(string name, int size, Color32[] pixels, Vector4 border)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = name;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, border);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
