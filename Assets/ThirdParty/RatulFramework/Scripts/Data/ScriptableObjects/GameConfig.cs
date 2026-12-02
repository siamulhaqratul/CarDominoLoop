using Sirenix.OdinInspector;

using UnityEngine;

[CreateAssetMenu(fileName = "GameConfig_", menuName = "RatulFramework/SO/Game Config")]
public class GameConfig : ScriptableObject
{
    [Title("Game Over Properties")]
    public float gameoverSpeedValue = 1.75f;
    public float gameoverSpeedTime = 1.5f;
}
