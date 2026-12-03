using System;
using UnityEngine;

namespace CarDominoLoop
{
    [Serializable]
    public class CarMotionSettings
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [Header("Wheels")]
        [SerializeField] private float _wheelSpinMultiplier = 1f;
        [SerializeField] private float _maxSteerAngle = 26f;
        [SerializeField] private float _steerPerYawRate = 0.22f;
        [SerializeField] private float _steerResponse = 14f;

        [Header("Body Lean")]
        [SerializeField] private float _rollPerLateralAccel = 1.6f;
        [SerializeField] private float _maxRoll = 7f;
        [SerializeField] private float _pitchPerAccel = 0.55f;
        [SerializeField] private float _maxPitch = 6f;
        [SerializeField] private float _leanStiffness = 140f;
        [SerializeField] private float _leanDamping = 13f;

        [Header("Drive Bounce")]
        [SerializeField] private float _bounceAmplitude = 0.022f;
        [SerializeField] private float _bounceCyclesPerMeter = 1.6f;
        [SerializeField] private float _bounceFullSpeed = 5f;

        [Header("Idle")]
        [SerializeField] private float _idleAmplitude = 0.007f;
        [SerializeField] private float _idleFrequency = 11f;

        [Header("Squash & Stretch")]
        [SerializeField] private float _squashStiffness = 260f;
        [SerializeField] private float _squashDamping = 11f;
        [SerializeField] private float _launchStretch = 0.2f;
        [SerializeField] private float _landSquash = 0.24f;
        [SerializeField] private float _popSquash = 0.16f;
        [SerializeField] private float _hopVelocity = 2.4f;
        [SerializeField] private float _hopGravity = 26f;
        [SerializeField] private float _revealWiggleDegrees = 16f;
        [SerializeField] private float _revealWiggleDuration = 0.45f;

        [Header("Safety")]
        [SerializeField] private float _teleportDistance = 1.6f;

        // =========================== PROPERTIES ==========================

        public float WheelSpinMultiplier => _wheelSpinMultiplier;
        public float MaxSteerAngle => _maxSteerAngle;
        public float SteerPerYawRate => _steerPerYawRate;
        public float SteerResponse => _steerResponse;
        public float RollPerLateralAccel => _rollPerLateralAccel;
        public float MaxRoll => _maxRoll;
        public float PitchPerAccel => _pitchPerAccel;
        public float MaxPitch => _maxPitch;
        public float LeanStiffness => _leanStiffness;
        public float LeanDamping => _leanDamping;
        public float BounceAmplitude => _bounceAmplitude;
        public float BounceCyclesPerMeter => _bounceCyclesPerMeter;
        public float BounceFullSpeed => _bounceFullSpeed;
        public float IdleAmplitude => _idleAmplitude;
        public float IdleFrequency => _idleFrequency;
        public float SquashStiffness => _squashStiffness;
        public float SquashDamping => _squashDamping;
        public float LaunchStretch => _launchStretch;
        public float LandSquash => _landSquash;
        public float PopSquash => _popSquash;
        public float HopVelocity => _hopVelocity;
        public float HopGravity => _hopGravity;
        public float RevealWiggleDegrees => _revealWiggleDegrees;
        public float RevealWiggleDuration => _revealWiggleDuration;
        public float TeleportDistance => _teleportDistance;
    }
}
