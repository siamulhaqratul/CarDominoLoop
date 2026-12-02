using System;
using System.IO;
using UnityEngine;

public class HotkeyManager : RTObject
{
    float lastPauseValue = 1;

    private void Update()
    {
#if UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.R))
            rtManager.ReloadLevel();
        if (Input.GetKeyDown(KeyCode.W))
            rtManager.ChangeGameState(RTGameState.GAMEOVER, true);
        if (Input.GetKeyDown(KeyCode.L))
            rtManager.ChangeGameState(RTGameState.GAMEOVER, false);
        if (Input.GetKeyDown(KeyCode.P))
        {
            if (currentGameState.Equals(RTGameState.PAUSED))
            {
                rtManager.ChangeGameState(RTGameState.UNPAUSED);
            }
            else
            {
                rtManager.ChangeGameState(RTGameState.PAUSED);
            }
        }
        if (Input.GetKeyDown(KeyCode.Insert))
        {
            CaptureEditorGameViewScreenshot();
        }
#endif
    }

    void CaptureEditorGameViewScreenshot()
    {

#if UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.Insert))
        {
            string path = Application.dataPath;
            path = path.Replace("/Assets", "/Screenshots/");

            try
            {
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }
            }
            catch (IOException ex)
            {
                Debug.LogError(ex.Message);
            }
            var theTime = DateTime.Now.ToString("hh_mm_ss");
            var theDate = DateTime.Now.ToString("MM_dd_yyyy");
            path += "(Resolution:" + UnityEditor.UnityStats.screenRes + ")_(Date:" + theDate + ")_(Time:" + theTime + ").png";

            ScreenCapture.CaptureScreenshot(path, 1);
            Debug.LogError("Path: " + path);
        }
#endif
    }
}
