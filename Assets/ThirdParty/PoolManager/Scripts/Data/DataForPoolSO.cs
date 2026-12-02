using System;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;

[CreateAssetMenu(fileName = "P_Mango", menuName = "Pool/New Pool Data SO", order = 0)]
public class DataForPoolSO : ScriptableObject
{
    // =========================== CONSTANTS ===========================

    private const int MIN_PREPARED_OBJECTS = 2;
    private const int DEFAULT_PREPARED_OBJECTS = 10;

    // ================= SERIALIZED FIELDS (INSPECTOR) =================

    [SerializeField, HideInInlineEditors, ReadOnly]
    private int _idGroup = 0;

    [InlineButton("RenamePrefab", "Rename"), PropertyTooltip("Rename Prfeab to SO name")]
    [SerializeField, Required, ShowIf(nameof(_isDataPoolNameCorrect)), AssetsOnly]
    [ValidateInput(nameof(CheckIfPrefabIsDuplicateInHolder))]
    [DisableInPlayMode]
    private GameObject _prefab = default;

    [SerializeField, MinValue(MIN_PREPARED_OBJECTS), ShowIf(nameof(_isDataPoolNameCorrect)), OnValueChanged(nameof(CheckNumOfPreparedObjects))]
    [DisableInPlayMode]
    private int _numPreparedObjects = DEFAULT_PREPARED_OBJECTS;

    [SerializeField, HideIf("@true")]
    private bool _isDataPoolNameCorrect = true;

    [InfoBox("Change The Name Of Your SO", InfoMessageType.Error)]
    [SerializeField, HideIf(nameof(_isDataPoolNameCorrect))]
    private string _changeTheName = "Change The Name Of Your SO";

    [SerializeField, ReadOnly, HideInInlineEditors]
    private PoolDataHolderSO _poolDataHolderSO;

    // =========================== PROPERTIES ==========================

    [PreviewField(50, ObjectFieldAlignment.Center), ShowInInspector, HideLabel, ReadOnly]
    private GameObject ObjectToPreview => _prefab;

    public int IdGroup => _idGroup;
    public GameObject Prefab => _prefab;
    public int NumPreparedObjects => _numPreparedObjects;
    internal bool IsDataPoolNameCorrect => _isDataPoolNameCorrect;

    // ========================= INITIALIZE METHODS ========================

#if UNITY_EDITOR
    [OnInspectorInit]
    private void OnEnable()
    {
        if (_poolDataHolderSO == null)
        {
            GetPoolHolder();
        }
        Init();

        void GetPoolHolder()
        {
            string[] guids = AssetDatabase.FindAssets("t:PoolDataHolderSO");
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            _poolDataHolderSO = AssetDatabase.LoadAssetAtPath<PoolDataHolderSO>(path);
        }
    }

    private void Init()
    {
        if (Application.isPlaying) return;
        AddSOFileToHolder();
    }
#endif

    // ======================= PUBLIC METHODS ========================

    internal void SetId(int index)
    {
        _idGroup = index;
        _isDataPoolNameCorrect = true;
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this); // mark SO dirty so Unity saves the change
#endif
    }

    // ======================= PRIVATE METHODS =======================

    private void AddSOFileToHolder()
    {
#if UNITY_EDITOR
        if (_poolDataHolderSO.AddDataOrCheckDataToList(this) == false)
        {
            if (_isDataPoolNameCorrect == false) return;
            _isDataPoolNameCorrect = false;
            UnityEditor.EditorUtility.DisplayDialog(
                "Duplicate Name",
                $"The DataPool '{name}' already exists with same name in Pool Data Holder'.\n\nPlease change the name of your SO.",
                "OK"
            );
        }
        else
        {
            _isDataPoolNameCorrect = true;
        }
        UnityEditor.EditorUtility.SetDirty(this); // mark SO dirty so Unity saves the change
#endif
    }

    private void RenamePrefab()
    {
#if UNITY_EDITOR
        string selectedName = name;
        if (_prefab.name.Equals(selectedName) == false)
        {
            RenameAsset(_prefab, selectedName);
        }
#endif
    }

    private bool CheckIfPrefabIsDuplicateInHolder(GameObject gameObject, ref string errorMessage)
    {
        if (PoolDataHolderSO.Instance.CheckIfPrefabHasDuplicateInList(this, out DataForPoolSO dataPoolThatHasPrefab))
        {
            errorMessage = $"Prefab already assigned to {dataPoolThatHasPrefab.name}";
            return false;
        }
        return true;
    }

    private void CheckNumOfPreparedObjects()
    {
        if (_numPreparedObjects < MIN_PREPARED_OBJECTS)
        {
            _numPreparedObjects = MIN_PREPARED_OBJECTS;
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this); // mark SO dirty so Unity saves the change
#endif
        }
    }

    private void RenameAsset(UnityEngine.Object objectToRename, string newName)
    {
#if UNITY_EDITOR
        string selectedName = newName;
        if (objectToRename.name.Equals(selectedName) == false)
        {
            string path = AssetDatabase.GetAssetPath(objectToRename);
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(path);
            objectToRename.name = selectedName;
            AssetDatabase.RenameAsset(path, $"{objectToRename.name}");
        }
#endif
    }
}
