using TMPro;
using UnityEngine;

namespace CarDominoLoop
{
    public class CarUnit : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================

        private const float FLASH_THRESHOLD = 0.02f;
        private const float FLASH_INTENSITY = 0.9f;
        private const float HAPPY_HOLD_SECONDS = 2f;
        private const float SURPRISED_HOLD_SECONDS = 0.8f;
        private const float LAUNCH_RIM_PULSE_SPEED = 4.5f;
        private const float LAUNCH_RIM_PULSE_SCALE = 0.045f;

        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private Transform _modelRoot;
        [SerializeField] private Renderer[] _paintRenderers = new Renderer[0];
        [SerializeField] private CarMotionAnimator _motion;
        [SerializeField] private CarEyesAnimator _eyes;
        [SerializeField] private TextMeshPro _mysteryText;
        [SerializeField] private GameObject _launchRim;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private CarVisualConfigSO _config;
        private CarColorPaletteSO _palette;
        private MaterialPropertyBlock _flashBlock;
        private MaterialPropertyBlock _launchRimBlock;
        private Renderer _launchRimRenderer;
        private Vector3 _launchRimBaseScale = Vector3.one;
        private Transform _cachedTransform;
        private Quaternion _mysteryTextRotation;

        private int _carId = -1;
        private bool _hasVisualKey;
        private CarColorType _visualKey;
        private bool _isMystery;
        private bool _showEyes = true;
        private bool _launchable = true;
        private bool _flashActive;
        private float _appliedScale = -1f;
        private CarViewContext _context = CarViewContext.None;

        // =========================== PROPERTIES ==========================

        public int CarId => _carId;
        public CarViewContext Context => _context;
        public CarEyesAnimator Eyes => _eyes;
        public CarMotionAnimator Motion => _motion;

        // ========================= PUBLIC METHODS ========================

        public void Initialize(CarVisualConfigSO config, CarColorPaletteSO palette, int seed)
        {
            _config = config;
            _palette = palette;
            _cachedTransform = transform;
            _flashBlock = new MaterialPropertyBlock();
            _launchRimBlock = new MaterialPropertyBlock();
            _mysteryTextRotation = Quaternion.Euler(90f, 0f, 0f);

            if (_motion != null)
            {
                _motion.Initialize(config.Motion, config.WheelRadius);
            }

            if (_eyes != null)
            {
                _eyes.Initialize(config.EyesSheet, seed);
            }

            if (_launchRim != null)
            {
                _launchRimRenderer = _launchRim.GetComponent<Renderer>();
                _launchRimBaseScale = _launchRim.transform.localScale;
                _launchRim.SetActive(false);
                _launchable = false;
            }

            if (_mysteryText != null)
            {
                _mysteryText.gameObject.SetActive(false);
            }
        }

        public void ResetForReuse()
        {
            _carId = -1;
            _context = CarViewContext.None;
            _hasVisualKey = false;
            _appliedScale = -1f;
            ClearFlash();
            if (_launchRim != null)
            {
                _launchRim.transform.localScale = _launchRimBaseScale;
                _launchRim.SetActive(false);
                _launchable = false;
            }

            if (_launchRimRenderer != null)
            {
                _launchRimRenderer.SetPropertyBlock(null);
            }
            if (_motion != null)
            {
                _motion.ResetMotion();
            }

            if (_eyes != null)
            {
                _eyes.ResetState();
            }
        }

        public void ConfigureState(
            int carId,
            CarColorType trueColor,
            bool isMystery,
            bool showEyes,
            bool launchable,
            float width,
            float length,
            float revealFlash,
            float time)
        {
            bool sameCar = carId == _carId;
            bool justRevealed = sameCar && _isMystery && !isMystery;
            _carId = carId;

            ApplyScale(_config.GetUniformScale(width, length));
            ApplyColor(isMystery ? CarColorType.Mystery : trueColor);
            ApplyFlash(isMystery ? CarColorType.Mystery : trueColor, revealFlash);
            ApplyMystery(isMystery);
            ApplyEyesVisible(showEyes);
            ApplyLaunchable(launchable, isMystery ? CarColorType.Mystery : trueColor, time);

            if (justRevealed)
            {
                if (_motion != null) _motion.Wiggle();
                if (_eyes != null) _eyes.PlayExpression(CarEyeExpression.Surprised, SURPRISED_HOLD_SECONDS);
            }
        }

        public void SetContext(CarViewContext context)
        {
            if (context == _context)
            {
                return;
            }

            CarViewContext previous = _context;
            _context = context;

            if (_motion == null || previous == CarViewContext.None)
            {
                return;
            }

            CarMotionSettings motion = _config.Motion;
            if (previous == CarViewContext.Queue && context == CarViewContext.Track)
            {
                _motion.PunchSquash(-motion.LaunchStretch);
            }
            else if (previous == CarViewContext.Track && context == CarViewContext.Column)
            {
                _motion.PunchSquash(motion.LandSquash);
            }
            else if (previous == CarViewContext.Column && context == CarViewContext.Track)
            {
                _motion.Hop(motion.HopVelocity);
                _motion.PunchSquash(-motion.PopSquash);
            }
            else if (context == CarViewContext.Exiting)
            {
                _motion.PunchSquash(-motion.LaunchStretch * 0.6f);
                if (_eyes != null) _eyes.PlayExpression(CarEyeExpression.Happy, HAPPY_HOLD_SECONDS);
            }
        }

