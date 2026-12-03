using UnityEngine;

namespace CarDominoLoop
{
    [CreateAssetMenu(fileName = "BoosterConfig", menuName = "Car Domino Loop/Booster Config")]
    public class BoosterConfigSO : ScriptableObject
    {
        // =========================== CONSTANTS ===========================

        public const string RESOURCE_PATH = "BoosterConfig";
        private const int DEFAULT_ADD_SLOT_UNLOCK_LEVEL = 14;
        private const int DEFAULT_EJECT_UNLOCK_LEVEL = 22;
        private const int DEFAULT_AIR_LIFT_UNLOCK_LEVEL = 7;

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [Tooltip("First level (1-based) where +1 Slot is available.")]
        [SerializeField, Min(1)] private int _addSlotUnlockLevel = DEFAULT_ADD_SLOT_UNLOCK_LEVEL;

        [Tooltip("First level (1-based) where Lane Eject is available.")]
        [SerializeField, Min(1)] private int _ejectUnlockLevel = DEFAULT_EJECT_UNLOCK_LEVEL;

        [Tooltip("First level (1-based) where Air-Lift is available.")]
        [SerializeField, Min(1)] private int _airLiftUnlockLevel = DEFAULT_AIR_LIFT_UNLOCK_LEVEL;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private static BoosterConfigSO _cached;
        private static bool _loadAttempted;

        // ========================= PUBLIC METHODS ========================

        public static int GetUnlockLevel(BoosterType type)
        {
            if (!_loadAttempted || _cached == null)
            {
                _loadAttempted = true;
                _cached = Resources.Load<BoosterConfigSO>(RESOURCE_PATH);
            }

            return _cached != null ? _cached.GetLevel(type) : GetDefaultLevel(type);
        }

        public int GetLevel(BoosterType type)
        {
            switch (type)
            {
                case BoosterType.AddSlot:
                    return _addSlotUnlockLevel;
                case BoosterType.EjectCol:
                    return _ejectUnlockLevel;
                case BoosterType.AnyQueue:
                    return _airLiftUnlockLevel;
                default:
                    return int.MaxValue;
            }
        }

        // ========================= PRIVATE METHODS =======================

        private static int GetDefaultLevel(BoosterType type)
        {
            switch (type)
            {
                case BoosterType.AddSlot:
                    return DEFAULT_ADD_SLOT_UNLOCK_LEVEL;
                case BoosterType.EjectCol:
                    return DEFAULT_EJECT_UNLOCK_LEVEL;
                case BoosterType.AnyQueue:
                    return DEFAULT_AIR_LIFT_UNLOCK_LEVEL;
                default:
                    return int.MaxValue;
            }
        }
    }
}
