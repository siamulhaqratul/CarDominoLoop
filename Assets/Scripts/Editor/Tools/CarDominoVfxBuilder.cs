using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CarDominoLoop.Editor
{
    public static class CarDominoVfxBuilder
    {
        // =========================== CONSTANTS ===========================

        private const string ETFX_ROOT = "Assets/ThirdParty/Epic Toon FX/Prefabs/";
        private const string OUTPUT_DIR = "Assets/GameAssets/VFX Effects/Particles/Car";
        private const string MATERIAL_DIR = "Assets/GameAssets/VFX Effects/Particles/Car/Materials";
        private const string LIBRARY_PATH = "Assets/Resources/CarDominoVfxLibrary.asset";
        private const string URP_PARTICLES_UNLIT = "Universal Render Pipeline/Particles/Unlit";
        private const string EXHAUST_SOURCE = "Environment/Smoke/White/SmokeBurstWhiteSoft.prefab";

        private const int BLEND_ALPHA = 0;
        private const int BLEND_PREMULTIPLY = 1;
        private const int BLEND_ADDITIVE = 2;
        private const int BLEND_MULTIPLY = 3;

        // ========================= STATIC METHODS ========================

        [MenuItem("RTTools/Car Domino Loop/Build Car VFX Library", false, 15)]
        public static void BuildLibrary()
        {
            EnsureFolder(OUTPUT_DIR);
            EnsureFolder(MATERIAL_DIR);

            List<CarDominoVfxEntry> entries = new List<CarDominoVfxEntry>
            {
                BuildExhaustEmitter(),
                Copy(CarDominoVfxType.LaunchDust, "Environment/Smoke/White/SmokeBurstWhiteSoft.prefab", 0.55f, 4, Vector3.up * 0.05f),
                Copy(CarDominoVfxType.PopText, "Combat/Explosions (Text)/Pop.prefab", 0.45f, 3, Vector3.up * 0.9f),
                Copy(CarDominoVfxType.RevealSparkle, "Interactive/Sparkle/TinySparkle.prefab", 0.9f, 3, Vector3.up * 0.5f),
                Copy(CarDominoVfxType.RevealStars, "Interactive/Stars/StarPoof.prefab", 0.45f, 3, Vector3.up * 0.5f),
                Copy(CarDominoVfxType.LaneClearConfetti, "Environment/Confetti/Blast/ConfettiBlastRainbow.prefab", 0.7f, 3, Vector3.up * 0.4f),
                Copy(CarDominoVfxType.LaneClearStars, "Interactive/Stars/StarPoof.prefab", 0.6f, 3, Vector3.up * 0.5f),
                Copy(CarDominoVfxType.ChainWowText, "Combat/Explosions (Text)/Wow.prefab", 0.55f, 2, Vector3.up * 1.4f),
                Copy(CarDominoVfxType.ShutterUnlock, "Interactive/Powerups/PowerupActivate/PowerupActivateYellow.prefab", 0.8f, 2, Vector3.up * 0.6f),
                Copy(CarDominoVfxType.AirLift, "Interactive/Level Up/Nova/LevelupNovaWhite.prefab", 0.3f, 2, Vector3.up * 0.1f),
                Copy(CarDominoVfxType.AddSlotSparks, "Environment/Sparks/SparkExplosionYellow.prefab", 0.45f, 2, Vector3.up * 0.3f),
                Copy(CarDominoVfxType.EjectDust, "Environment/Smoke/White/SmokeBurstWhiteSoft.prefab", 0.6f, 2, Vector3.up * 0.05f),
                Copy(CarDominoVfxType.JamWarning, "Interactive/Warning/WarningExclamation.prefab", 0.7f, 1, Vector3.up * 0.9f),
                Copy(CarDominoVfxType.WinFirework, "Environment/Firework/FireworkYellowCluster.prefab", 0.6f, 2, Vector3.up * 0.5f)
            };

            CarDominoVfxLibrarySO library = AssetDatabase.LoadAssetAtPath<CarDominoVfxLibrarySO>(LIBRARY_PATH);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<CarDominoVfxLibrarySO>();
                AssetDatabase.CreateAsset(library, LIBRARY_PATH);
            }

            library.SetEntries(entries);
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CarDominoVfxBuilder] Built VFX library with {entries.Count} entries.");
        }

        // ========================= PRIVATE METHODS =======================

        private static CarDominoVfxEntry Copy(CarDominoVfxType type, string sourceRelativePath, float scale, int poolSize, Vector3 offset)
        {
            string sourcePath = ETFX_ROOT + sourceRelativePath;
            string targetPath = $"{OUTPUT_DIR}/Fx_{type}.prefab";
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if (source == null)
            {
                Debug.LogError($"[CarDominoVfxBuilder] Missing source effect: {sourcePath}");
                return new CarDominoVfxEntry();
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.name = $"Fx_{type}";
                instance.transform.position = Vector3.zero;
                instance.transform.rotation = Quaternion.identity;
                instance.transform.localScale = instance.transform.localScale * scale;

                foreach (MonoBehaviour behaviour in instance.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    Object.DestroyImmediate(behaviour);
                }

                foreach (Light light in instance.GetComponentsInChildren<Light>(true))
                {
                    Object.DestroyImmediate(light);
                }

                foreach (AudioSource audio in instance.GetComponentsInChildren<AudioSource>(true))
                {
                    Object.DestroyImmediate(audio);
                }

                foreach (ParticleSystem ps in instance.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.loop = false;
                    main.playOnAwake = false;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    main.stopAction = ParticleSystemStopAction.None;
                    main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

                    ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
                    if (renderer != null)
                    {
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                        renderer.receiveShadows = false;
                        renderer.sharedMaterial = ConvertMaterial(renderer.sharedMaterial);
                        if (renderer.trailMaterial != null)
                        {
                            renderer.trailMaterial = ConvertMaterial(renderer.trailMaterial);
                        }
                    }
                }

                ParticleSystem root = instance.GetComponent<ParticleSystem>();
                if (root == null)
                {
                    root = instance.AddComponent<ParticleSystem>();
                    ParticleSystem.EmissionModule emission = root.emission;
                    emission.enabled = false;
                    ParticleSystem.MainModule rootMain = root.main;
                    rootMain.playOnAwake = false;
                    rootMain.loop = false;
                    instance.GetComponent<ParticleSystemRenderer>().enabled = false;
                }

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, targetPath);
                CarDominoVfxEntry entry = new CarDominoVfxEntry();
                entry.Configure(type, saved.GetComponent<ParticleSystem>(), poolSize, offset);
                return entry;
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static CarDominoVfxEntry BuildExhaustEmitter()
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(ETFX_ROOT + EXHAUST_SOURCE);
            Material smokeMaterial = null;
            if (source != null)
            {
                ParticleSystemRenderer sourceRenderer = source.GetComponentInChildren<ParticleSystemRenderer>(true);
                if (sourceRenderer != null)
                {
                    smokeMaterial = ConvertMaterial(sourceRenderer.sharedMaterial);
                }
            }

            GameObject go = new GameObject("Fx_ExhaustPuff");
            try
            {
                ParticleSystem ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                ParticleSystem.MainModule main = ps.main;
                main.loop = true;
                main.playOnAwake = true;
                main.duration = 1f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.38f, 0.5f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.26f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new Color(1f, 1f, 1f, 0.75f);
                main.maxParticles = 160;
                main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

                ParticleSystem.EmissionModule emission = ps.emission;
                emission.rateOverTime = 0f;

                ParticleSystem.ShapeModule shape = ps.shape;
                shape.enabled = false;

                ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.7f, 1f, 1.6f));

                ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
                color.enabled = true;
                Gradient fade = new Gradient();
                fade.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.6f, 0.4f), new GradientAlphaKey(0f, 1f) });
                color.color = fade;

                ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.sharedMaterial = smokeMaterial;

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, $"{OUTPUT_DIR}/Fx_ExhaustPuff.prefab");
                CarDominoVfxEntry entry = new CarDominoVfxEntry();
                entry.Configure(CarDominoVfxType.ExhaustPuff, saved.GetComponent<ParticleSystem>(), 1, Vector3.zero);
                return entry;
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static Material ConvertMaterial(Material source)
        {
            if (source == null)
            {
                return null;
            }

            string targetPath = $"{MATERIAL_DIR}/{SanitizeName(source.name)}_URP.mat";
            Material target = AssetDatabase.LoadAssetAtPath<Material>(targetPath);
            if (target != null)
            {
                return target;
            }

            Shader urpShader = Shader.Find(URP_PARTICLES_UNLIT);
            string sourceShader = source.shader != null ? source.shader.name : string.Empty;
            target = new Material(urpShader) { name = Path.GetFileNameWithoutExtension(targetPath) };

            Texture texture = null;
            Color color = Color.white;
            int blend = BLEND_ALPHA;

            if (sourceShader == URP_PARTICLES_UNLIT)
            {
                texture = source.GetTexture("_BaseMap");
                color = source.GetColor("_BaseColor");
                blend = Mathf.RoundToInt(source.GetFloat("_Blend"));
                if (source.HasProperty("_Surface") && source.GetFloat("_Surface") < 0.5f)
                {
                    blend = -1;
                }
            }
            else
            {
                if (source.HasProperty("_MainTex")) texture = source.GetTexture("_MainTex");
                if (source.HasProperty("_Color")) color = source.GetColor("_Color");
                else if (source.HasProperty("_TintColor")) color = source.GetColor("_TintColor") * 2f;

                if (sourceShader.Contains("Premultiply"))
                {
                    blend = BLEND_PREMULTIPLY;
                }
                else if (sourceShader.Contains("Additive"))
                {
                    blend = BLEND_ADDITIVE;
                }
                else if (source.HasProperty("_Mode"))
                {
                    int mode = Mathf.RoundToInt(source.GetFloat("_Mode"));
                    blend = mode == 4 ? BLEND_ADDITIVE : (mode == 6 ? BLEND_MULTIPLY : (mode <= 1 ? -1 : BLEND_ALPHA));
                }
            }

            target.SetTexture("_BaseMap", texture);
            target.SetColor("_BaseColor", color);
            ApplyBlend(target, blend);
            target.SetFloat("_SoftParticlesEnabled", 0f);
            target.DisableKeyword("_SOFTPARTICLES_ON");
            target.SetFloat("_CameraFadingEnabled", 0f);
            target.DisableKeyword("_FADING_ON");

            AssetDatabase.CreateAsset(target, targetPath);
            return target;
        }

        private static void ApplyBlend(Material material, int blend)
        {
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.DisableKeyword("_ALPHAMODULATE_ON");

            if (blend < 0)
            {
                material.SetFloat("_Surface", 0f);
                material.SetFloat("_SrcBlend", (float)BlendMode.One);
                material.SetFloat("_DstBlend", (float)BlendMode.Zero);
                material.SetFloat("_ZWrite", 1f);
                material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Geometry;
                return;
            }

            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", blend);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;

            BlendMode src = BlendMode.SrcAlpha;
            BlendMode dst = BlendMode.OneMinusSrcAlpha;
            if (blend == BLEND_PREMULTIPLY)
            {
                src = BlendMode.One;
                material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            else if (blend == BLEND_ADDITIVE)
            {
                dst = BlendMode.One;
            }
            else if (blend == BLEND_MULTIPLY)
            {
                src = BlendMode.DstColor;
                dst = BlendMode.Zero;
                material.EnableKeyword("_ALPHAMODULATE_ON");
            }

            material.SetFloat("_SrcBlend", (float)src);
            material.SetFloat("_DstBlend", (float)dst);
            if (material.HasProperty("_SrcBlendAlpha")) material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (material.HasProperty("_DstBlendAlpha")) material.SetFloat("_DstBlendAlpha", (float)dst);
        }

        private static string SanitizeName(string value)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                value = value.Replace(c, '_');
            }

            return value.Replace(' ', '_');
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
