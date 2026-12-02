using System.Collections;
using DG.Tweening;
using ManagerPooling;
using Sirenix.OdinInspector;
using UnityEngine;

public class MouseSpawner_Pool : MonoBehaviour
{
    [SerializeField, InlineEditor] private DataForPoolSO _burgerSO;
    [SerializeField, InlineEditor] private DataForPoolSO _lemonSO;
    void Update()
    {
        if (Input.GetMouseButtonDown(0)) // Left mouse button
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit))
            {
                Vector3 spawnPos = hit.point;
                var Object = PoolManager.Instance.SpawnObject(_burgerSO);
                Object.transform.position = spawnPos;
                Object.transform.SetParent(transform);
                Object.transform.DOScale(2f, 0.2f);
                RemoveAfterTime(Object);
            }
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            var Object = PoolManager.Instance.SpawnObject(_lemonSO);
            Object.transform.position = new Vector3(Random.Range(-2f, 2f), Random.Range(-2f, 2f), Random.Range(-2f, 2f));
            RemoveAfterTime(Object);
        }

        if (Input.GetKeyDown(KeyCode.K))
        {
            LoadNextScene();
        }
    }

    private void LoadNextScene()
    {
        if (PoolManager.Instance.TypeLoad == SceneType.DontDestroy)
        {
            PoolManager.Instance.LoadAllPoolObjectsBackToPool();
        }
        
         int currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex;
            int totalScenes = UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings;
            int nextScene = (currentScene + 1) % totalScenes;
            UnityEngine.SceneManagement.SceneManager.LoadScene(nextScene);

    }

    private void RemoveAfterTime(GameObject gameObject)
    {

        StartCoroutine(WaitAndExecute());

        IEnumerator WaitAndExecute()
        {
            yield return new WaitForSeconds(5f);
            PoolManager.Instance.BackToPool(gameObject);
        }
    }
}
