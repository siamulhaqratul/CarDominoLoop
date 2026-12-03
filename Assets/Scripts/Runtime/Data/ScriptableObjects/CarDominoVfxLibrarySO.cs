using System.Collections.Generic;
using UnityEngine;

namespace CarDominoLoop
{
    [CreateAssetMenu(fileName = "CarDominoVfxLibrary", menuName = "Ratul/Car Domino Loop/VFX Library")]
    public class CarDominoVfxLibrarySO : ScriptableObject
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private List<CarDominoVfxEntry> _entries = new List<CarDominoVfxEntry>();

        // =========================== PROPERTIES ==========================

        public IReadOnlyList<CarDominoVfxEntry> Entries => _entries;

        // ========================= PUBLIC METHODS ========================

        public void SetEntries(List<CarDominoVfxEntry> entries)
        {
            _entries = entries;
        }
    }
}
