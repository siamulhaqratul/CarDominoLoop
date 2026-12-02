using UnityEngine;

[CreateAssetMenu(fileName = "LevelSO", menuName = "RatulFramework/SO/LevelSO", order = 1)]
public partial class RTLevelSO : ScriptableObject
{
    public RTLevelDifficulty difficulty_Type;

    public RTLevelSO ExtractData()
    {
        return ScriptableObject.Instantiate(this);
    }

    public void SaveSOChanges()
    {
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }
}
