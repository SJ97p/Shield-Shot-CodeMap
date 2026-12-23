using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shield_Shot.Core.SceneFlow
{
    /// <summary>씬 컨트롤러의 진입과 퇴장 순서를 정하는 공통 기반이다.</summary>
    public abstract class BaseSceneController : MonoBehaviour
    {
        [SerializeField] private SceneType _sceneType = SceneType.None;

        public SceneType SceneType => _sceneType;
        public string SceneName { get; private set; }
        public bool IsInitialized { get; private set; }
        public SceneTransitionData TransitionData { get; private set; }

        protected virtual void Awake()
        {
            SceneName = SceneManager.GetActiveScene().name;
        }
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            SceneTransitionData transitionData = SceneFlowManager.Instance != null
    ? SceneFlowManager.Instance.ConsumeTransitionData()
    : null;

            Initialize(transitionData);
        }

        /// <summary>전환 데이터를 저장하고 진입 단계를 차례로 실행하며, 이미 초기화됐으면 무시한다.</summary>
        public void Initialize(SceneTransitionData transitionData)
        {
            if (IsInitialized)
            {
                return;
            }

            TransitionData = transitionData;
            IsInitialized = true;

            OnBeforeEnterScene();
            OnEnterScene(transitionData);
            OnAfterEnterScene();
        }

        /// <summary>초기화된 상태일 때만 퇴장 단계를 실행하고 전환 데이터를 비운다.</summary>
        public void Cleanup()
        {
            if (!IsInitialized)
            {
                return;
            }

            OnBeforeExitScene();
            OnExitScene();
            OnAfterExitScene();

            TransitionData = null;
            IsInitialized = false;
        }

        protected virtual void OnBeforeEnterScene()
        {
        }

        protected abstract void OnEnterScene(SceneTransitionData transitionData);

        protected virtual void OnAfterEnterScene()
        {
        }

        protected virtual void OnBeforeExitScene()
        {
        }

        protected virtual void OnExitScene()
        {
        }

        protected virtual void OnAfterExitScene()
        {
        }

        protected virtual void OnDestroy()
        {
            Cleanup();
        }
    }

}
