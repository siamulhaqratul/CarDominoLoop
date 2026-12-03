using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CarDominoLoop.Editor
{
    public static class CarEyeSpritePainter
    {
        // =========================== CONSTANTS ===========================

        private const float LEFT_EYE_X = 64f;
        private const float RIGHT_EYE_X = 192f;
        private const float EYE_Y = 64f;
        private const float SCLERA_RX = 44f;
        private const float SCLERA_RY = 50f;
        private const float OUTLINE = 6f;
        private const float PUPIL_RX = 21f;
        private const float PUPIL_RY = 26f;
        private const float LOOK_OFFSET = 13f;

        private static readonly Color Ink = new Color(0.094f, 0.106f, 0.18f, 1f);
        private static readonly Color Sclera = Color.white;
        private static readonly Color Clear = new Color(1f, 1f, 1f, 0f);

        // ========================= STATIC METHODS ========================

        public static IEnumerable<KeyValuePair<string, Func<float, float, Color>>> GetFrames()
        {
            yield return Frame("Open", (dx, dy, side) => OpenEye(dx, dy, 0f, SCLERA_RX, SCLERA_RY, PUPIL_RX, PUPIL_RY));
            yield return Frame("Half", (dx, dy, side) => LiddedEye(dx, dy, 4f));
            yield return Frame("Closed", (dx, dy, side) => Arc(dx, dy, new Vector2(0f, 26f), 40f, 7f, p => p.y < 14f && Mathf.Abs(p.x) < 38f));
            yield return Frame("LookLeft", (dx, dy, side) => OpenEye(dx, dy, -LOOK_OFFSET, SCLERA_RX, SCLERA_RY, PUPIL_RX, PUPIL_RY));
            yield return Frame("LookRight", (dx, dy, side) => OpenEye(dx, dy, LOOK_OFFSET, SCLERA_RX, SCLERA_RY, PUPIL_RX, PUPIL_RY));
            yield return Frame("Happy", (dx, dy, side) => Arc(dx, dy, new Vector2(0f, -22f), 38f, 8.5f, p => p.y > -10f));
            yield return Frame("Surprised", (dx, dy, side) => OpenEye(dx, dy, 0f, SCLERA_RX + 5f, SCLERA_RY + 6f, 12f, 13f));
            yield return Frame("DizzyA", (dx, dy, side) => DizzyEye(dx, dy, side * 0f));
            yield return Frame("DizzyB", (dx, dy, side) => DizzyEye(dx, dy, side * 2.094f));
            yield return Frame("DizzyC", (dx, dy, side) => DizzyEye(dx, dy, side * 4.189f));
        }

        public static void WritePng(string assetPath, int width, int height, Func<float, float, Color> painter)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = painter(x + 0.5f, y + 0.5f);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(assetPath, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        // ========================= PRIVATE METHODS =======================

        private static KeyValuePair<string, Func<float, float, Color>> Frame(string frameName, Func<float, float, float, Color> eye)
        {
            Func<float, float, Color> painter = (x, y) =>
            {
                bool left = x < (LEFT_EYE_X + RIGHT_EYE_X) * 0.5f;
                float cx = left ? LEFT_EYE_X : RIGHT_EYE_X;
                return eye(x - cx, y - EYE_Y, left ? -1f : 1f);
            };
            return new KeyValuePair<string, Func<float, float, Color>>(frameName, painter);
        }

        private static Color OpenEye(float dx, float dy, float pupilOffsetX, float rx, float ry, float prx, float pry)
        {
            Vector2 p = new Vector2(dx, dy);
            Color color = Over(Clear, Ink, Coverage(EllipseDistance(p, rx + OUTLINE * 0.5f, ry + OUTLINE * 0.5f)));
            float inner = EllipseDistance(p, rx - OUTLINE * 0.5f, ry - OUTLINE * 0.5f);
            color = Over(color, Sclera, Coverage(inner));

            Vector2 pupilCenter = new Vector2(pupilOffsetX, -3f);
            float pupil = Mathf.Max(EllipseDistance(p - pupilCenter, prx, pry), inner);
            color = Over(color, Ink, Coverage(pupil));

            Vector2 catchCenter = pupilCenter + new Vector2(-prx * 0.36f, pry * 0.38f);
            float catchlight = (p - catchCenter).magnitude - Mathf.Max(4f, prx * 0.32f);
            color = Over(color, Sclera, Coverage(catchlight));
            return color;
        }

        private static Color LiddedEye(float dx, float dy, float lidY)
        {
            Color color = OpenEye(dx, dy, 0f, SCLERA_RX, SCLERA_RY, PUPIL_RX, PUPIL_RY);
            Vector2 p = new Vector2(dx, dy);
            float outer = EllipseDistance(p, SCLERA_RX + OUTLINE * 0.5f, SCLERA_RY + OUTLINE * 0.5f);

            float aboveLid = Mathf.Clamp01(dy - lidY - OUTLINE * 0.5f + 0.5f);
            color.a *= 1f - aboveLid;

            float lidLine = Mathf.Max(Mathf.Abs(dy - lidY) - OUTLINE * 0.5f, outer);
            return Over(color, Ink, Coverage(lidLine));
        }

        private static Color Arc(float dx, float dy, Vector2 center, float radius, float thickness, Func<Vector2, bool> mask)
        {
            Vector2 p = new Vector2(dx, dy);
            if (!mask(p))
            {
                return Clear;
            }

            float distance = Mathf.Abs((p - center).magnitude - radius) - thickness * 0.5f;
            return Over(Clear, Ink, Coverage(distance));
        }

        private static Color DizzyEye(float dx, float dy, float rotation)
        {
            Vector2 p = new Vector2(dx, dy);
            Color color = Over(Clear, Ink, Coverage(EllipseDistance(p, SCLERA_RX + OUTLINE * 0.5f, SCLERA_RY + OUTLINE * 0.5f)));
            float inner = EllipseDistance(p, SCLERA_RX - OUTLINE * 0.5f, SCLERA_RY - OUTLINE * 0.5f);
            color = Over(color, Sclera, Coverage(inner));

            float r = p.magnitude;
            float theta = Mathf.Atan2(p.y, p.x) + rotation;
            if (theta < 0f) theta += Mathf.PI * 2f;
            const float turns = 2.4f;
            float spacing = (SCLERA_RX - 10f) / turns;
            float best = float.MaxValue;
            for (int k = 0; k < 4; k++)
            {
                float spiralR = spacing * (theta / (Mathf.PI * 2f) + k);
                if (spiralR > SCLERA_RX - 8f) break;
                best = Mathf.Min(best, Mathf.Abs(r - spiralR));
            }

            float spiral = Mathf.Max(best - 3f, inner);
            return Over(color, Ink, Coverage(spiral));
        }

        private static float EllipseDistance(Vector2 p, float rx, float ry)
        {
            float k = new Vector2(p.x / rx, p.y / ry).magnitude;
            return (k - 1f) * Mathf.Min(rx, ry);
        }

        private static float Coverage(float signedDistance)
        {
            return Mathf.Clamp01(0.5f - signedDistance);
        }

        private static Color Over(Color under, Color over, float coverage)
        {
            float alpha = over.a * coverage;
            float outA = alpha + under.a * (1f - alpha);
            if (outA <= 0f)
            {
                return Clear;
            }

            Color rgb = (over * alpha + under * under.a * (1f - alpha)) / outA;
            rgb.a = outA;
            return rgb;
        }
    }
}
