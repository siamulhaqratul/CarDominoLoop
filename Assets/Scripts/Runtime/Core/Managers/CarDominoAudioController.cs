using System.Collections;
#if !UNITY_WEBGL && (UNITY_EDITOR || UNITY_ANDROID || UNITY_IOS)
using CandyCoded.HapticFeedback;
#endif
using UnityEngine;

namespace CarDominoLoop
{
    public class CarDominoAudioController : RTObject
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private AudioClip _singleLaunchClip;
        [SerializeField] private AudioClip _linkedLaunchClip;
        [SerializeField] private AudioClip _popOutClip;
        [SerializeField] private AudioClip _mysteryRevealClip;
        [SerializeField] private AudioClip _powerupUnlockClip;
        [SerializeField] private AudioClip _carEnterClip;
        [SerializeField] private AudioClip _laneClearClip;
        [SerializeField] private AudioClip _blockedClip;
        [SerializeField] private AudioClip _winClip;
        [SerializeField] private AudioClip _loseClip;
        [SerializeField] private AudioClip _bgmClip;
        [SerializeField] private AudioClip _uiClickClip;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private AudioSource _pitchedSfxSource;

        // ======================= UNITY CALLBACKS =========================

        public override void Awake()
        {
            base.Awake();
            _pitchedSfxSource = gameObject.AddComponent<AudioSource>();
            _pitchedSfxSource.playOnAwake = false;
            _pitchedSfxSource.loop = false;
        }

        public override void OnEnable()
        {
            base.OnEnable();
            UIButtonSound.OnAnyButtonClicked += PlayUiClick;
        }

        public override void OnDisable()
        {
            base.OnDisable();
            UIButtonSound.OnAnyButtonClicked -= PlayUiClick;
        }

        public override void Start()
        {
            base.Start();
            LoadFallbackClipsIfNeeded();

            if (audioManager != null && _bgmClip != null)
            {
                audioManager.backgroundClip = _bgmClip;
                audioManager.successClip = _winClip;
                audioManager.failClip = _loseClip;
                audioManager.PlayThisMusicEffect(_bgmClip);
            }
        }

        // ========================= PUBLIC METHODS ========================

        public void PlayUiClick()
        {
            PlayClip(_uiClickClip, true);
            TriggerLightHaptic();
        }

        public void PlayTapLaunch(bool isLinked)
        {
            PlayClip(isLinked ? _linkedLaunchClip : _singleLaunchClip, true);
            if (isLinked)
            {
                TriggerHapticPattern(1, 0.038f, 2);
            }
            else
            {
                TriggerLightHaptic();
            }
        }

        public void PlayPopOut()
        {
            PlayClip(_popOutClip, true);
            TriggerLightHaptic();
        }

        public void PlayMysteryReveal()
        {
            PlayClip(_mysteryRevealClip, true);
            TriggerMediumHaptic();
        }

        public void PlayPowerupOrUnlock()
        {
            PlayClip(_powerupUnlockClip, true);
            TriggerHapticPattern(2, 0.036f, 3);
        }

        public void PlayCarEnter(int comboCount)
        {
            if (IsSoundEnabled() && _carEnterClip != null)
            {
                float pitch = Mathf.Pow(1.08f, Mathf.Min(comboCount, 7));
                _pitchedSfxSource.pitch = pitch;
                _pitchedSfxSource.PlayOneShot(_carEnterClip, 0.85f);
            }

            TriggerLightHaptic();
        }

        public void PlayLaneClear(int comboCount)
        {
            if (IsSoundEnabled() && _laneClearClip != null)
            {
                float pitch = Mathf.Pow(1.06f, Mathf.Min(comboCount, 6));
                _pitchedSfxSource.pitch = pitch;
                _pitchedSfxSource.PlayOneShot(_laneClearClip, 0.95f);
            }

            TriggerMediumHaptic();
        }

        public void PlayBlockedTap()
        {
            PlayClip(_blockedClip, true);
            TriggerHapticPattern(2, 0.052f, 2);
        }

        public void PlayWin()
        {
            PlayClip(_winClip, true);
            TriggerHeavyHaptic();
        }

        public void PlayLose()
        {
            PlayClip(_loseClip, true);
            TriggerHeavyHaptic();
        }

        public void SetSoundEnabled(bool enabled)
        {
            if (gameplayData != null && gameplayData.GameSettingData != null)
            {
                gameplayData.GameSettingData.isSoundEffectOn = enabled;
            }

            if (audioManager != null)
            {
                audioManager.OnChangeSoundSettings(enabled);
            }

            if (rtManager != null)
            {
                rtManager.SaveGame();
            }
        }

