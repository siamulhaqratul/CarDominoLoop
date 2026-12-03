using UnityEngine;

namespace CarDominoLoop
{
    public class CarMotionAnimator : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================

        private const float MIN_DELTA_TIME = 0.0001f;
        private const float MOVING_SPEED_THRESHOLD = 0.05f;
        private const float SPRING_REST_EPSILON = 0.0005f;
        private const float MAX_SPRING_STEP = 0.034f;

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private Transform _bodyPivot;
        [SerializeField] private Transform _wheelFrontLeft;
        [SerializeField] private Transform _wheelFrontRight;
        [SerializeField] private Transform _wheelRearLeft;
        [SerializeField] private Transform _wheelRearRight;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private CarMotionSettings _settings;
        private float _wheelRadius = 0.187f;
        private Transform _cachedTransform;
        private Vector3 _bodyRestPosition;

        private bool _needsReset = true;
        private Vector3 _prevPosition;
        private Vector3 _prevForward;
        private float _prevSpeed;
        private float _speed;

        private float _wheelAngle;
        private float _steerAngle;
        private float _bouncePhase;
        private float _idlePhase;

        private float _roll;
        private float _rollVelocity;
        private float _pitch;
        private float _pitchVelocity;

        private float _squash;
        private float _squashVelocity;
        private float _hopHeight;
        private float _hopVelocity;
        private float _wiggleTimer;

        // =========================== PROPERTIES ==========================

        public float SteerAngle => _steerAngle;
        public float Speed => _speed;

        // ========================= PUBLIC METHODS ========================

        public void Initialize(CarMotionSettings settings, float wheelRadius)
        {
            _settings = settings;
            _wheelRadius = Mathf.Max(0.01f, wheelRadius);
            _cachedTransform = transform;
            if (_bodyPivot != null)
            {
                _bodyRestPosition = _bodyPivot.localPosition;
            }

            ResetMotion();
        }

        public void ResetMotion()
        {
            _needsReset = true;
            _speed = 0f;
            _prevSpeed = 0f;
            _steerAngle = 0f;
            _roll = 0f;
            _rollVelocity = 0f;
            _pitch = 0f;
            _pitchVelocity = 0f;
            _squash = 0f;
            _squashVelocity = 0f;
            _hopHeight = 0f;
            _hopVelocity = 0f;
            _wiggleTimer = 0f;
        }

        public void PunchSquash(float amount)
        {
            _squashVelocity += amount * Mathf.Sqrt(_settings != null ? _settings.SquashStiffness : 200f);
        }

        public void Hop(float velocity)
        {
            _hopVelocity = Mathf.Max(_hopVelocity, velocity);
        }

        public void Wiggle()
        {
            _wiggleTimer = _settings != null ? _settings.RevealWiggleDuration : 0.4f;
        }

        public void Tick(float deltaTime, bool idleEnabled)
        {
            if (_settings == null || _cachedTransform == null)
            {
                return;
            }

            float dt = Mathf.Max(MIN_DELTA_TIME, deltaTime);
            Vector3 position = _cachedTransform.position;
            Vector3 forward = _cachedTransform.forward;
            float rootScale = Mathf.Max(0.01f, _cachedTransform.lossyScale.x);

            if (_needsReset)
            {
                _prevPosition = position;
                _prevForward = forward;
                _needsReset = false;
            }

            Vector3 delta = position - _prevPosition;
            if (delta.magnitude > _settings.TeleportDistance)
            {
                delta = Vector3.zero;
                _prevForward = forward;
            }

            float signedDistance = Vector3.Dot(delta, forward);
            _speed = signedDistance / dt;
            float yawRate = Vector3.SignedAngle(_prevForward, forward, Vector3.up) / dt;
            float accel = (_speed - _prevSpeed) / dt;

            float springDt = Mathf.Min(dt, MAX_SPRING_STEP);
            UpdateWheels(signedDistance, yawRate, rootScale, springDt);
            UpdateLean(yawRate, accel, springDt);
            UpdateSquashAndHop(springDt);
            UpdateBodyPose(signedDistance, idleEnabled, rootScale, springDt);

            _prevPosition = position;
            _prevForward = forward;
            _prevSpeed = _speed;
        }

        // ========================= PRIVATE METHODS =======================

