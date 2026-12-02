using UnityEngine;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityExt;
using System.Linq;
using UnityEngine.SceneManagement;
using System;
using Sirenix.Utilities;

namespace ManagerPooling
{
    public enum SceneType
    {
        OnceLoad, DontDestroy
    }

    public class PoolManager : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================
        private const string DUPLICATE_NAME_TITLE = "Duplicate Name";

        // ======================= STATIC FIELDS ==========================
        private static PoolManager _instance = null;

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [ReadOnly, SerializeField, InlineEditor] private PoolDataHolderSO _poolDataHolderSO;
        [DisableInPlayMode]
        [SerializeField] private SceneType _typeLoad;

        [DisableInPlayMode]
        [ShowIf(nameof(_typeLoad), SceneType.OnceLoad), SerializeField]
        private bool _shouldInitializeAllPools = true;

        [ShowIf(nameof(ShouldShowSceneList)), SerializeField, InlineEditor, Searchable]
        [InfoBox("Sorted Alphabetically")]
        [OnValueChanged(nameof(CheckSceneList), true)]
        [DisableInPlayMode]
        private List<DataForPoolSO> _scenePoolList;


        [HideIf(nameof(ShouldShowSceneList))]
        [InfoBox("Sorted Alphabetically")]
        [OnValueChanged(nameof(InitializeList), true)]
        [ListDrawerSettings(IsReadOnly = true)]
        [SerializeField, InlineEditor, Searchable]
        [DisableInPlayMode]
        [PropertySpace(SpaceBefore = 0, SpaceAfter = 10)]
        private List<DataForPoolSO> _allPoolListShow;

        [HideIfGroup("Pop", Condition = nameof(IsOnRuntime))]

        [FoldoutGroup("Pop/Debug")]
        [InfoBox("Check children of this transform")]
        /// <summary>
        /// If enabled, displays the current spawn count on each pool's parent GameObject in the hierarchy for debugging purposes.
        /// </summary>
        [Header("Show Spwan Count On Each PoolParent")]
        [SerializeField, PropertyOrder(1)] private bool _showSpwanCount;

        // =================== PRIVATE/PROTECTED FIELDS ====================
        private Dictionary<GameObject, int> _objectIdMap = new Dictionary<GameObject, int>();
        private Dictionary<int, Pool> _allPools = new Dictionary<int, Pool>();
        private Transform _transform;

        public SceneType TypeLoad => _typeLoad;

        // =========================== PROPERTIES ==========================
        public static PoolManager Instance => _instance;

        // ======================= UNITY CALLBACKS =========================
        private void Awake()
        {

            _showSpwanCount = false;
            SetTypeManager();
            _transform = transform;
            InitializeList();
        }
        private void SetTypeManager()
        {
            if (_instance == null)
            {
                _instance = this;
            }
            else
            {
                Destroy(gameObject);
            }

            switch (_typeLoad)
            {
                case SceneType.OnceLoad: { break; }
                case SceneType.DontDestroy:
                    {
                        DontDestroyOnLoad(this);
                        break;
                    }
            }
        }

        private void Start()
        {
            _poolDataHolderSO.CheckIfAnyPrefabNullOrDuplicate();
            CreateObjectPool();

            void CreateObjectPool()
            {
                List<DataForPoolSO> listToSpawnObjects = new();
                if (ShouldShowSceneList())
                {
                    listToSpawnObjects.AddRange(_scenePoolList);
                }
                else
                {
                    listToSpawnObjects.AddRange(_poolDataHolderSO.DataForPools);
                }
                listToSpawnObjects.Sort((a, b) => string.Compare(a != null ? a.name : string.Empty, b != null ? b.name : string.Empty, System.StringComparison.OrdinalIgnoreCase));

                for (int i = 0; i < listToSpawnObjects.Count; i++)
                {
                    DataForPoolSO data = listToSpawnObjects[i];

                    PoolInstaller(data);
                }
            }
        }

        // ========================= PUBLIC METHODS ========================
        private Pool PoolInstaller(DataForPoolSO dataForPool)
        {
            GameObject prefab = dataForPool.Prefab;
            int size = dataForPool.NumPreparedObjects;
            int id = dataForPool.IdGroup;

            var rootTransform = new GameObject();
            rootTransform.name = dataForPool.name + " Pool";
            rootTransform.transform.SetParent(_transform);

            var pool = new Pool(id, prefab, size, rootTransform.transform, _objectIdMap, _showSpwanCount);
            _allPools.Add(id, pool);

            return pool;
        }

