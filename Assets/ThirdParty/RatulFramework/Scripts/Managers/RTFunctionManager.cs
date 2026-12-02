using System;
using System.Collections;
using UnityEngine;

public class RTFunctionManager : MonoBehaviour
{
    public void ExecuteAfterWaiting(float delay, Action action)
    {
        StartCoroutine(CallAfterWaiting(delay, action));
    }
    IEnumerator CallAfterWaiting(float delay, Action action)
    {
        yield return new WaitForSeconds(delay);

        action?.Invoke();
    }
}
