using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CarDominoLoop.Editor
{
    public static class CarDominoLevelImporter
    {
        // =========================== CONSTANTS ===========================

        private const string LEVELS_JSON_PATH = "Assets/Data/levels.json";
        private const string LEVELS_OUTPUT_DIR = "Assets/Resources/Levels";
        private const string HOLDER_ASSET_PATH = "Assets/Resources/RTLevelSOHolder.asset";
        private const string PALETTE_ASSET_PATH = "Assets/Resources/CarColorPalette.asset";

        // ========================= STATIC METHODS ========================

        [MenuItem("RTTools/Car Domino Loop/Import Levels From JSON", false, 10)]
        public static void ImportLevelsFromJson()
        {
            if (!File.Exists(LEVELS_JSON_PATH))
            {
                Debug.LogError($"Levels JSON not found at {LEVELS_JSON_PATH}");
                return;
            }

            EnsureDirectoryExists(LEVELS_OUTPUT_DIR);
            EnsureColorPaletteAsset();

            string jsonText = File.ReadAllText(LEVELS_JSON_PATH);
            List<ParsedLevelJsonEntry> entries = LevelJsonParser.ParseLevels(jsonText);

            RTLevelSOHolder holder = AssetDatabase.LoadAssetAtPath<RTLevelSOHolder>(HOLDER_ASSET_PATH);
            if (holder == null)
            {
                holder = ScriptableObject.CreateInstance<RTLevelSOHolder>();
                AssetDatabase.CreateAsset(holder, HOLDER_ASSET_PATH);
            }

            holder.levels = new List<ScriptableObject>(entries.Count);
            int validCount = 0;

            for (int index = 0; index < entries.Count; index++)
            {
                ParsedLevelJsonEntry parsed = entries[index];
                int levelNumber = index + 1;
                string assetPath = $"{LEVELS_OUTPUT_DIR}/Level_{levelNumber:00}.asset";

                CarDominoLevelSO levelAsset = AssetDatabase.LoadAssetAtPath<CarDominoLevelSO>(assetPath);
                if (levelAsset == null)
                {
                    levelAsset = ScriptableObject.CreateInstance<CarDominoLevelSO>();
                    AssetDatabase.CreateAsset(levelAsset, assetPath);
                }

                List<CarLaneDefinition> columns = ConvertGrid(parsed.Columns);
                List<CarLaneDefinition> queueLanes = ConvertGrid(parsed.Queue);

                levelAsset.SetImportedData(
                    levelNumber,
                    parsed.Title,
                    parsed.MaxTrack,
                    columns,
                    queueLanes,
                    parsed.Links,
                    parsed.MysteryCols,
                    parsed.MysteryQueue,
                    parsed.Shutters);

                if (levelAsset.ValidateLevel(out string report))
                {
                    validCount++;
                }
                else
                {
                    Debug.LogError(report, levelAsset);
                }

                EditorUtility.SetDirty(levelAsset);
                holder.levels.Add(levelAsset);
            }

            EditorUtility.SetDirty(holder);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[CarDominoLevelImporter] Imported {entries.Count} levels ({validCount} valid) into {LEVELS_OUTPUT_DIR} and updated {HOLDER_ASSET_PATH}.");
        }

        [MenuItem("RTTools/Car Domino Loop/Create Or Reset Color Palette", false, 11)]
        public static void EnsureColorPaletteAsset()
        {
            CarColorPaletteSO palette = AssetDatabase.LoadAssetAtPath<CarColorPaletteSO>(PALETTE_ASSET_PATH);
            if (palette == null)
            {
                palette = ScriptableObject.CreateInstance<CarColorPaletteSO>();
                AssetDatabase.CreateAsset(palette, PALETTE_ASSET_PATH);
            }

            palette.PopulateDefaultGddPalette();
            EditorUtility.SetDirty(palette);
            AssetDatabase.SaveAssets();
        }

        // ========================= PRIVATE METHODS =======================

        private static List<CarLaneDefinition> ConvertGrid(List<List<string>> rawGrid)
        {
            List<CarLaneDefinition> result = new List<CarLaneDefinition>(rawGrid.Count);
            for (int i = 0; i < rawGrid.Count; i++)
            {
                CarLaneDefinition lane = new CarLaneDefinition();
                List<CarColorType> colors = new List<CarColorType>(rawGrid[i].Count);
                for (int j = 0; j < rawGrid[i].Count; j++)
                {
                    if (CarColorTypeExtensions.TryParseColor(rawGrid[i][j], out CarColorType parsedColor))
                    {
                        colors.Add(parsedColor);
                    }
                    else
                    {
                        Debug.LogError($"Unknown car color key '{rawGrid[i][j]}'. Defaulting to Blue.");
                        colors.Add(CarColorType.Blue);
                    }
                }

                lane.SetCars(colors);
                result.Add(lane);
            }

            return result;
        }

        private static void EnsureDirectoryExists(string assetDir)
        {
            if (!AssetDatabase.IsValidFolder(assetDir))
            {
                string parent = Path.GetDirectoryName(assetDir)?.Replace("\\", "/");
                string folderName = Path.GetFileName(assetDir);
                if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(folderName))
                {
                    AssetDatabase.CreateFolder(parent, folderName);
                }
            }
        }
    }
}
