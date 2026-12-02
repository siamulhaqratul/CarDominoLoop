using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public enum DeviceTier { Low, High }

public class DevicePerformanceManager : RTObject
{
    [Header("URP Assets")]
    [SerializeField] private UniversalRenderPipelineAsset highEndURPAsset;
    [SerializeField] private UniversalRenderPipelineAsset lowEndURPAsset;

    public DeviceTier CurrentTier { get; private set; }

    public override void Awake()
    {
        base.Awake();

        //rtManager.devicePerformanceManager = this;
    }

    public override void Start()
    {
        base.Start();

        ApplyURPAsset(gameplayData.GameSettingData.hdMode ? DeviceTier.High : DeviceTier.Low);
    }

    public void ApplyURPAsset(DeviceTier tier)
    {
        var targetAsset = tier == DeviceTier.Low ? lowEndURPAsset : highEndURPAsset;

        if (targetAsset == null)
        {
            Debug.LogError($"[DevicePerformance] {tier} URP Asset is not assigned!");
            return;
        }

        GraphicsSettings.renderPipelineAsset = targetAsset;
        QualitySettings.renderPipeline = targetAsset;
        Debug.Log($"[DevicePerformance] URP Asset swapped to: {targetAsset.name} | RenderScale: {targetAsset.renderScale}");
    }
}
