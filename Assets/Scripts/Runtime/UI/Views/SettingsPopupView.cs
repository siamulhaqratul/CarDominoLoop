using System;
using UnityEngine;
using UnityEngine.UI;

namespace CarDominoLoop
{
    public class SettingsPopupView : PopupView
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [Header("Settings Content")]
        [SerializeField] private SettingsToggleView _musicToggle;
        [SerializeField] private SettingsToggleView _soundToggle;
        [SerializeField] private SettingsToggleView _hapticsToggle;
        [SerializeField] private Button _restartButton;

        // ============================ EVENTS =============================

        public event Action OnMusicToggleClicked;
        public event Action OnSoundToggleClicked;
        public event Action OnHapticsToggleClicked;
        public event Action OnRestartClicked;

        // ======================= UNITY CALLBACKS =========================

        protected override void Awake()
        {
            base.Awake();
            _musicToggle.OnClicked += () => OnMusicToggleClicked?.Invoke();
            _soundToggle.OnClicked += () => OnSoundToggleClicked?.Invoke();
            _hapticsToggle.OnClicked += () => OnHapticsToggleClicked?.Invoke();
            _restartButton.onClick.AddListener(HandleRestart);
        }

        // ========================= PUBLIC METHODS ========================

        public void SetStates(bool musicOn, bool soundOn, bool hapticsOn)
        {
            _musicToggle.SetOn(musicOn);
            _soundToggle.SetOn(soundOn);
            _hapticsToggle.SetOn(hapticsOn);
        }

        // ========================= PRIVATE METHODS =======================

        private void HandleRestart()
        {
            Hide();
            OnRestartClicked?.Invoke();
        }
    }
}
