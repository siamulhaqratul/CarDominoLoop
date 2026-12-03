using System;
using System.Collections.Generic;
using UnityEngine;

namespace CarDominoLoop
{
    [Serializable]
    public class CarColorSwatch
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private CarColorType _colorType;
        [SerializeField] private Color _topHighlight = Color.white;
        [SerializeField] private Color _mainBody = Color.white;
        [SerializeField] private Color _darkChassis = Color.gray;
        [SerializeField] private Color _rimAccent = Color.white;

        // =========================== PROPERTIES ==========================

        public CarColorType ColorType => _colorType;
        public Color TopHighlight => _topHighlight;
        public Color MainBody => _mainBody;
        public Color DarkChassis => _darkChassis;
        public Color RimAccent => _rimAccent;

        // ========================= PUBLIC METHODS ========================

        public void Configure(CarColorType colorType, string topHex, string mainHex, string darkHex, string rimHex)
        {
            _colorType = colorType;
            ColorUtility.TryParseHtmlString(topHex, out _topHighlight);
            ColorUtility.TryParseHtmlString(mainHex, out _mainBody);
            ColorUtility.TryParseHtmlString(darkHex, out _darkChassis);
            ColorUtility.TryParseHtmlString(rimHex, out _rimAccent);
        }
    }

    [CreateAssetMenu(fileName = "CarColorPalette", menuName = "Ratul/Car Domino Loop/Color Palette")]
    public class CarColorPaletteSO : ScriptableObject
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private List<CarColorSwatch> _swatches = new List<CarColorSwatch>();

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private Dictionary<CarColorType, CarColorSwatch> _lookupCache;

        // =========================== PROPERTIES ==========================

        public IReadOnlyList<CarColorSwatch> Swatches => _swatches;

        // ========================= PUBLIC METHODS ========================

        public CarColorSwatch GetSwatch(CarColorType colorType)
        {
            EnsureCache();
            if (_lookupCache.TryGetValue(colorType, out CarColorSwatch swatch))
            {
                return swatch;
            }

            if (_lookupCache.TryGetValue(CarColorType.Blue, out CarColorSwatch fallback))
            {
                return fallback;
            }

            return new CarColorSwatch();
        }

        public void PopulateDefaultGddPalette()
        {
            _swatches.Clear();
            AddSwatch(CarColorType.Pink, "#FF9ECB", "#FF6FAE", "#C83B7B", "#FFB8D9");
            AddSwatch(CarColorType.Orange, "#FFB85C", "#FF8C24", "#C45A00", "#FFD396");
            AddSwatch(CarColorType.Blue, "#63BCFF", "#2590FF", "#0D5AC2", "#9ED6FF");
            AddSwatch(CarColorType.Green, "#78F080", "#38D449", "#1B942A", "#B2F8B6");
            AddSwatch(CarColorType.Red, "#FF7D85", "#FF434E", "#BA1A27", "#FFADB2");
            AddSwatch(CarColorType.Purple, "#CA8BFF", "#A64DFF", "#6E22C2", "#E1BDFF");
            AddSwatch(CarColorType.Yellow, "#FFEA75", "#FFD228", "#C99200", "#FFF3B0");
            AddSwatch(CarColorType.Cyan, "#6CF2EE", "#1DD6D1", "#0B9490", "#B0FAF8");
            AddSwatch(CarColorType.Mystery, "#998AC7", "#7566A3", "#4A3D70", "#C7BAED");
            _lookupCache = null;
        }

        // ========================= PRIVATE METHODS =======================

        private void AddSwatch(CarColorType colorType, string topHex, string mainHex, string darkHex, string rimHex)
        {
            CarColorSwatch swatch = new CarColorSwatch();
            swatch.Configure(colorType, topHex, mainHex, darkHex, rimHex);
            _swatches.Add(swatch);
        }

        private void EnsureCache()
        {
            if (_lookupCache != null && _lookupCache.Count == _swatches.Count)
            {
                return;
            }

            _lookupCache = new Dictionary<CarColorType, CarColorSwatch>();
            for (int index = 0; index < _swatches.Count; index++)
            {
                CarColorSwatch swatch = _swatches[index];
                if (swatch != null)
                {
                    _lookupCache[swatch.ColorType] = swatch;
                }
            }
        }
    }
}
