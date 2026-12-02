using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace CarDominoLoop
{
    [Serializable]
    public class CarLaneDefinition
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private List<CarColorType> _cars = new List<CarColorType>();

        // =========================== PROPERTIES ==========================

        public IReadOnlyList<CarColorType> Cars => _cars;

        // ========================= PUBLIC METHODS ========================

        public void SetCars(List<CarColorType> cars)
        {
            _cars = cars ?? new List<CarColorType>();
        }
    }

    [Serializable]
    public struct CarLinkPair
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private int _laneA;
        [SerializeField] private int _rowA;
        [SerializeField] private int _laneB;
        [SerializeField] private int _rowB;

        // =========================== PROPERTIES ==========================

        public int LaneA => _laneA;
        public int RowA => _rowA;
        public int LaneB => _laneB;
        public int RowB => _rowB;

        // ========================= PUBLIC METHODS ========================

        public CarLinkPair(int laneA, int rowA, int laneB, int rowB)
        {
            _laneA = laneA;
            _rowA = rowA;
            _laneB = laneB;
            _rowB = rowB;
        }
    }

    [Serializable]
    public struct CarGridCoordinate
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private int _laneIndex;
        [SerializeField] private int _rowIndex;

        // =========================== PROPERTIES ==========================

        public int LaneIndex => _laneIndex;
        public int RowIndex => _rowIndex;

        // ========================= PUBLIC METHODS ========================

        public CarGridCoordinate(int laneIndex, int rowIndex)
        {
            _laneIndex = laneIndex;
            _rowIndex = rowIndex;
        }
    }

    [Serializable]
    public struct CarShutterEntry
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private int _columnIndex;
        [SerializeField] private CarColorType _unlockColor;

        // =========================== PROPERTIES ==========================

        public int ColumnIndex => _columnIndex;
        public CarColorType UnlockColor => _unlockColor;

        // ========================= PUBLIC METHODS ========================

        public CarShutterEntry(int columnIndex, CarColorType unlockColor)
        {
            _columnIndex = columnIndex;
            _unlockColor = unlockColor;
        }
    }

    [CreateAssetMenu(fileName = "CarDominoLevel", menuName = "Ratul/Car Domino Loop/Level Data")]
    public class CarDominoLevelSO : RTLevelSO
    {
        // =========================== CONSTANTS ===========================

        private const int CARS_PER_MATCH = 5;
        private const int DEFAULT_MAX_TRACK = 5;

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private int _levelNumber = 1;
        [SerializeField] private string _levelTitle = "TAP TO SEND";
        [SerializeField] private int _maxTrackCapacity = DEFAULT_MAX_TRACK;
        [SerializeField] private List<CarLaneDefinition> _columns = new List<CarLaneDefinition>();
        [SerializeField] private List<CarLaneDefinition> _queueLanes = new List<CarLaneDefinition>();
        [SerializeField] private List<CarLinkPair> _links = new List<CarLinkPair>();
        [SerializeField] private List<CarGridCoordinate> _mysteryColumns = new List<CarGridCoordinate>();
        [SerializeField] private List<CarGridCoordinate> _mysteryQueue = new List<CarGridCoordinate>();
        [SerializeField] private List<CarShutterEntry> _shutters = new List<CarShutterEntry>();

        // =========================== PROPERTIES ==========================

        public int LevelNumber => _levelNumber;
        public string LevelTitle => _levelTitle;
        public int MaxTrackCapacity => _maxTrackCapacity > 0 ? _maxTrackCapacity : DEFAULT_MAX_TRACK;
        public IReadOnlyList<CarLaneDefinition> Columns => _columns;
        public IReadOnlyList<CarLaneDefinition> QueueLanes => _queueLanes;
        public IReadOnlyList<CarLinkPair> Links => _links;
        public IReadOnlyList<CarGridCoordinate> MysteryColumns => _mysteryColumns;
        public IReadOnlyList<CarGridCoordinate> MysteryQueue => _mysteryQueue;
        public IReadOnlyList<CarShutterEntry> Shutters => _shutters;

        // ========================= PUBLIC METHODS ========================

        public void SetImportedData(
            int levelNumber,
            string levelTitle,
            int maxTrackCapacity,
            List<CarLaneDefinition> columns,
            List<CarLaneDefinition> queueLanes,
            List<CarLinkPair> links,
            List<CarGridCoordinate> mysteryColumns,
            List<CarGridCoordinate> mysteryQueue,
            List<CarShutterEntry> shutters = null)
        {
            _levelNumber = levelNumber;
            _levelTitle = string.IsNullOrWhiteSpace(levelTitle) ? $"LEVEL {levelNumber}" : levelTitle;
            _maxTrackCapacity = maxTrackCapacity > 0 ? maxTrackCapacity : DEFAULT_MAX_TRACK;
            _columns = columns ?? new List<CarLaneDefinition>();
            _queueLanes = queueLanes ?? new List<CarLaneDefinition>();
            _links = links ?? new List<CarLinkPair>();
            _mysteryColumns = mysteryColumns ?? new List<CarGridCoordinate>();
            _mysteryQueue = mysteryQueue ?? new List<CarGridCoordinate>();
            _shutters = shutters ?? new List<CarShutterEntry>();
            difficulty_Type = ComputeDifficulty(levelNumber);
        }

        public bool ValidateLevel(out string report)
        {
            if (_columns == null || _columns.Count == 0)
            {
                report = $"Level {_levelNumber} ({_levelTitle}) has no parking columns.";
                return false;
            }

            if (_queueLanes == null || _queueLanes.Count == 0)
            {
                report = $"Level {_levelNumber} ({_levelTitle}) has no queue lanes.";
                return false;
            }

            Dictionary<CarColorType, int> colorCounts = new Dictionary<CarColorType, int>();
            for (int colIndex = 0; colIndex < _columns.Count; colIndex++)
            {
                IReadOnlyList<CarColorType> cars = _columns[colIndex].Cars;
                if (cars.Count > CARS_PER_MATCH)
                {
                    report = $"Level {_levelNumber} column {colIndex} exceeds {CARS_PER_MATCH} cars.";
                    return false;
                }

                for (int rowIndex = 0; rowIndex < cars.Count; rowIndex++)
                {
                    CarColorType color = cars[rowIndex];
                    if (color == CarColorType.Mystery)
                    {
                        report = $"Level {_levelNumber} column [{colIndex},{rowIndex}] uses Mystery as a base color.";
                        return false;
                    }

                    colorCounts[color] = colorCounts.TryGetValue(color, out int count) ? count + 1 : 1;
                }
            }

            for (int laneIndex = 0; laneIndex < _queueLanes.Count; laneIndex++)
            {
                IReadOnlyList<CarColorType> cars = _queueLanes[laneIndex].Cars;
                for (int rowIndex = 0; rowIndex < cars.Count; rowIndex++)
                {
                    CarColorType color = cars[rowIndex];
                    if (color == CarColorType.Mystery)
                    {
                        report = $"Level {_levelNumber} queue [{laneIndex},{rowIndex}] uses Mystery as a base color.";
                        return false;
                    }

                    colorCounts[color] = colorCounts.TryGetValue(color, out int count) ? count + 1 : 1;
                }
            }

            foreach (KeyValuePair<CarColorType, int> entry in colorCounts)
            {
                if (entry.Value % CARS_PER_MATCH != 0)
                {
                    report = $"Level {_levelNumber} ({_levelTitle}) color {entry.Key} has {entry.Value} cars (must be multiple of {CARS_PER_MATCH}).";
                    return false;
                }
            }

            for (int linkIndex = 0; linkIndex < _links.Count; linkIndex++)
            {
                CarLinkPair pair = _links[linkIndex];
                if (!IsValidQueueCoord(pair.LaneA, pair.RowA) || !IsValidQueueCoord(pair.LaneB, pair.RowB))
                {
                    report = $"Level {_levelNumber} link {linkIndex} has out-of-bounds queue coordinate.";
                    return false;
                }
            }

            for (int mIndex = 0; mIndex < _mysteryColumns.Count; mIndex++)
            {
                CarGridCoordinate coord = _mysteryColumns[mIndex];
                if (!IsValidColumnCoord(coord.LaneIndex, coord.RowIndex))
                {
                    report = $"Level {_levelNumber} mysteryCol [{coord.LaneIndex},{coord.RowIndex}] is out of bounds.";
                    return false;
                }
            }

            for (int mIndex = 0; mIndex < _mysteryQueue.Count; mIndex++)
            {
                CarGridCoordinate coord = _mysteryQueue[mIndex];
                if (!IsValidQueueCoord(coord.LaneIndex, coord.RowIndex))
                {
                    report = $"Level {_levelNumber} mysteryQueue [{coord.LaneIndex},{coord.RowIndex}] is out of bounds.";
                    return false;
                }
            }

            if (_shutters != null)
            {
                HashSet<int> shutterCols = new HashSet<int>();
                for (int sIndex = 0; sIndex < _shutters.Count; sIndex++)
                {
                    CarShutterEntry shutter = _shutters[sIndex];
                    if (shutter.ColumnIndex < 0 || shutter.ColumnIndex >= _columns.Count)
                    {
                        report = $"Level {_levelNumber} shutter column {shutter.ColumnIndex} is out of bounds.";
                        return false;
                    }

                    if (!shutterCols.Add(shutter.ColumnIndex))
                    {
                        report = $"Level {_levelNumber} has duplicate shutter for column {shutter.ColumnIndex}.";
                        return false;
                    }

                    if (shutter.UnlockColor == CarColorType.Mystery || !colorCounts.ContainsKey(shutter.UnlockColor))
                    {
                        report = $"Level {_levelNumber} shutter column {shutter.ColumnIndex} unlock color {shutter.UnlockColor} is invalid or absent.";
                        return false;
                    }
                }
            }

            report = $"Level {_levelNumber} ({_levelTitle}) valid.";
            return true;
        }

        [Button("Validate Level")]
        public void ValidateInInspector()
        {
            bool valid = ValidateLevel(out string report);
            if (valid)
            {
                Debug.Log(report, this);
            }
            else
            {
                Debug.LogError(report, this);
            }
        }

        // ========================= PRIVATE METHODS =======================

        private bool IsValidColumnCoord(int colIndex, int rowIndex)
        {
            return colIndex >= 0
                && colIndex < _columns.Count
                && rowIndex >= 0
                && rowIndex < _columns[colIndex].Cars.Count;
        }

        private bool IsValidQueueCoord(int laneIndex, int rowIndex)
        {
            return laneIndex >= 0
                && laneIndex < _queueLanes.Count
                && rowIndex >= 0
                && rowIndex < _queueLanes[laneIndex].Cars.Count;
        }

        private static RTLevelDifficulty ComputeDifficulty(int levelNumber)
        {
            if (levelNumber <= 4)
            {
                return RTLevelDifficulty.EASY;
            }

            if (levelNumber <= 12)
            {
                return RTLevelDifficulty.MEDIUM;
            }

            if (levelNumber <= 22)
            {
                return RTLevelDifficulty.HARD;
            }

            if (levelNumber <= 27)
            {
                return RTLevelDifficulty.SUPER_HARD;
            }

            return RTLevelDifficulty.NIGHTMARE;
        }
    }
}
