using System.Collections.Generic;

using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class MeshBlink : RTObject
{
    public float speed = 5;

    public Color blinkStartColor, blinkEndColor;

    public List<int> materialIndexs;

    Color currentColor;
    bool isBlinking = false;
    MeshRenderer meshRenderer;

    List<Color> initialColors;
    public List<Color> InitialColors
    {
        get
        {
            return initialColors;
        }
    }

    public override void Awake()
    {
        base.Awake();

        meshRenderer = GetComponent<MeshRenderer>();
    }

    public void SaveInitialColor()
    {
        initialColors = new();
        for (int i = 0; i < materialIndexs.Count; i++)
        {
            if (meshRenderer != null && i < meshRenderer.materials.Length)
            {
                initialColors.Add(meshRenderer.materials[materialIndexs[i]].color);
            }
        }
    }

    public void RestoreInitialColor()
    {
        for (int i = 0; i < materialIndexs.Count; i++)
        {
            if (meshRenderer != null && i < meshRenderer.materials.Length)
            {
                meshRenderer.materials[materialIndexs[i]].color = InitialColors[i];
            }
        }
    }

    void FixedUpdate()
    {
        if (!isBlinking)
            return;

        float t = Mathf.PingPong(Time.time * speed, 1f);
        for (int i = 0; i < materialIndexs.Count; i++)
        {
            currentColor = Color.Lerp(blinkStartColor, blinkEndColor, t);
            meshRenderer.materials[materialIndexs[i]].color = currentColor;
        }
    }

    protected override void OnGameOverWarning(bool warningOn)
    {
        base.OnGameOverWarning(warningOn);

        if (warningOn)
        {
            if (!isBlinking)
            {
                SaveInitialColor();
                isBlinking = true;
            }
        }
        else
        {
            if (isBlinking)
            {
                RestoreInitialColor();
                isBlinking = false;
            }
        }
    }
}
