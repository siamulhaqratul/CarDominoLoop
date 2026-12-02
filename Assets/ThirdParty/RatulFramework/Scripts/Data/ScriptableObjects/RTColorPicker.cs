using System;
using System.Collections.Generic;

using Sirenix.OdinInspector;

using UnityEngine;

[Serializable]
public class RTColorPicker
{
    [HideInPlayMode]
    [ValueDropdown(nameof(GetColorNames))]
    public string colorName = "Select A Color";

    private IEnumerable<string> GetColorNames()
    {
        return Resources.Load<RTColorSO>("RTColorSO").GetAllColorNames();
    }
}
