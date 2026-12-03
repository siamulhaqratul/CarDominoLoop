using System;
using System.Collections.Generic;
using UnityEngine;

namespace CarDominoLoop
{
    public class LevelPickerPopupView : PopupView
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [Header("Level Grid")]
        [SerializeField] private RectTransform _grid;
        [SerializeField] private LevelCellView _cellPrefab;

        // ========================= READONLY FIELDS ======================

        private readonly List<LevelCellView> _cells = new List<LevelCellView>();

        // ============================ EVENTS =============================

        public event Action<int> OnLevelSelected;

        // ========================= PUBLIC METHODS ========================

        public void Refresh(int totalLevels, int currentIndex, HashSet<int> clearedLevels)
        {
            EnsureCells(totalLevels);
            for (int i = 0; i < _cells.Count; i++)
            {
                bool active = i < totalLevels;
                _cells[i].gameObject.SetActive(active);
                if (active)
                {
                    _cells[i].SetState(i == currentIndex, clearedLevels != null && clearedLevels.Contains(i));
                }
            }
        }

        // ========================= PRIVATE METHODS =======================

        private void EnsureCells(int count)
        {
            while (_cells.Count < count)
            {
                LevelCellView cell = Instantiate(_cellPrefab, _grid);
                cell.Setup(_cells.Count);
                cell.OnClicked += HandleCellClicked;
                _cells.Add(cell);
            }
        }

        private void HandleCellClicked(int levelIndex)
        {
            Hide();
            OnLevelSelected?.Invoke(levelIndex);
        }
    }
}