        /// <summary>
        /// Spawns a <see cref="GameObject"/> from the pool based on the provided <paramref name="dataForPool"/>.
        /// If the pool for the specified data does not exist, it attempts to initialize it and retry spawning.
        /// Handles error reporting and validation for the provided data.
        /// </summary>
        /// <param name="dataForPool">
        /// The <see cref="DataForPoolSO"/> containing information about the pool and prefab to spawn.
        /// </param>
        /// <returns>
        /// The spawned <see cref="GameObject"/> if successful; otherwise, <c>null</c>.
        /// </returns>
        public GameObject SpawnObject(DataForPoolSO dataForPool)
        {
            if (dataForPool == null)
            {
#if UNITY_EDITOR
                Debug.LogError("Datapool SO is null");
#endif
                return null;
            }
            if (_allPools.TryGetValue(dataForPool.IdGroup, out var pool))
            {
                var objectFromPool = pool.GetFromPool();
                return objectFromPool;
            }
            else
            {

                if (dataForPool.Prefab != null && dataForPool.IsDataPoolNameCorrect == true)
                {
                    Pool tempPool = PoolInstaller(dataForPool);
#if UNITY_EDITOR
                    if (ShouldShowSceneList())
                    {
                        _scenePoolList.Add(dataForPool);
                    }

                    UnityEditor.EditorUtility.DisplayDialog(
                      "Item Not Initialized",
                      $"{dataForPool} not initialized. \nIt was not added in Scene Pool list. \nAdd it kindly",
                      "OK"
                              );
#endif
                    return tempPool.GetFromPool();
                }
                else
                {
#if UNITY_EDITOR
                    Debug.LogError("Not Proper item");
                    UnityEditor.EditorUtility.DisplayDialog(
                        "Item Not Proper",
                        $"DataPoolSO {dataForPool} not correct",
                        "OK"
                    );
#endif
                    return null;
                }

            }
        }


        /// <summary>
        /// Returns a <see cref="GameObject"/> to its associated pool.
        /// If the object is not tracked by any pool, it is destroyed and an error is reported.
        /// </summary>
        /// <param name="item">The <see cref="GameObject"/> to return to the pool.</param>
        public void BackToPool(GameObject item)
        {
            if (item == null)
            {
#if UNITY_EDITOR
                Debug.LogError("Gameobject item is null. You are trying to back it to pool");
#endif
                return;
            }
            if (_objectIdMap.TryGetValue(item, out int key))
            {
                _allPools[key].BackToPool(item);
            }
            else
            {
#if UNITY_EDITOR
                Debug.LogError("Object Not Initialized");
                UnityEditor.EditorUtility.DisplayDialog(
                    "Item Not Initialized",
                    $"Gameobject {item.name} not initialized in Pool",
                    "OK"
                );
#endif
                Destroy(item);
            }
        }


        /// <summary>
        /// Returns all currently tracked pooled objects back to their respective pools.
        /// </summary>
        public void LoadAllPoolObjectsBackToPool()
        {
            foreach (var item in _objectIdMap) // dictionary loop
            {
                if (null == item.Key) // null check
                {
                    continue;
                }

                var poolId = item.Value;

                if (true == _allPools.TryGetValue(poolId, out var pool))
                {
                    pool.BackToPool(item.Key);
                }
            }
        }


        // ======================================================================
        // ======================================================================
        // ======================================================================
        // ========================= EDITOR =====================================
        // ======================================================================
        // ======================================================================
        // ======================================================================


        [OnInspectorInit]
        private void InitializeList()
        {
            _allPoolListShow.Clear();
            //_scenePoolList.RemoveAll(item => item == null || item.Equals(null));
            _scenePoolList.ExRemoveNullsOnIt();
            _poolDataHolderSO.UpdateIDs();
            _allPoolListShow.AddRange(_poolDataHolderSO.DataForPools);
            _allPoolListShow.Sort((a, b) => string.Compare(a != null ? a.name : string.Empty, b != null ? b.name : string.Empty, System.StringComparison.OrdinalIgnoreCase));
        }

