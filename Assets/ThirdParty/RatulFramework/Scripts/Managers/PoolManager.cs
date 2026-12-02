using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.SceneManagement;

namespace RatulFramework.Utility
{
    public class PoolManager : MonoBehaviour
    {
        Dictionary<string, Queue<GameObject>> poolDictionary = new Dictionary<string, Queue<GameObject>>();
        int prePopulateCount = 10;
        public GameObject Instantiate(GameObject prefabObj, Vector3 position, Quaternion rotation, Transform parent = null, float autoDestroyTime = -1f)
        {
            // Finally this object will be return
            GameObject obj;

            // Make sure type is not null
            CheckTypeExist(prefabObj.tag);

            // If don't have any item yet then create one & return
            if (poolDictionary[prefabObj.tag].Count == 0)
            {
                PrePopulateItem(prefabObj, prePopulateCount);
                obj = GameObject.Instantiate(prefabObj);

                SetParent(obj, parent);

                obj.transform.localPosition = position;
                obj.transform.localRotation = rotation;
                return obj;
            }
            // Finally pool an object & return;
            obj = poolDictionary[prefabObj.tag].Dequeue();

            SetParent(obj, parent);

            obj.transform.localPosition = position;
            obj.transform.localRotation = rotation;


            obj.SetActive(true);

            if (autoDestroyTime > 0) Destroy(obj, autoDestroyTime);

            return obj;
        }

        public GameObject Instantiate(GameObject prefabObj, Transform parent, float autoDestroyTime = -1f)
        {
            // Finally this object will be return
            GameObject obj;

            // Make sure type is not null
            CheckTypeExist(prefabObj.tag);

            // If don't have any item yet then create some & return one
            if (poolDictionary[prefabObj.tag].Count == 0)
            {
                PrePopulateItem(prefabObj, prePopulateCount);
                obj = GameObject.Instantiate(prefabObj);

                SetParent(obj, parent);

                return obj;
            }
            // Finally pool an object & return;
            obj = poolDictionary[prefabObj.tag].Dequeue();

            SetParent(obj, parent);

            obj.SetActive(true);
            if (autoDestroyTime > 0) Destroy(obj, autoDestroyTime);

            return obj;
        }

        public void SetParent(GameObject obj, Transform parent)
        {

            if (parent != null)
            {
                obj.transform.SetParent(parent);
                return;
            }

            // 1. Remove the parent relationship
            obj.transform.SetParent(null);

            // 2. Explicitly force it into the currently active scene
            Scene activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(obj, activeScene);
        }

        public void Destroy(GameObject obj, float killTime = 0)
        {
            if (killTime == 0) Hide_N_Store(obj);
            else StartCoroutine(DelayDestroy(obj, killTime));
        }

        IEnumerator DelayDestroy(GameObject obj, float killTime)
        {
            yield return new WaitForSeconds(killTime);

            Hide_N_Store(obj);
        }

        private void Hide_N_Store(GameObject obj)
        {
            if (obj == null)
            {
                Debug.Log("A null object can't be stored inside PoolManager.");
                return;
            }

            // Make sure type is not null
            CheckTypeExist(obj.tag);

            if (obj == null)
                return;

            obj.SetActive(false);
            SetParent(obj, transform);
            poolDictionary[obj.tag].Enqueue(obj);
        }

        void CheckTypeExist(string tagName)
        {
            // If this long_Prefab type is not in dictionary,
            // then make a type by it's _tag Name.
            if (!poolDictionary.ContainsKey(tagName))
                poolDictionary[tagName] = new Queue<GameObject>();
        }

        public void ResetPoolManager()
        {
            for (int i = transform.childCount - 1; i > -1; i--)
            {
                GameObject.Destroy(transform.GetChild(i).gameObject);
            }

            poolDictionary = new Dictionary<string, Queue<GameObject>>();
        }

        public void PrePopulateItem(GameObject obj, int howMany)
        {
            // Make sure type is not null
            CheckTypeExist(obj.tag);

            int index = 0;
            for (int i = 0; poolDictionary[obj.tag].Count < howMany; i++)
            {
                Hide_N_Store(GameObject.Instantiate(obj));
                index++;
            }
            if (index > 0) Debug.Log($"PrePopulated Item {obj.name} Count: {index}");
        }

        public int GetItemCount(GameObject obj)
        {
            CheckTypeExist(obj.tag);
            return poolDictionary[obj.tag].Count;
        }
    }
}
