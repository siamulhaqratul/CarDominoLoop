using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CubePool : MonoBehaviour,IPoolable
{
    public void OnReturnToPool()
    {
        Debug.Log("Cube returned to pool");
    }

    public void OnSpawnFromPool()
    {
        Debug.Log("Cube spawned from pool");
    }
}
