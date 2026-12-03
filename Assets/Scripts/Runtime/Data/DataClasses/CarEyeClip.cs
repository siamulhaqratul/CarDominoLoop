using System;
using UnityEngine;

namespace CarDominoLoop
{
    [Serializable]
    public class CarEyeClip
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private CarEyeExpression _expression;
        [SerializeField] private Sprite[] _frames = new Sprite[0];
        [SerializeField] private float _framesPerSecond = 12f;
        [SerializeField] private bool _loop;

        // =========================== PROPERTIES ==========================

        public CarEyeExpression Expression => _expression;
        public Sprite[] Frames => _frames;
        public float FramesPerSecond => _framesPerSecond;
        public bool Loop => _loop;

        // ========================= PUBLIC METHODS ========================

        public void Configure(CarEyeExpression expression, Sprite[] frames, float framesPerSecond, bool loop)
        {
            _expression = expression;
            _frames = frames;
            _framesPerSecond = framesPerSecond;
            _loop = loop;
        }
    }
}
