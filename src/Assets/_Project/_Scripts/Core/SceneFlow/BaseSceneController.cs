using UnityEngine;

namespace Shield_Shot.Core.SceneFlow
{
    /// <summary>씬 컨트롤러의 진입과 퇴장 순서를 정하는 공통 기반이다.</summary>
    public abstract class BaseSceneController : MonoBehaviour
    {
        [SerializeField] private SceneType _sceneType = SceneType.None;

        private bool _hasEntered;

        private void Start()
        {
            // 이 씬을 목적지로 한 데이터만 받는다. 없으면(직접 실행, 데이터 없이 불러온 씬) 빈 데이터로 진입한다.
            SceneTransitionData transitionData =
                SceneFlowManager.TryGetInstance(out SceneFlowManager sceneFlow)
                    ? sceneFlow.ConsumeTransitionData(_sceneType)
                    : null;

            _hasEntered = true;
            OnEnterScene(transitionData ?? new SceneTransitionData(_sceneType));
        }

        protected abstract void OnEnterScene(SceneTransitionData transitionData);

        protected virtual void OnExitScene()
        {
        }

        protected virtual void OnDestroy()
        {
            if (!_hasEntered)
            {
                return;
            }

            _hasEntered = false;
            OnExitScene();
        }
    }

}
