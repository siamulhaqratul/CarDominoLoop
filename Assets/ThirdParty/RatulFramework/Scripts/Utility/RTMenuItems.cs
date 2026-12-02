#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static class RTMenuItems
{

    [MenuItem("RTTools/Delete Gameplay Data", false, 0)]
    public static void DeleteBinaryData()
    {
        PlayerPrefs.DeleteAll();
        string[] allfiles = Directory.GetFiles($"{Application.persistentDataPath}", "*.*", SearchOption.AllDirectories);
        for (int i = 0; i < allfiles.Length; i++)
        {
            File.Delete(allfiles[i]);
        }
        Debug.LogError($"All Gameplay Data Deleted <Color=yellow>Successfully</Color>");
    }
}
#endif