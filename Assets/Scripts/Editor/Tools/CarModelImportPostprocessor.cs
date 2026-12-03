using UnityEditor;
using UnityEngine;

namespace CarDominoLoop.Editor
{
    public class CarModelImportPostprocessor : AssetPostprocessor
    {
        // =========================== CONSTANTS ===========================

        private const string CAR_MODELS_FOLDER = "Assets/GameAssets/Art Graphics/Models/Cars/";

        // ========================= PRIVATE METHODS =======================

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(CAR_MODELS_FOLDER) || assetPath.Contains("/Generated/"))
            {
                return;
            }

            ModelImporter importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.importBlendShapes = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = true;
            importer.generateSecondaryUV = false;
            importer.addCollider = false;
        }
    }
}
