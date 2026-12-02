//
//  Outline.cs
//  QuickOutline
//
//  Created by Chris Nolet on 3/30/18.
//  Copyright © 2018 Chris Nolet. All rights reserved.
//

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[DisallowMultipleComponent]
[ExecuteAlways]
public class Outline : MonoBehaviour {
  private static HashSet<Mesh> registeredMeshes = new HashSet<Mesh>();

  public enum Mode {
    OutlineAll,
    OutlineVisible,
    OutlineHidden,
    OutlineAndSilhouette,
    SilhouetteOnly
  }

  public Mode OutlineMode {
    get { return outlineMode; }
    set {
      outlineMode = value;
      needsUpdate = true;
      UpdateMaterialProperties();
    }
  }

  public Color OutlineColor {
    get { return outlineColor; }
    set {
      outlineColor = value;
      needsUpdate = true;
      UpdateMaterialProperties();
    }
  }

  public float OutlineWidth {
    get { return outlineWidth; }
    set {
      outlineWidth = value;
      needsUpdate = true;
      UpdateMaterialProperties();
    }
  }

  [Serializable]
  private class ListVector3 {
    public List<Vector3> data;
  }

  [SerializeField]
  private Mode outlineMode;

  [SerializeField]
  private Color outlineColor = Color.white;

  [SerializeField, Range(0f, 10f)]
  private float outlineWidth = 2f;

  [Header("Optional")]

  [SerializeField, Tooltip("Precompute enabled: Per-vertex calculations are performed in the editor and serialized with the object. "
  + "Precompute disabled: Per-vertex calculations are performed at runtime in Awake(). This may cause a pause for large meshes.")]
  private bool precomputeOutline;

  [SerializeField, HideInInspector]
  private List<Mesh> bakeKeys = new List<Mesh>();

  [SerializeField, HideInInspector]
  private List<ListVector3> bakeValues = new List<ListVector3>();

  private Renderer[] renderers;
  private Material outlineMaskMaterial;
  private Material outlineFillMaterial;

  private bool needsUpdate;

  void Awake() {
    InitMaterialsAndRenderers();
  }

  void InitMaterialsAndRenderers() {
    // Cache renderers - exclude child lid renderers so outline applies only to the tray body
    if (renderers == null || renderers.Length == 0) {
      renderers = GetComponentsInChildren<Renderer>(true)
        .Where(r => !r.name.EndsWith("Lid", StringComparison.OrdinalIgnoreCase) && !r.name.EndsWith("Lit", StringComparison.OrdinalIgnoreCase))
        .ToArray();
      if (renderers.Length == 0) {
        renderers = GetComponentsInChildren<Renderer>();
      }
    }

    // Instantiate outline materials
    if (outlineMaskMaterial == null) {
      var maskPrefab = Resources.Load<Material>(@"Materials/OutlineMask");
      if (maskPrefab != null) {
        outlineMaskMaterial = Instantiate(maskPrefab);
        outlineMaskMaterial.name = "OutlineMask";
        outlineMaskMaterial.hideFlags = HideFlags.DontSave;
      }
    }

    if (outlineFillMaterial == null) {
      var fillPrefab = Resources.Load<Material>(@"Materials/OutlineFill");
      if (fillPrefab != null) {
        outlineFillMaterial = Instantiate(fillPrefab);
        outlineFillMaterial.name = "OutlineFill";
        outlineFillMaterial.hideFlags = HideFlags.DontSave;
      }
    }

    // Retrieve or generate smooth normals
    LoadSmoothNormals();

    // Apply normalMaterial properties immediately
    needsUpdate = true;
    UpdateMaterialProperties();
  }

