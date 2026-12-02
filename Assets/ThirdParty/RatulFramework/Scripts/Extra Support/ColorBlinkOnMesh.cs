using System;
using System.Collections.Generic;

using UnityEngine;

public class ColorBlinkOnMesh : RTObject
{
    public float speed = 5;

    List<MeshBlinkData> meshBlinkDatas = new();
    Color blinkStartColor, blinkEndColor, currentColor;
    bool isBlinking = false;

    void Update()
    {
        if (!isBlinking)
            return;

        float t = Mathf.PingPong(Time.time * speed, 1f);
        for (int i = 0; i < meshBlinkDatas.Count; i++)
        {
            currentColor = Color.Lerp(blinkStartColor, blinkEndColor, t);
            meshBlinkDatas[i].meshRenderer.materials[meshBlinkDatas[i].materialIndex].color = currentColor;
        }
    }

    public void SetBlinkingOn(List<MeshBlinkData> meshBlinkDatas, Color blinkStartColor, Color blinkEndColor, float speed = 5)
    {
        if (meshBlinkDatas.Count == 0) return;
        if (isBlinking == true) return;

        this.meshBlinkDatas = new(meshBlinkDatas);
        this.speed = speed < 1f ? 1f : speed;
        this.blinkStartColor = blinkStartColor;
        this.blinkEndColor = blinkEndColor;

        for (int i = 0; i < this.meshBlinkDatas.Count; i++)
        {
            this.meshBlinkDatas[i].SaveInitialColor();
        }
        isBlinking = true;
    }

    public void SetBlinkingOff()
    {
        for (int i = 0; i < meshBlinkDatas.Count; i++)
        {
            meshBlinkDatas[i].RestoreInitialColor();
        }
        isBlinking = false;
        meshBlinkDatas.Clear();
    }
}

[Serializable]
public class MeshBlinkData
{
    public MeshRenderer meshRenderer;
    public int materialIndex;

    Color initialColor;
    public Color InitialColor
    {
        get
        {
            return initialColor;
        }
    }

    public void SaveInitialColor()
    {
        if (meshRenderer != null && materialIndex < meshRenderer.materials.Length)
        {
            initialColor = meshRenderer.materials[materialIndex].color;
        }
    }

    public void RestoreInitialColor()
    {
        if (meshRenderer != null && materialIndex < meshRenderer.materials.Length)
        {
            meshRenderer.materials[materialIndex].color = InitialColor;
        }
    }

}
