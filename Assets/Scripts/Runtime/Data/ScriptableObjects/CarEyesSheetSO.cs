using System.Collections.Generic;
using UnityEngine;

namespace CarDominoLoop
{
    [CreateAssetMenu(fileName = "CarEyesSheet", menuName = "Ratul/Car Domino Loop/Car Eyes Sheet")]
    public class CarEyesSheetSO : ScriptableObject
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private List<CarEyeClip> _clips = new List<CarEyeClip>();
        [SerializeField] private Vector2 _blinkIntervalRange = new Vector2(2.2f, 5.2f);
        [SerializeField] private Vector2 _eyesWorldSize = new Vector2(0.62f, 0.31f);

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private Dictionary<CarEyeExpression, CarEyeClip> _lookupCache;

        // =========================== PROPERTIES ==========================

        public IReadOnlyList<CarEyeClip> Clips => _clips;
        public Vector2 BlinkIntervalRange => _blinkIntervalRange;
        public Vector2 EyesWorldSize => _eyesWorldSize;

        // ========================= PUBLIC METHODS ========================

        public CarEyeClip GetClip(CarEyeExpression expression)
        {
            if (_lookupCache == null)
            {
                _lookupCache = new Dictionary<CarEyeExpression, CarEyeClip>();
                for (int i = 0; i < _clips.Count; i++)
                {
                    if (_clips[i] != null)
                    {
                        _lookupCache[_clips[i].Expression] = _clips[i];
                    }
                }
            }

            if (_lookupCache.TryGetValue(expression, out CarEyeClip clip))
            {
                return clip;
            }

            return _lookupCache.TryGetValue(CarEyeExpression.Open, out CarEyeClip fallback) ? fallback : null;
        }

        public void SetClips(List<CarEyeClip> clips)
        {
            _clips = clips;
            _lookupCache = null;
        }

        // ======================= UNITY CALLBACKS =========================

        private void OnValidate()
        {
            _lookupCache = null;
        }
    }
}