  void OnEnable() {
    InitMaterialsAndRenderers();

    if (outlineMaskMaterial == null || outlineFillMaterial == null) {
      return;
    }

    UpdateMaterialProperties();

    foreach (var renderer in renderers) {
      if (renderer == null) continue;

      // Clean up any existing outline materials first to prevent duplicates
      var materials = renderer.sharedMaterials.ToList();
      materials.RemoveAll(m => m != null && (
        (outlineMaskMaterial != null && m.shader == outlineMaskMaterial.shader) ||
        (outlineFillMaterial != null && m.shader == outlineFillMaterial.shader) ||
        m.shader.name == "Custom/Outline Mask" ||
        m.shader.name == "Custom/Outline Fill"
      ));

      materials.Add(outlineMaskMaterial);
      materials.Add(outlineFillMaterial);

      renderer.sharedMaterials = materials.ToArray();
    }
  }

  void OnValidate() {

    // Update normalMaterial properties
    needsUpdate = true;

    // Clear cache when baking is disabled or corrupted
    if (!precomputeOutline && bakeKeys.Count != 0 || bakeKeys.Count != bakeValues.Count) {
      bakeKeys.Clear();
      bakeValues.Clear();
    }

    // Generate smooth normals when baking is enabled
    if (precomputeOutline && bakeKeys.Count == 0) {
      Bake();
    }
  }

  void Update() {
    if (needsUpdate) {
      needsUpdate = false;

      UpdateMaterialProperties();
    }
  }

  void OnDisable() {
    if (renderers == null) return;

    foreach (var renderer in renderers) {
      if (renderer == null) continue;

      // Remove outline shaders by shader match to avoid instance inequality issues
      var materials = renderer.sharedMaterials.ToList();
      materials.RemoveAll(m => m != null && (
        (outlineMaskMaterial != null && m.shader == outlineMaskMaterial.shader) ||
        (outlineFillMaterial != null && m.shader == outlineFillMaterial.shader) ||
        m.shader.name == "Custom/Outline Mask" ||
        m.shader.name == "Custom/Outline Fill"
      ));

      renderer.sharedMaterials = materials.ToArray();
    }
  }

  void OnDestroy() {
    OnDisable();

    // Destroy normalMaterial instances
    DestroyMaterial(outlineMaskMaterial);
    outlineMaskMaterial = null;
    DestroyMaterial(outlineFillMaterial);
    outlineFillMaterial = null;
  }

  void DestroyMaterial(Material mat) {
    if (mat == null) return;
    if (Application.isPlaying) {
      Destroy(mat);
    } else {
      DestroyImmediate(mat);
    }
  }

  void Bake() {

    // Generate smooth normals for each mesh
    var bakedMeshes = new HashSet<Mesh>();

    foreach (var meshFilter in GetComponentsInChildren<MeshFilter>()) {

      // Skip duplicates
      if (!bakedMeshes.Add(meshFilter.sharedMesh)) {
        continue;
      }

      // Serialize smooth normals
      var smoothNormals = SmoothNormals(meshFilter.sharedMesh);

      bakeKeys.Add(meshFilter.sharedMesh);
      bakeValues.Add(new ListVector3() { data = smoothNormals });
    }
  }

  void LoadSmoothNormals() {

    // Retrieve or generate smooth normals
    foreach (var meshFilter in GetComponentsInChildren<MeshFilter>()) {

      // Skip if smooth normals have already been adopted
      if (!registeredMeshes.Add(meshFilter.sharedMesh)) {
        continue;
      }

      // Retrieve or generate smooth normals
      var index = bakeKeys.IndexOf(meshFilter.sharedMesh);
      var smoothNormals = (index >= 0) ? bakeValues[index].data : SmoothNormals(meshFilter.sharedMesh);

      // Store smooth normals in UV3
      meshFilter.sharedMesh.SetUVs(3, smoothNormals);

      // Combine submeshes
      var renderer = meshFilter.GetComponent<Renderer>();

      if (renderer != null) {
        CombineSubmeshes(meshFilter.sharedMesh, renderer.sharedMaterials);
      }
    }

    // Clear UV3 on skinned mesh renderers
    foreach (var skinnedMeshRenderer in GetComponentsInChildren<SkinnedMeshRenderer>()) {

      // Skip if UV3 has already been reset
      if (!registeredMeshes.Add(skinnedMeshRenderer.sharedMesh)) {
        continue;
      }

      // Clear UV3
      skinnedMeshRenderer.sharedMesh.uv4 = new Vector2[skinnedMeshRenderer.sharedMesh.vertexCount];

      // Combine submeshes
      CombineSubmeshes(skinnedMeshRenderer.sharedMesh, skinnedMeshRenderer.sharedMaterials);
    }
  }

