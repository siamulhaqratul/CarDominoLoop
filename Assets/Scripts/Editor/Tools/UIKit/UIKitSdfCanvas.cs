using System;
using UnityEngine;

namespace CarDominoLoop.Editor
{
    public class UIKitSdfCanvas
    {
        // =========================== CONSTANTS ===========================

        private const float DEFAULT_EDGE_WIDTH = 1f;
        private const float PIXEL_CENTER = 0.5f;

        // ========================= READONLY FIELDS ======================

        private readonly int _width;
        private readonly int _height;
        private readonly Color[] _pixels;

        // ========================= INITIALIZE METHODS ========================

        public UIKitSdfCanvas(int width, int height)
        {
            _width = width;
            _height = height;
            _pixels = new Color[width * height];
            for (int i = 0; i < _pixels.Length; i++)
            {
                _pixels[i] = Color.clear;
            }
        }

        // ========================= PUBLIC METHODS ========================

        public void Fill(Func<Vector2, float> sdf, Color color)
        {
            Paint(sdf, color, distance => Mathf.Clamp01(PIXEL_CENTER - distance / DEFAULT_EDGE_WIDTH));
        }

        public void FillSoft(Func<Vector2, float> sdf, Color color, float blurRadius)
        {
            float blur = Mathf.Max(DEFAULT_EDGE_WIDTH, blurRadius);
            Paint(sdf, color, distance => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-blur, blur, distance)));
        }

        public byte[] EncodeToPng()
        {
            Texture2D texture = new Texture2D(_width, _height, TextureFormat.RGBA32, false);
            texture.SetPixels(_pixels);
            texture.Apply();
            byte[] png = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);
            return png;
        }

        // ========================= PRIVATE METHODS =======================

        private void Paint(Func<Vector2, float> sdf, Color color, Func<float, float> coverageOf)
        {
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    float coverage = coverageOf(sdf(new Vector2(x + PIXEL_CENTER, y + PIXEL_CENTER)));
                    if (coverage <= 0f)
                    {
                        continue;
                    }

                    int index = y * _width + x;
                    _pixels[index] = BlendOver(_pixels[index], color, coverage);
                }
            }
        }

        private static Color BlendOver(Color destination, Color source, float coverage)
        {
            float sourceAlpha = source.a * coverage;
            float outAlpha = sourceAlpha + destination.a * (1f - sourceAlpha);
            if (outAlpha <= 0f)
            {
                return Color.clear;
            }

            Color blended = (source * sourceAlpha + destination * destination.a * (1f - sourceAlpha)) / outAlpha;
            blended.a = outAlpha;
            return blended;
        }
    }
}
