using DG.Tweening;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RatulFramework.Utility
{
    public class SceneManager : MonoBehaviour
    {
        [SerializeField] RTSceneTransitionType rtSceneTransitionType;
        [SerializeField] Image cutoffTex;

        bool isBusy;
        int levelToLoadByIndex;

        string levelToLoadByName;
        string publisherBootSceneName = "";

        const string FadeOut = "FadeOut";
        const string FadeIn = "FadeIn";

        RTSceneLoadingType loadLevelType;
        internal static Action sceneLoaded;

        public void Awake()
        {
            cutoffTex.gameObject.SetActive(false);
        }

        public void OnEnable()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnLoadCallback;
        }

        public void OnDisable()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnLoadCallback;
        }

        void OnLoadCallback(Scene scene, LoadSceneMode sceneMode)
        {
            string trigger = GetTransitionType(false);
        }

        private string GetTransitionType(bool transitionIn)
        {
            string transitionType = "";
            if (GetLevelName().Equals(publisherBootSceneName) || GetLevelName().Equals("RTBootScene") && !transitionIn)
            {
                transitionType = transitionIn ? FadeIn : FadeOut;
            }
            else
            {
                switch (rtSceneTransitionType)
                {
                    case RTSceneTransitionType.NONE:
                        OnFadeInComplete();
                        break;
                    case RTSceneTransitionType.FADE:
                        transitionType = transitionIn ? FadeIn : FadeOut;
                        FadeNow(transitionType);
                        break;
                }
            }
            return transitionType;
        }

        private void FadeNow(string transitionType)
        {
            Color transitionColor = Color.black;
            cutoffTex.gameObject.SetActive(true);
            switch (transitionType)
            {
                case FadeIn:
                    transitionColor.a = 1;
                    cutoffTex.DOColor(transitionColor, 0.5f)
                        .OnComplete(() =>
                        {
                            OnFadeInComplete();
                        });
                    break;
                case FadeOut:
                    transitionColor.a = 0;
                    cutoffTex.DOColor(transitionColor, 0.5f)
                        .OnComplete(() =>
                        {
                            OnFadeOutComplete();
                        });
                    break;
            }
        }

        public void OnFadeOutComplete()
        {
            isBusy = false;
            cutoffTex.gameObject.SetActive(false);
        }

        public void OnFadeInComplete()
        {
            switch (loadLevelType)
            {
                case RTSceneLoadingType.LOAD_BY_NAME:
                    UnityEngine.SceneManagement.SceneManager.LoadScene(levelToLoadByName);
                    break;
                case RTSceneLoadingType.LOAD_BY_INDEX:
                    UnityEngine.SceneManagement.SceneManager.LoadScene(levelToLoadByIndex);
                    break;
            }
        }

        public void LoadLevel(string levelName)
        {
            isBusy = true;
            levelToLoadByName = levelName;
            loadLevelType = RTSceneLoadingType.LOAD_BY_NAME;
            string trigger = GetTransitionType(true);
        }

        public void LoadLevel(int levelIndex)
        {
            isBusy = true;
            levelToLoadByIndex = levelIndex;
            loadLevelType = RTSceneLoadingType.LOAD_BY_INDEX;
            string trigger = GetTransitionType(true);
        }

        // This will re-load current level;
        public void ReloadLevel()
        {
            if (isBusy)
                return;

            LoadLevel(GetLevelIndex());
        }

        // This will load next index scene
        // If not exist the it will open auto First scene of BuildIndex.
        public void LoadNextLevel()
        {
            if (isBusy)
                return;

            int loadedIndex = GetLevelIndex() + 1;

            if (loadedIndex < UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings)
            {
                LoadLevel(loadedIndex);
            }
            else
            {
                loadedIndex = 1;
#if PUBLISHER_SDK_INSTALLED
                                loadedIndex++;
#endif
                LoadLevel(loadedIndex);
            }
        }

        public int GetLevelIndex()
        {
            return UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex;
        }

        public string GetLevelName()
        {
            return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        }
    }
}