  List<Vector3> SmoothNormals(Mesh mesh) {

    // Group vertices by location
    var groups = mesh.vertices.Select((vertex, index) => new KeyValuePair<Vector3, int>(vertex, index)).GroupBy(pair => pair.Key);

    // Copy normals to a new list
    var smoothNormals = new List<Vector3>(mesh.normals);

    // Average normals for grouped vertices
    foreach (var group in groups) {

      // Skip single vertices
      if (group.Count() == 1) {
        continue;
      }

      // Calculate the average normal
      var smoothNormal = Vector3.zero;

      foreach (var pair in group) {
        smoothNormal += smoothNormals[pair.Value];
      }

      smoothNormal.Normalize();

      // Assign smooth normal to each vertex
      foreach (var pair in group) {
        smoothNormals[pair.Value] = smoothNormal;
      }
    }

    return smoothNormals;
  }

  void CombineSubmeshes(Mesh mesh, Material[] materials) {

    // Skip meshes with a single submesh
    if (mesh.subMeshCount == 1) {
      return;
    }

    // Skip if submesh count exceeds normalMaterial count
    if (mesh.subMeshCount > materials.Length) {
      return;
    }

    // Append combined submesh
    mesh.subMeshCount++;
    mesh.SetTriangles(mesh.triangles, mesh.subMeshCount - 1);
  }
  [ContextMenu("Update Material Properties")]
  void UpdateMaterialProperties() {
    if (outlineFillMaterial == null || outlineMaskMaterial == null) return;

    // Apply properties according to mode
    outlineFillMaterial.SetColor("_OutlineColor", outlineColor);

    switch (outlineMode) {
      case Mode.OutlineAll:
        outlineMaskMaterial.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
        outlineFillMaterial.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
        outlineFillMaterial.SetFloat("_OutlineWidth", outlineWidth);
        break;

      case Mode.OutlineVisible:
        outlineMaskMaterial.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
        outlineFillMaterial.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
        outlineFillMaterial.SetFloat("_OutlineWidth", outlineWidth);
        break;

      case Mode.OutlineHidden:
        outlineMaskMaterial.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
        outlineFillMaterial.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Greater);
        outlineFillMaterial.SetFloat("_OutlineWidth", outlineWidth);
        break;

      case Mode.OutlineAndSilhouette:
        outlineMaskMaterial.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
        outlineFillMaterial.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
        outlineFillMaterial.SetFloat("_OutlineWidth", outlineWidth);
        break;

      case Mode.SilhouetteOnly:
        outlineMaskMaterial.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
        outlineFillMaterial.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Greater);
        outlineFillMaterial.SetFloat("_OutlineWidth", 0f);
        break;
    }

    // Also push updated properties directly to active renderer materials if already enabled
    if (enabled && renderers != null) {
      foreach (var renderer in renderers) {
        if (renderer == null) continue;
        foreach (var mat in renderer.sharedMaterials) {
          if (mat == null) continue;
          if (mat.shader == outlineFillMaterial.shader) {
            mat.SetColor("_OutlineColor", outlineColor);
            mat.SetFloat("_OutlineWidth", outlineFillMaterial.GetFloat("_OutlineWidth"));
            mat.SetFloat("_ZTest", outlineFillMaterial.GetFloat("_ZTest"));
          } else if (mat.shader == outlineMaskMaterial.shader) {
            mat.SetFloat("_ZTest", outlineMaskMaterial.GetFloat("_ZTest"));
          }
        }
      }
    }
  }
}
