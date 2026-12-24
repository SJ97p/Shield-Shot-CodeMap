using Shield_Shot.GameplayCore.Augment;
using Shield_Shot.GameplayCore.Network.Match;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>로컬의 증강 선택 완료를 내 진영 정보와 함께 매치 상태에 전달한다.</summary>
    public sealed class PvpAugmentSelectionBridge : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PvpMatchStateController _matchStateController;
        [SerializeField] private PvpLocalPlayerSideProvider _localPlayerSideProvider;

        private void Awake()
        {
            if (_matchStateController == null)
            {
                _matchStateController = FindFirstObjectByType<PvpMatchStateController>();
            }

            if (_localPlayerSideProvider == null)
            {
                _localPlayerSideProvider = FindFirstObjectByType<PvpLocalPlayerSideProvider>();
            }

            AugmentPopupUI.SelectionDecided += NotifySelectionCompleted;
        }

        private void OnDestroy()
        {
            AugmentPopupUI.SelectionDecided -= NotifySelectionCompleted;
        }

        /// <summary>내 진영을 확인해 증강 선택 완료를 알리며, 확인이 안 되면 경고만 남긴다.</summary>
        public void NotifySelectionCompleted()
        {
            if (_matchStateController == null)
            {
                _matchStateController = FindFirstObjectByType<PvpMatchStateController>();
            }

            if (_localPlayerSideProvider == null)
            {
                _localPlayerSideProvider = FindFirstObjectByType<PvpLocalPlayerSideProvider>();
            }

            if (_matchStateController == null)
            {
                Debug.LogWarning("[PvpAugmentSelectionBridge] MatchStateController is missing.");
                return;
            }

            if (_localPlayerSideProvider == null ||
                !_localPlayerSideProvider.TryGetLocalSide(out PlayerSide localSide))
            {
                Debug.LogWarning("[PvpAugmentSelectionBridge] Local player side is missing.");
                return;
            }

            Debug.Log($"[PvpAugmentSelectionBridge] Augment selection completed. Side: {localSide}");

            _matchStateController.NotifyLocalAugmentSelectionCompleted(localSide);
        }
    }
}
