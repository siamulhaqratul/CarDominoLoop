using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CarDominoLoop.Editor
{
    public static class CarDominoAssetGenerator
    {
        // =========================== CONSTANTS ===========================

        private const int ICON_SIZE = 128;
        private const string ICONS_DIR = "Assets/Resources/Icons";
        private const string AUDIO_DIR = "Assets/Resources/Audio";

        // ========================= STATIC METHODS ========================

        [MenuItem("RTTools/Car Domino Loop/Generate v2 Icons and Powerup Audio", false, 14)]
        public static void GenerateAllV2Assets()
        {
            Directory.CreateDirectory(ICONS_DIR);
            Directory.CreateDirectory(AUDIO_DIR);

            GeneratePowerupAudioWav($"{AUDIO_DIR}/sfx_powerup_unlock.wav");

            GenerateAirLiftIcon($"{ICONS_DIR}/icon_airlift.png");
            GenerateAddSlotIcon($"{ICONS_DIR}/icon_addslot.png");
            GenerateEjectIcon($"{ICONS_DIR}/icon_eject.png");
            GenerateLockIcon($"{ICONS_DIR}/icon_lock.png");
            GenerateLinkedIcon($"{ICONS_DIR}/icon_linked.png");
            GenerateMysteryIcon($"{ICONS_DIR}/icon_mystery.png");
            GenerateShutterIcon($"{ICONS_DIR}/icon_shutter.png");

            AssetDatabase.Refresh();

            string[] iconFiles =
            {
                $"{ICONS_DIR}/icon_airlift.png",
                $"{ICONS_DIR}/icon_addslot.png",
                $"{ICONS_DIR}/icon_eject.png",
                $"{ICONS_DIR}/icon_lock.png",
                $"{ICONS_DIR}/icon_linked.png",
                $"{ICONS_DIR}/icon_mystery.png",
                $"{ICONS_DIR}/icon_shutter.png"
            };

            for (int i = 0; i < iconFiles.Length; i++)
            {
                TextureImporter importer = AssetImporter.GetAtPath(iconFiles[i]) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }
            }

            Debug.Log("[CarDominoAssetGenerator] Generated v2.0 2D icons and sfx_powerup_unlock.wav.");
        }

        // ========================= PRIVATE METHODS =======================

        private static void GeneratePowerupAudioWav(string path)
        {
            const int sampleRate = 22050;
            const float duration = 0.24f;
            int sampleCount = Mathf.RoundToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            float phaseA = 0f;
            float phaseB = 0f;
            System.Random rng = new System.Random(42);

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleRate;
                float u = i / (float)(sampleCount - 1);

                float freqA = 440f * Mathf.Pow(2f, Mathf.Clamp01(u / 0.6f));
                phaseA += 2f * Mathf.PI * freqA / sampleRate;
                float triA = 4f * Mathf.Abs((phaseA / (2f * Mathf.PI)) % 1f - 0.5f) - 1f;
                float envA = Mathf.Min(1f, i / (sampleRate * 0.01f)) * Mathf.Exp(-3.5f * u);
                float val = triA * envA * 0.42f;

                if (t >= 0.06f)
                {
                    float uB = (t - 0.06f) / 0.18f;
                    float freqB = 660f * Mathf.Pow(2f, Mathf.Clamp01(uB));
                    phaseB += 2f * Mathf.PI * freqB / sampleRate;
                    float envB = Mathf.Min(1f, (t - 0.06f) / 0.01f) * Mathf.Exp(-3.2f * uB);
                    val += Mathf.Sin(phaseB) * envB * 0.36f;
                }

                float noise = ((float)rng.NextDouble() * 2f - 1f) * 0.06f * Mathf.Exp(-4f * u);
                samples[i] = Mathf.Clamp(val + noise, -0.98f, 0.98f);
            }

            using (BinaryWriter writer = new BinaryWriter(File.Open(path, FileMode.Create)))
            {
                int byteRate = sampleRate * 2;
                int dataSize = sampleCount * 2;

                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataSize);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(sampleRate);
                writer.Write(byteRate);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(dataSize);

                for (int i = 0; i < sampleCount; i++)
                {
                    short pcm = (short)Mathf.RoundToInt(samples[i] * 32767f);
                    writer.Write(pcm);
                }
            }
        }

        private static void GenerateAirLiftIcon(string path)
        {
            DrawIcon(path, (x, y) =>
            {
                // Rotated 45deg rocket silhouette
                float rx = (x - 0.5f) * 0.707f + (y - 0.5f) * 0.707f;
                float ry = -(x - 0.5f) * 0.707f + (y - 0.5f) * 0.707f;

                float bodyWidth = 0.17f * (1f - Mathf.Clamp01((ry - 0.05f) * 2.2f) * 0.85f);
                bool inBody = ry > -0.22f && ry < 0.38f && Mathf.Abs(rx) < bodyWidth;
                bool inWindow = Vector2.Distance(new Vector2(rx, ry), new Vector2(0f, 0.08f)) < 0.075f;
                bool inLeftFin = ry > -0.26f && ry < -0.02f && rx < -0.10f && rx > -0.27f && (ry + 0.26f) < (-rx - 0.06f) * 1.4f;
                bool inRightFin = ry > -0.26f && ry < -0.02f && rx > 0.10f && rx < 0.27f && (ry + 0.26f) < (rx - 0.06f) * 1.4f;
                bool inFlame = ry <= -0.22f && ry > -0.44f && Mathf.Abs(rx) < (0.12f * ((ry + 0.44f) / 0.22f));

                if (inWindow) return new Color(0.22f, 0.78f, 1f, 1f);
                if (inBody) return ry > 0.18f ? new Color(1f, 0.30f, 0.34f, 1f) : new Color(0.96f, 0.97f, 1f, 1f);
                if (inLeftFin || inRightFin) return new Color(1f, 0.30f, 0.34f, 1f);
                if (inFlame) return ry > -0.32f ? new Color(1f, 0.85f, 0.20f, 1f) : new Color(1f, 0.48f, 0.12f, 1f);
                return Color.clear;
            });
        }

        private static void GenerateAddSlotIcon(string path)
        {
            DrawIcon(path, (x, y) =>
            {
                float dBg = Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.5f));
                if (dBg > 0.44f) return Color.clear;

                bool inPlusH = Mathf.Abs(y - 0.5f) < 0.09f && Mathf.Abs(x - 0.5f) < 0.26f;
                bool inPlusV = Mathf.Abs(x - 0.5f) < 0.09f && Mathf.Abs(y - 0.5f) < 0.26f;
                if (inPlusH || inPlusV) return Color.white;

                if (dBg > 0.39f) return new Color(0.11f, 0.58f, 0.28f, 1f);
                return new Color(0.22f, 0.84f, 0.42f, 1f);
            });
        }

        private static void GenerateEjectIcon(string path)
        {
            DrawIcon(path, (x, y) =>
            {
                float cx = x - 0.5f;
                float cy = y - 0.42f;
                float r = Mathf.Sqrt(cx * cx + cy * cy);
                bool inArc = cy <= 0f && r >= 0.18f && r <= 0.34f;
                bool inArms = cy > 0f && cy < 0.34f && Mathf.Abs(cx) >= 0.18f && Mathf.Abs(cx) <= 0.34f;
                if (!inArc && !inArms) return Color.clear;

                if (cy >= 0.21f) return new Color(0.88f, 0.92f, 0.98f, 1f);
                return new Color(0.95f, 0.24f, 0.30f, 1f);
            });
        }

        private static void GenerateLockIcon(string path)
        {
            DrawIcon(path, (x, y) =>
            {
                bool inBody = Mathf.Abs(x - 0.5f) < 0.26f && y >= 0.16f && y <= 0.54f;
                float sx = x - 0.5f;
                float sy = y - 0.54f;
                float sr = Mathf.Sqrt(sx * sx + sy * sy);
                bool inShackle = sy >= 0f && sr >= 0.13f && sr <= 0.22f;
                bool inKeyhole = Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.37f)) < 0.055f
                    || (Mathf.Abs(x - 0.5f) < 0.03f && y >= 0.25f && y <= 0.37f);

                if (inKeyhole) return new Color(0.20f, 0.24f, 0.40f, 1f);
                if (inBody) return new Color(1f, 0.80f, 0.22f, 1f);
                if (inShackle) return new Color(0.84f, 0.88f, 0.96f, 1f);
                return Color.clear;
            });
        }

        private static void GenerateLinkedIcon(string path)
        {
            DrawIcon(path, (x, y) =>
            {
                bool ringL = IsOnCapsuleRing(x, y, 0.37f, 0.5f, 0.20f, 0.13f, 0.055f);
                bool ringR = IsOnCapsuleRing(x, y, 0.63f, 0.5f, 0.20f, 0.13f, 0.055f);
                if (ringL) return new Color(0.98f, 0.43f, 0.68f, 1f);
                if (ringR) return new Color(0.20f, 0.60f, 1f, 1f);
                return Color.clear;
            });
        }

        private static void GenerateMysteryIcon(string path)
        {
            DrawIcon(path, (x, y) =>
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.5f));
                if (d > 0.44f) return Color.clear;

                bool inDot = Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.25f)) < 0.055f;
                float qx = x - 0.5f;
                float qy = y - 0.62f;
                float qr = Mathf.Sqrt(qx * qx + qy * qy);
                bool inHook = (qy >= -0.02f && qr >= 0.09f && qr <= 0.18f)
                    || (qy < 0f && qy > -0.14f && qx > 0.02f && qx < 0.14f)
                    || (y >= 0.36f && y <= 0.50f && Mathf.Abs(x - 0.5f) < 0.05f);

                if (inDot || inHook) return new Color(1f, 0.88f, 0.30f, 1f);
                if (d > 0.39f) return new Color(0.71f, 0.75f, 0.89f, 1f);
                return new Color(0.36f, 0.40f, 0.54f, 1f);
            });
        }

        private static void GenerateShutterIcon(string path)
        {
            DrawIcon(path, (x, y) =>
            {
                if (x < 0.16f || x > 0.84f || y < 0.16f || y > 0.84f) return Color.clear;
                if (x < 0.20f || x > 0.80f || y < 0.20f || y > 0.80f) return new Color(0.72f, 0.79f, 1f, 1f);
                if (y < 0.28f) return new Color(0.22f, 0.31f, 0.66f, 1f);
                if (y > 0.72f) return new Color(0.29f, 0.40f, 0.76f, 1f);
                float slat = (y * 12f) % 1f;
                return slat < 0.22f ? new Color(0.26f, 0.35f, 0.70f, 1f) : new Color(0.52f, 0.64f, 0.96f, 1f);
            });
        }

        private static bool IsOnCapsuleRing(float x, float y, float cx, float cy, float halfW, float halfH, float thick)
        {
            float dx = Mathf.Abs(x - cx);
            float dy = Mathf.Abs(y - cy);
            bool outer = dx <= halfW && dy <= halfH;
            bool inner = dx <= (halfW - thick) && dy <= (halfH - thick);
            return outer && !inner;
        }

        private static void DrawIcon(string path, Func<float, float, Color> pixelShader)
        {
            Texture2D tex = new Texture2D(ICON_SIZE, ICON_SIZE, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[ICON_SIZE * ICON_SIZE];

            for (int py = 0; py < ICON_SIZE; py++)
            {
                for (int px = 0; px < ICON_SIZE; px++)
                {
                    float u = (px + 0.5f) / ICON_SIZE;
                    float v = (py + 0.5f) / ICON_SIZE;
                    pixels[py * ICON_SIZE + px] = pixelShader(u, v);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
