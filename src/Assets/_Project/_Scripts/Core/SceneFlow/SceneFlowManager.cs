using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shield_Shot.Core.SceneFlow
{
    /// <summary>비동기 씬 전환과 다음 씬에 넘길 전환 데이터를 관리한다.</summary>
    public sealed class SceneFlowManager : PersistentSingleton<SceneFlowManager>
    {
        private SceneTransitionData _pendingTransitionData;
        private bool _isLoading;
        private AsyncOperation _operation;

        public bool IsLoading => _isLoading;
        /// <summary>진행 중인 씬 로드의 진행률을 주며, 로드 중이 아니면 0을 준다.</summary>
        public float GetLoadingProgress() => _operation != null ? _operation.progress : 0f;
        
        /// <summary>전환 데이터를 맡아 두고 씬을 비동기로 불러오며, 로드 중이거나 이름이 비면 무시한다.</summary>
        public void LoadScene(string sceneName, SceneTransitionData transitionData)
        {
            if (_isLoading)
            {
                Debug.LogWarning("[SceneFlowManager] Scene loading is already in progress.");
                return;
            }

            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogError("[SceneFlowManager] Scene name is empty.");
                return;
            }

            StartCoroutine(LoadSceneRoutine(sceneName, transitionData));
        }

        /// <summary>맡아 둔 전환 데이터를 돌려주고 비워, 한 번만 받아갈 수 있게 한다.</summary>
        public SceneTransitionData ConsumeTransitionData()
        {
            SceneTransitionData data = _pendingTransitionData;
            _pendingTransitionData = null;
            return data;
        }

        private IEnumerator LoadSceneRoutine(string sceneName, SceneTransitionData transitionData)
        {
            if(_isLoading)
            {
                Debug.LogWarning($"[SceneFlowManager] Loading is in progress. Waiting for completion...");
                yield return new WaitUntil(() => !_isLoading);
            }
            
            _isLoading = true;
            _pendingTransitionData = transitionData;

            _operation = SceneManager.LoadSceneAsync(sceneName);
            if (_operation == null)
            {
                Debug.LogError($"[SceneFlowManager] Failed to load scene: {sceneName}");
                _isLoading = false;
                yield break;
            }

            while (!_operation.isDone)
            {
                yield return null;
            }

            _isLoading = false;
            _operation = null;
        }
    }
}