        private void CheckSceneList()
        {
            _scenePoolList.ExRemoveNullsOnIt();
            var wrongItems = new List<string>();

#if UNITY_EDITOR
            var nameSet = new HashSet<DataForPoolSO>();
            var duplicates = new List<string>();

            foreach (var data in _scenePoolList)
            {
                if (data == null) continue;
                if (!nameSet.Add(data))
                {
                    duplicates.Add(data.name);
                }
            }

            if (duplicates.Count > 0)
            {
                string duplicateNames = string.Join(", ", duplicates.Distinct());
                UnityEditor.EditorUtility.DisplayDialog(
                    DUPLICATE_NAME_TITLE,
                    $"DataPool have duplicates in the Scene Pool List:\n\n{duplicateNames}\n\nThey have been removed",
                    "OK"
                );
            }
#endif

            _scenePoolList.ExRemoveDuplicates();
            _scenePoolList.Sort((a, b) => string.Compare(a != null ? a.name : string.Empty, b != null ? b.name : string.Empty, System.StringComparison.OrdinalIgnoreCase));

            foreach (var data in _scenePoolList)
            {
                if (data == null) continue;
                if (data.IsDataPoolNameCorrect == false)
                {
                    wrongItems.Add(data.name);
                }
            }

            if (wrongItems.Count > 0)
            {
                string wrongNames = string.Join(", ", wrongItems.Distinct());
#if UNITY_EDITOR
                UnityEditor.EditorUtility.DisplayDialog(
                    DUPLICATE_NAME_TITLE,
                    $"DataPool have wrongly named items in the Scene Pool List, as they are duplicate names of previously existing SO:\n\n{wrongNames}\n\nPlease change the name of your SO(s).",
                    "OK"
                );
#endif
                _scenePoolList.ExForEachSafe(x => { if (x.IsDataPoolNameCorrect == false) { _scenePoolList.Remove(x); } });
            }
        }

        //[ShowIf(nameof(ShouldShowSceneList))]
        [Button(ButtonSizes.Large)]
        [DisableInPlayMode]
        [PropertySpace(SpaceBefore = 10, SpaceAfter = 10)]
        [ShowIf(nameof(ShouldShowSceneList))]
        private void AddPoolsFromSceneInList()
        {
#if UNITY_EDITOR
            var found = new HashSet<DataForPoolSO>();
            var monoBehaviours = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true);
            foreach (var monoBehaviour in monoBehaviours)
            {
                if (monoBehaviour == null) continue;
                if (monoBehaviour == this) continue;

                var serializedObject = new UnityEditor.SerializedObject(monoBehaviour);
                var property = serializedObject.GetIterator();
                bool enterChildren = true;
                while (property.NextVisible(enterChildren))
                {
                    enterChildren = false;
                    if (property.propertyType == UnityEditor.SerializedPropertyType.ObjectReference)
                    {
                        var obj = property.objectReferenceValue as DataForPoolSO;
                        if (obj != null)
                        {
                            found.Add(obj);
                        }
                    }
                }
            }

            if (_scenePoolList == null)
                _scenePoolList = new List<DataForPoolSO>();
            else
                _scenePoolList.Clear();

            _scenePoolList.AddRange(found);
            _scenePoolList.Sort((a, b) => string.Compare(a != null ? a.name : string.Empty, b != null ? b.name : string.Empty, System.StringComparison.OrdinalIgnoreCase));
            UnityEditor.EditorUtility.SetDirty(this);
#else
            Debug.LogWarning("AddPoolsFromSceneInList is only available in the Unity Editor.");
#endif
        }

        private bool ShouldShowSceneList()
        {
            return _typeLoad == (SceneType.OnceLoad) && _shouldInitializeAllPools == false;
        }



        private void OnEnable()
        {
            if (_typeLoad == SceneType.DontDestroy)
            {
                SceneManager.sceneUnloaded += OnSceneUnloaded;
                //SceneManager.sceneLoaded += OnSceneLoaded;
            }

        }



        private void OnDisable()
        {
            if (_typeLoad == SceneType.DontDestroy)
            {
                SceneManager.sceneUnloaded -= OnSceneUnloaded;
                //SceneManager.sceneLoaded -= OnSceneLoaded;
            }

        }

        private void OnSceneUnloaded(Scene scene)
        {
            // Find all objects tracked by the pool that were in this scene
            var objectsToRemove = _objectIdMap.Keys
                .Where(obj => obj == null || obj.Equals(null) || obj.scene == scene)
                .ToList();

            foreach (var obj in objectsToRemove)
            {
                // Make sure pool knows about the cleanup
                if (obj != null && _objectIdMap.TryGetValue(obj, out var poolId))
                {
                    if (_allPools.TryGetValue(poolId, out var pool))
                    {
                        pool.ObjectsInPool.Remove(obj);
                    }
                }

                // Remove from master map
                _objectIdMap.Remove(obj);
            }
        }

        private bool IsOnRuntime()
        {
            return Application.isPlaying;
        }
    }

}