        public void SetMusicEnabled(bool enabled)
        {
            if (gameplayData != null && gameplayData.GameSettingData != null)
            {
                gameplayData.GameSettingData.isBackgroundMusicOn = enabled;
            }

            if (audioManager != null)
            {
                if (enabled && _bgmClip != null)
                {
                    audioManager.PlayThisMusicEffect(_bgmClip);
                }
                else
                {
                    audioManager.OnChangeMusicSettings(enabled);
                }
            }

            if (rtManager != null)
            {
                rtManager.SaveGame();
            }
        }

        public void SetHapticsEnabled(bool enabled)
        {
            if (gameplayData != null && gameplayData.GameSettingData != null)
            {
                gameplayData.GameSettingData.isHapticOn = enabled;
            }

            if (rtManager != null)
            {
                rtManager.SaveGame();
            }
        }

        public bool IsSoundEnabled()
        {
            return gameplayData == null || gameplayData.GameSettingData == null || gameplayData.GameSettingData.isSoundEffectOn;
        }

        public bool IsMusicEnabled()
        {
            return gameplayData == null || gameplayData.GameSettingData == null || gameplayData.GameSettingData.isBackgroundMusicOn;
        }

        public bool IsHapticsEnabled()
        {
            return gameplayData == null || gameplayData.GameSettingData == null || gameplayData.GameSettingData.isHapticOn;
        }

        // ========================= PRIVATE METHODS =======================

        private void PlayClip(AudioClip clip, bool instant)
        {
            if (clip == null || !IsSoundEnabled())
            {
                return;
            }

            if (audioManager != null)
            {
                audioManager.PlayThisSoundEffect(clip, instant);
            }
            else if (_pitchedSfxSource != null)
            {
                _pitchedSfxSource.pitch = 1f;
                _pitchedSfxSource.PlayOneShot(clip);
            }
        }

        private void LoadFallbackClipsIfNeeded()
        {
            if (_singleLaunchClip == null) _singleLaunchClip = Resources.Load<AudioClip>("Audio/sfx_launch_single");
            if (_linkedLaunchClip == null) _linkedLaunchClip = Resources.Load<AudioClip>("Audio/sfx_launch_linked");
            if (_popOutClip == null) _popOutClip = Resources.Load<AudioClip>("Audio/sfx_pop_out");
            if (_mysteryRevealClip == null) _mysteryRevealClip = Resources.Load<AudioClip>("Audio/sfx_mystery_reveal");
            if (_powerupUnlockClip == null) _powerupUnlockClip = Resources.Load<AudioClip>("Audio/sfx_powerup_unlock");
            if (_carEnterClip == null) _carEnterClip = Resources.Load<AudioClip>("Audio/sfx_car_enter");
            if (_laneClearClip == null) _laneClearClip = Resources.Load<AudioClip>("Audio/sfx_lane_clear");
            if (_blockedClip == null) _blockedClip = Resources.Load<AudioClip>("Audio/sfx_blocked");
            if (_winClip == null) _winClip = Resources.Load<AudioClip>("Audio/sfx_win");
            if (_loseClip == null) _loseClip = Resources.Load<AudioClip>("Audio/sfx_lose");
            if (_bgmClip == null) _bgmClip = Resources.Load<AudioClip>("Audio/bgm_venetian_loop");
            if (_uiClickClip == null) _uiClickClip = Resources.Load<AudioClip>("Audio/sfx_ui_click");
        }

        private void TriggerLightHaptic()
        {
#if !UNITY_WEBGL && (UNITY_EDITOR || UNITY_ANDROID || UNITY_IOS)
            if (IsHapticsEnabled()) HapticFeedback.LightFeedback();
#endif
        }

        private void TriggerMediumHaptic()
        {
#if !UNITY_WEBGL && (UNITY_EDITOR || UNITY_ANDROID || UNITY_IOS)
            if (IsHapticsEnabled()) HapticFeedback.MediumFeedback();
#endif
        }

        private void TriggerHeavyHaptic()
        {
#if !UNITY_WEBGL && (UNITY_EDITOR || UNITY_ANDROID || UNITY_IOS)
            if (IsHapticsEnabled()) HapticFeedback.HeavyFeedback();
#endif
        }

        private void TriggerHapticPattern(int style, float interval, int count)
        {
            if (!IsHapticsEnabled())
            {
                return;
            }

#if !UNITY_WEBGL && (UNITY_EDITOR || UNITY_ANDROID || UNITY_IOS)
            StartCoroutine(HapticPulseRoutine(style, interval, count));
#endif
        }

        private IEnumerator HapticPulseRoutine(int style, float interval, int count)
        {
            for (int i = 0; i < count; i++)
            {
#if !UNITY_WEBGL && (UNITY_EDITOR || UNITY_ANDROID || UNITY_IOS)
                if (style == 1) HapticFeedback.LightFeedback();
                else if (style == 2) HapticFeedback.MediumFeedback();
                else HapticFeedback.HeavyFeedback();
#endif

                if (i < count - 1)
                {
                    yield return new WaitForSecondsRealtime(interval);
                }
            }
        }
    }
}
