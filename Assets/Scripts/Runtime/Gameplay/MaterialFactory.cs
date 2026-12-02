using System.Collections.Generic;
using UnityEngine;

namespace CarDominoLoop
{
    public class MaterialFactory
    {
        // =========================== CONSTANTS ===========================

        private const string MOBILE_LIT_SHADER = "Custom/MobileLit";
        private const string FALLBACK_URP_SHADER = "Universal Render Pipeline/Lit";
        private const string UNLIT_URP_SHADER = "Universal Render Pipeline/Unlit";

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private readonly Shader _litShader;
        private readonly Shader _unlitShader;
        private readonly Dictionary<string, Material> _cache = new Dictionary<string, Material>();

        // ========================= PUBLIC METHODS ========================

        public MaterialFactory()
        {
            _litShader = Shader.Find(MOBILE_LIT_SHADER);
            if (_litShader == null)
            {
                _litShader = Shader.Find(FALLBACK_URP_SHADER);
            }

            _unlitShader = Shader.Find(UNLIT_URP_SHADER);
            if (_unlitShader == null)
            {
                _unlitShader = _litShader;
            }
        }

        public Material GetLitMaterial(string key, Color color, float smoothness = 0.55f, float metallic = 0.04f)
        {
            if (_cache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            Material mat = new Material(_litShader)
            {
                name = $"Mat_{key}"
            };
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            _cache[key] = mat;
            return mat;
        }

        public Material GetUnlitMaterial(string key, Color color)
        {
            if (_cache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            Material mat = new Material(_unlitShader)
            {
                name = $"Mat_Unlit_{key}"
            };
            mat.SetColor("_BaseColor", color);
            _cache[key] = mat;
            return mat;
        }

        public Material GetTransparentUnlitMaterial(string key, Color color)
        {
            if (_cache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            Material mat = new Material(_unlitShader)
            {
                name = $"Mat_Trans_{key}"
            };
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            mat.SetColor("_BaseColor", color);
            _cache[key] = mat;
            return mat;
        }

        public void Dispose()
        {
            foreach (Material mat in _cache.Values)
            {
                if (mat != null)
                {
                    Object.Destroy(mat);
                }
            }

            _cache.Clear();
        }
    }
}