        public void PlayExpression(CarEyeExpression expression, float holdSeconds)
        {
            if (_eyes != null)
            {
                _eyes.PlayExpression(expression, holdSeconds);
            }
        }

        public void HoldExpression(CarEyeExpression expression)
        {
            if (_eyes != null)
            {
                _eyes.HoldExpression(expression);
            }
        }

        public void TickVisuals(float deltaTime, bool idleEnabled)
        {
            if (_motion != null)
            {
                _motion.Tick(deltaTime, idleEnabled);
            }

            if (_eyes != null && _showEyes)
            {
                _eyes.Tick(deltaTime, _motion != null ? _motion.SteerAngle : 0f);
            }

            if (_isMystery && _mysteryText != null)
            {
                _mysteryText.transform.rotation = _mysteryTextRotation;
            }
        }

        // ========================= PRIVATE METHODS =======================

        private void ApplyScale(float scale)
        {
            if (Mathf.Abs(scale - _appliedScale) < 0.0001f)
            {
                return;
            }

            _appliedScale = scale;
            _cachedTransform.localScale = new Vector3(scale, scale, scale);
        }

        private void ApplyColor(CarColorType visualKey)
        {
            if (_hasVisualKey && visualKey == _visualKey)
            {
                return;
            }

            _hasVisualKey = true;
            _visualKey = visualKey;
            Material material = _config.GetColorMaterial(visualKey);
            if (material == null)
            {
                return;
            }

            for (int i = 0; i < _paintRenderers.Length; i++)
            {
                if (_paintRenderers[i] != null)
                {
                    _paintRenderers[i].sharedMaterial = material;
                }
            }
        }

        private void ApplyFlash(CarColorType visualKey, float revealFlash)
        {
            if (revealFlash > FLASH_THRESHOLD && _palette != null)
            {
                Color flash = _palette.GetSwatch(visualKey).TopHighlight * (revealFlash * FLASH_INTENSITY);
                _flashBlock.SetColor(FlashColorId, flash);
                for (int i = 0; i < _paintRenderers.Length; i++)
                {
                    if (_paintRenderers[i] != null)
                    {
                        _paintRenderers[i].SetPropertyBlock(_flashBlock);
                    }
                }

                _flashActive = true;
                return;
            }

            ClearFlash();
        }

        private void ClearFlash()
        {
            if (!_flashActive)
            {
                return;
            }

            _flashActive = false;
            for (int i = 0; i < _paintRenderers.Length; i++)
            {
                if (_paintRenderers[i] != null)
                {
                    _paintRenderers[i].SetPropertyBlock(null);
                }
            }
        }

        private void ApplyMystery(bool isMystery)
        {
            if (isMystery == _isMystery && _mysteryText != null && _mysteryText.gameObject.activeSelf == isMystery)
            {
                return;
            }

            _isMystery = isMystery;
            if (_mysteryText != null)
            {
                _mysteryText.gameObject.SetActive(isMystery);
            }
        }

        private void ApplyEyesVisible(bool showEyes)
        {
            if (_eyes == null || showEyes == _showEyes)
            {
                return;
            }

            _showEyes = showEyes;
            _eyes.SetVisible(showEyes);
        }

        private void ApplyLaunchable(bool launchable, CarColorType visualKey, float time)
        {
            if (_launchRim == null)
            {
                return;
            }

            if (launchable != _launchable)
            {
                _launchable = launchable;
                _launchRim.SetActive(launchable);
            }

            if (!launchable)
            {
                return;
            }

            float wave = 0.5f + 0.5f * Mathf.Sin(time * LAUNCH_RIM_PULSE_SPEED);
            float scalePulse = 1f + (wave - 0.5f) * 2f * LAUNCH_RIM_PULSE_SCALE;
            _launchRim.transform.localScale = _launchRimBaseScale * scalePulse;

            if (_launchRimRenderer != null && _palette != null)
            {
                CarColorSwatch swatch = _palette.GetSwatch(visualKey);
                Color baseTint = visualKey == CarColorType.Mystery
                    ? swatch.RimAccent
                    : Color.Lerp(swatch.TopHighlight, Color.white, 0.22f);
                Color pulsed = Color.Lerp(baseTint, Color.white, wave * 0.24f);
                pulsed.a = 1f;
                _launchRimBlock.SetColor(BaseColorId, pulsed);
                _launchRimRenderer.SetPropertyBlock(_launchRimBlock);
            }
        }
    }
}