        private void UpdateWheels(float signedDistance, float yawRate, float rootScale, float dt)
        {
            float worldRadius = _wheelRadius * rootScale;
            _wheelAngle += signedDistance / worldRadius * Mathf.Rad2Deg * _settings.WheelSpinMultiplier;
            _wheelAngle = Mathf.Repeat(_wheelAngle, 360f);

            bool moving = Mathf.Abs(_speed) > MOVING_SPEED_THRESHOLD;
            float steerTarget = moving
                ? Mathf.Clamp(yawRate * _settings.SteerPerYawRate * Mathf.Sign(_speed), -_settings.MaxSteerAngle, _settings.MaxSteerAngle)
                : 0f;
            _steerAngle = Mathf.Lerp(_steerAngle, steerTarget, 1f - Mathf.Exp(-_settings.SteerResponse * dt));

            Quaternion spin = Quaternion.Euler(_wheelAngle, 0f, 0f);
            Quaternion steer = Quaternion.Euler(0f, _steerAngle, 0f);
            SetWheelRotation(_wheelFrontLeft, steer * spin);
            SetWheelRotation(_wheelFrontRight, steer * spin);
            SetWheelRotation(_wheelRearLeft, spin);
            SetWheelRotation(_wheelRearRight, spin);
        }

        private void UpdateLean(float yawRate, float accel, float dt)
        {
            float lateralAccel = _speed * yawRate * Mathf.Deg2Rad;
            float rollTarget = Mathf.Clamp(lateralAccel * _settings.RollPerLateralAccel, -_settings.MaxRoll, _settings.MaxRoll);
            float pitchTarget = Mathf.Clamp(-accel * _settings.PitchPerAccel, -_settings.MaxPitch, _settings.MaxPitch);

            StepSpring(ref _roll, ref _rollVelocity, rollTarget, _settings.LeanStiffness, _settings.LeanDamping, dt);
            StepSpring(ref _pitch, ref _pitchVelocity, pitchTarget, _settings.LeanStiffness, _settings.LeanDamping, dt);
        }

        private void UpdateSquashAndHop(float dt)
        {
            StepSpring(ref _squash, ref _squashVelocity, 0f, _settings.SquashStiffness, _settings.SquashDamping, dt);
            if (Mathf.Abs(_squash) < SPRING_REST_EPSILON && Mathf.Abs(_squashVelocity) < SPRING_REST_EPSILON)
            {
                _squash = 0f;
                _squashVelocity = 0f;
            }

            if (_hopHeight > 0f || _hopVelocity > 0f)
            {
                _hopVelocity -= _settings.HopGravity * dt;
                _hopHeight += _hopVelocity * dt;
                if (_hopHeight <= 0f)
                {
                    _hopHeight = 0f;
                    _hopVelocity = 0f;
                    PunchSquash(_settings.PopSquash * 0.6f);
                }
            }

            if (_wiggleTimer > 0f)
            {
                _wiggleTimer = Mathf.Max(0f, _wiggleTimer - dt);
            }
        }

        private void UpdateBodyPose(float signedDistance, bool idleEnabled, float rootScale, float dt)
        {
            if (_bodyPivot == null)
            {
                return;
            }

            float speedFactor = Mathf.Clamp01(Mathf.Abs(_speed) / Mathf.Max(0.01f, _settings.BounceFullSpeed));
            _bouncePhase += Mathf.Abs(signedDistance) * _settings.BounceCyclesPerMeter * Mathf.PI * 2f;
            float bounce = Mathf.Abs(Mathf.Sin(_bouncePhase)) * _settings.BounceAmplitude * speedFactor;

            float idle = 0f;
            if (idleEnabled && speedFactor < 0.05f)
            {
                _idlePhase += dt * _settings.IdleFrequency * Mathf.PI * 2f;
                idle = Mathf.Sin(_idlePhase) * _settings.IdleAmplitude;
            }

            float wiggleYaw = 0f;
            if (_wiggleTimer > 0f)
            {
                float t = 1f - _wiggleTimer / Mathf.Max(0.01f, _settings.RevealWiggleDuration);
                wiggleYaw = Mathf.Sin(t * Mathf.PI * 4f) * (1f - t) * _settings.RevealWiggleDegrees;
            }

            float heightOffset = (bounce + idle + _hopHeight) / rootScale;
            _bodyPivot.localPosition = _bodyRestPosition + new Vector3(0f, heightOffset, 0f);
            _bodyPivot.localRotation = Quaternion.Euler(_pitch, wiggleYaw, _roll);

            float squash = Mathf.Clamp(_squash, -0.45f, 0.45f);
            _bodyPivot.localScale = new Vector3(1f + squash * 0.5f, 1f - squash, 1f + squash * 0.35f);
        }

        private static void SetWheelRotation(Transform wheel, Quaternion rotation)
        {
            if (wheel != null)
            {
                wheel.localRotation = rotation;
            }
        }

        private static void StepSpring(ref float value, ref float velocity, float target, float stiffness, float damping, float dt)
        {
            float force = (target - value) * stiffness - velocity * damping;
            velocity += force * dt;
            value += velocity * dt;
        }
    }
}
