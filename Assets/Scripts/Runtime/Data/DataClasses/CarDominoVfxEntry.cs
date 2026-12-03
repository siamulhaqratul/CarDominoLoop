using System;
using UnityEngine;

namespace CarDominoLoop
{
    [Serializable]
    public class CarDominoVfxEntry
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private CarDominoVfxType _type;
        [SerializeField] private ParticleSystem _prefab;
        [SerializeField] private int _poolSize = 3;
        [SerializeField] private Vector3 _offset;

        // =========================== PROPERTIES ==========================

        public CarDominoVfxType Type => _type;
        public ParticleSystem Prefab => _prefab;
        public int PoolSize => _poolSize;
        public Vector3 Offset => _offset;

        // ========================= PUBLIC METHODS ========================

        public void Configure(CarDominoVfxType type, ParticleSystem prefab, int poolSize, Vector3 offset)
        {
            _type = type;
            _prefab = prefab;
            _poolSize = poolSize;
            _offset = offset;
        }
    }
}
