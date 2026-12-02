using System;
using System.Collections.Generic;
using System.Linq;

using Sirenix.OdinInspector;

using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "RTColorSO", menuName = "RatulFramework/SO/RTColorSO", order = ConstantManager.RTColorSOOrder)]
public class RTColorSO : ScriptableObject
{
    [OnValueChanged(nameof(SetIndexes))]
    public List<RTColorData> rtColorsData;

    private void SetIndexes()
    {
        for (int i = 0; i < rtColorsData.Count; i++)
        {
            rtColorsData[i].SetIndex(i);
        }
    }

    public RTColorData GetCentralColorData()
    {
        return new RTColorData()
        {
            colorName = "Any Color Supported",
            color = Color.white
        };
    }

    public IEnumerable<string> GetAllColorNames()
    {
        return rtColorsData.Select(x => x.colorName).ToArray();
    }

    public RTColorData GetCentralColorData(string colorType)
    {
        return rtColorsData.FirstOrDefault(x => x.colorName.Equals(colorType));
    }

    public RTColorData GetCentralColorData(int colorIndex)
    {
        return rtColorsData.FirstOrDefault(x => x.ColorIndex.Equals(colorIndex));
    }
}

[Serializable]
public class OutlineConfig
{
    public bool enabled = true;
    public Outline.Mode outlineMode = Outline.Mode.OutlineVisible;
    public Color outlineColor = Color.black;
    public float outlineWidth = 4f;

    public OutlineConfig() { }

    public OutlineConfig(Color color, float width = 4f, Outline.Mode mode = Outline.Mode.OutlineVisible, bool enabled = true)
    {
        this.outlineColor = color;
        this.outlineWidth = width;
        this.outlineMode = mode;
        this.enabled = enabled;
    }
}

[Serializable]
public class RTColorData
{
    [FoldoutGroup("$colorName", expanded: false)]
    public string colorName;
    [FoldoutGroup("$colorName")]
    public Color color = new Color(1, 1, 1, 1);
    [FoldoutGroup("$colorName")]
    [ReadOnly][SerializeField] int colorIndex = 0;
    [FoldoutGroup("$colorName")]
    public int ColorIndex => colorIndex;

    [FoldoutGroup("$colorName/Tray")]
    [FormerlySerializedAs("outsideMaterial")]
    public Material boxSide;
    [FoldoutGroup("$colorName/Tray")]
    [FormerlySerializedAs("mainMaterial")]
    public Material boxTop;
    [FoldoutGroup("$colorName/Tray")]
    [FormerlySerializedAs("insideMaterial")]
    public Material hole;
    [FoldoutGroup("$colorName/Tray")]
    public OutlineConfig trayOutline = new OutlineConfig();

    [FoldoutGroup("$colorName/Ball")]
    public Material ballMat;
    [FoldoutGroup("$colorName/Ball")]
    public OutlineConfig ballOutline = new OutlineConfig();

    public void SetIndex(int index)
    {
        colorIndex = index;
    }
}
