using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CarDominoLoop.Editor
{
    public static class RuntimeMaterialTemplateBuilder
    {
        // =========================== CONSTANTS ===========================

        private const string TEMPLATE_DIR = "Assets/Resources/MaterialTemplates";

        // ========================= STATIC METHODS ========================

        [MenuItem("RTTools/Car Domino Loop/Build Runtime Material Templates", false, 16)]
        public static void BuildTemplates()
        {
            if (!AssetDatabase.IsValidFolder(TEMPLATE_DIR))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "MaterialTemplates");
            }

            Material lit = GetOrCreate("Tpl_MobileLit", "Custom/MobileLit");
            lit.SetColor("_BaseColor", Color.white);

            Material unlit = GetOrCreate("Tpl_Unlit", "Universal Render Pipeline/Unlit");
            unlit.SetColor("_BaseColor", Color.white);

            Material transparent = GetOrCreate("Tpl_UnlitTransparent", "Universal Render Pipeline/Unlit");
            transparent.SetFloat("_Surface", 1f);
            transparent.SetFloat("_Blend", 0f);
            transparent.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            transparent.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            transparent.SetFloat("_ZWrite", 0f);
            transparent.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            transparent.renderQueue = (int)RenderQueue.Transparent;
            transparent.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.5f));

            EditorUtility.SetDirty(lit);
            EditorUtility.SetDirty(unlit);
            EditorUtility.SetDirty(transparent);
            AssetDatabase.SaveAssets();
            Debug.Log("[RuntimeMaterialTemplateBuilder] Runtime material templates ready.");
        }

        // ========================= PRIVATE METHODS =======================

        private static Material GetOrCreate(string materialName, string shaderName)
        {
            string path = $"{TEMPLATE_DIR}/{materialName}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find(shaderName);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            return material;
        }
    }
}
