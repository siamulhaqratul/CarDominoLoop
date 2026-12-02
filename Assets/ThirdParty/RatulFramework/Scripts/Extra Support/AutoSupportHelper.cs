using UnityEngine;

class RTAutoSupportClass
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void OnBeforeSceneLoadRuntimeMethod()
    {
        GameObject.Instantiate(Resources.Load("RTTools") as GameObject).name = "RTTools";
    }
}
