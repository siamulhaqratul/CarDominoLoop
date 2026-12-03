using UnityEngine;

namespace CarDominoLoop
{
    public class CarEyesAnimator : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================

        private const float LOOK_THRESHOLD_DEGREES = 9f;

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private SpriteRenderer _spriteRenderer;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private CarEyesSheetSO _sheet;
        private CarEyeClip _currentClip;
        private CarEyeExpression _currentExpression = CarEyeExpression.Open;
        private CarEyeExpression _heldExpression = CarEyeExpression.Open;
        private float _clipTime;
        private float _holdTimer;
        private float _nextBlinkTime;
        private bool _visible = true;

        // =========================== PROPERTIES ==========================

        public CarEyeExpression CurrentExpression => _currentExpression;

        // ========================= PUBLIC METHODS ========================

        public void Initialize(CarEyesSheetSO sheet, int seed)
        {
            _sheet = sheet;
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }

            Random.State previous = Random.state;
            Random.InitState(seed);
            _nextBlinkTime = Random.Range(0.4f, 3f);
            Random.state = previous;

            SetClip(CarEyeExpression.Open);
        }

        public void SetVisible(bool visible)
        {
            if (_visible == visible)
            {
                return;
            }

            _visible = visible;
            _spriteRenderer.enabled = visible;
        }

        public void PlayExpression(CarEyeExpression expression, float holdSeconds)
        {
            _heldExpression = expression;
            _holdTimer = holdSeconds;
            SetClip(expression);
        }

        public void HoldExpression(CarEyeExpression expression)
        {
            if (_holdTimer > 0.05f && _heldExpression == expression)
            {
                return;
            }

            PlayExpression(expression, 0.1f);
        }

        public void ResetState()
        {
            _holdTimer = 0f;
            _clipTime = 0f;
            SetClip(CarEyeExpression.Open);
        }

        public void Tick(float deltaTime, float steerDegrees)
        {
            if (!_visible || _sheet == null || _currentClip == null)
            {
                return;
            }

            _clipTime += deltaTime;

            if (_holdTimer > 0f)
            {
                _holdTimer -= deltaTime;
                if (_holdTimer <= 0f)
                {
                    SetClip(CarEyeExpression.Open);
                }
            }
            else
            {
                UpdateAmbientExpression(deltaTime, steerDegrees);
            }

            ApplyFrame();
        }

        // ========================= PRIVATE METHODS =======================

        private void UpdateAmbientExpression(float deltaTime, float steerDegrees)
        {
            if (_currentExpression == CarEyeExpression.Blink)
            {
                if (IsClipFinished())
                {
                    SetClip(CarEyeExpression.Open);
                }

                return;
            }

            _nextBlinkTime -= deltaTime;
            if (_nextBlinkTime <= 0f)
            {
                Vector2 range = _sheet.BlinkIntervalRange;
                _nextBlinkTime = Random.Range(range.x, range.y);
                SetClip(CarEyeExpression.Blink);
                return;
            }

            CarEyeExpression lookExpression = CarEyeExpression.Open;
            if (steerDegrees > LOOK_THRESHOLD_DEGREES)
            {
                lookExpression = CarEyeExpression.LookRight;
            }
            else if (steerDegrees < -LOOK_THRESHOLD_DEGREES)
            {
                lookExpression = CarEyeExpression.LookLeft;
            }

            if (lookExpression != _currentExpression)
            {
                SetClip(lookExpression);
            }
        }

        private void SetClip(CarEyeExpression expression)
        {
            _currentExpression = expression;
            _clipTime = 0f;
            _currentClip = _sheet != null ? _sheet.GetClip(expression) : null;
            ApplyFrame();
        }

        private bool IsClipFinished()
        {
            if (_currentClip == null || _currentClip.Frames.Length == 0)
            {
                return true;
            }

            float duration = _currentClip.Frames.Length / Mathf.Max(1f, _currentClip.FramesPerSecond);
            return _clipTime >= duration;
        }

        private void ApplyFrame()
        {
            if (_currentClip == null || _currentClip.Frames.Length == 0 || _spriteRenderer == null)
            {
                return;
            }

            int frameCount = _currentClip.Frames.Length;
            int frame = Mathf.FloorToInt(_clipTime * _currentClip.FramesPerSecond);
            frame = _currentClip.Loop ? frame % frameCount : Mathf.Min(frame, frameCount - 1);

            Sprite sprite = _currentClip.Frames[frame];
            if (_spriteRenderer.sprite != sprite)
            {
                _spriteRenderer.sprite = sprite;
            }
        }
    }
}
