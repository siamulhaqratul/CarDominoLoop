using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "RTLevelSOHolder", menuName = "RatulFramework/SO/RTLevelSOHolder", order = 0)]
public class RTLevelSOHolder : ScriptableObject
{
    public List<ScriptableObject> levels;

    public ScriptableObject GetThisLevelSO(int index)
    {
        ScriptableObject result = null;

        if (index < levels.Count)
        {
            result = levels[index];
        }

        return result;
    }
}
