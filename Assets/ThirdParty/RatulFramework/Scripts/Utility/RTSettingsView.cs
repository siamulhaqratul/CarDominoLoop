using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RTPopupController))]
public class RTSettingsView : RTObject
{
    [SerializeField] protected Button settingsButton;
    [SerializeField] protected Button restartButton;


    RTPopupController popupController;

    public override void Awake()
    {
        base.Awake();

        popupController = GetComponent<RTPopupController>();
        settingsButton.onClick.AddListener(OnPressSettingsButton);
        restartButton.onClick.AddListener(OnPressRestartButton);
    }

    private void OnPressRestartButton()
    {
        ReloadLevel();
    }

    private void OnPressSettingsButton()
    {
        popupController.Show_Popup(null, "Settings", string.Empty, "Restart");
    }
}
