using UnityEditor;
using UnityEngine;

public class MobileLitShaderGUI : ShaderGUI
{
    public override void OnGUI(MaterialEditor editor, MaterialProperty[] props)
    {
        DrawProp(editor, props, "_BaseMap");
        DrawProp(editor, props, "_BaseColor");
        DrawProp(editor, props, "_Cutoff");
        EditorGUILayout.Space();
        DrawProp(editor, props, "_Metallic");
        DrawProp(editor, props, "_Smoothness");
        EditorGUILayout.Space();
        DrawProp(editor, props, "_BumpMap");
        DrawProp(editor, props, "_BumpScale");
        EditorGUILayout.Space();
        DrawProp(editor, props, "_OcclusionMap");
        DrawProp(editor, props, "_OcclusionStrength");
        EditorGUILayout.Space();
        DrawProp(editor, props, "_EmissionMap");
        DrawProp(editor, props, "_EmissionColor");
        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Color", EditorStyles.boldLabel);
        DrawProp(editor, props, "_Saturation");
        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Z Visibility", EditorStyles.boldLabel);
        DrawProp(editor, props, "_ZVisibility");
        DrawProp(editor, props, "_ZBoundsMin");
        DrawProp(editor, props, "_ZBoundsMax");
        EditorGUILayout.Space();

        editor.RenderQueueField();
    }

    static void DrawProp(MaterialEditor editor, MaterialProperty[] props, string name)
    {
        var p = FindProperty(name, props, false);
        if (p != null) editor.ShaderProperty(p, p.displayName);
    }
}
