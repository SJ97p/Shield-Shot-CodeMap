using System.Collections.Generic;
using Shield_Shot.Core.Sampling;
using Shield_Shot.GameplayCore.Augment;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>매치가 증강 선택 단계에 들어가면 증강 팝업을 열고, 제한 시간 안에 고르지 않으면 카드 하나를 대신 고른다.</summary>
    public sealed class PvpAugmentPopupPresenter : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PvpMatchStateController _matchStateController;
        [SerializeField] private AugmentPopupUI _augmentPopupUI;
        [SerializeField] private PvpAugmentSelectionBridge _selectionBridge;

        private static readonly System.Func<int, int> NextRandomIndex = upperBound => Random.Range(0, upperBound);

        private PvpMatchState _lastState = PvpMatchState.None;

        // 이번 증강 선택이 아직 정해지지 않았는지. 단계에 들어갈 때 켜고, 선택이 정해지거나 대신 골라 줄 때 끈다.
        private bool _isChoicePending;

        private void Awake()
        {
            if (_matchStateController == null)
            {
                _matchStateController = FindFirstObjectByType<PvpMatchStateController>();
            }

            if (_augmentPopupUI == null)
            {
                _augmentPopupUI = FindFirstObjectByType<AugmentPopupUI>(FindObjectsInactive.Include);
            }

            if (_selectionBridge == null)
            {
                _selectionBridge = FindFirstObjectByType<PvpAugmentSelectionBridge>();
            }

            AugmentPopupUI.SelectionDecided += OnSelectionDecided;
        }

        private void OnDestroy()
        {
            AugmentPopupUI.SelectionDecided -= OnSelectionDecided;
        }

        private void OnSelectionDecided()
        {
            _isChoicePending = false;
        }

        private void Update()
        {
            if (_matchStateController == null)
            {
                _matchStateController = FindFirstObjectByType<PvpMatchStateController>();
                if (_matchStateController == null)
                {
                    return;
                }
            }

            if (_matchStateController.Object == null || !_matchStateController.Object.IsValid)
            {
                return;
            }

            PvpMatchState currentState = _matchStateController.CurrentState;
            if (_lastState != currentState)
            {
                _lastState = currentState;

                if (currentState == PvpMatchState.AugmentSelection)
                {
                    OpenAugmentPopup();
                }
            }

            // 이 기기가 멈춰 있던 사이 단계가 먼저 넘어갔을 때도 창이 전투 위에 남지 않게 같은 방법으로 닫는다.
            if (_isChoicePending &&
                (currentState != PvpMatchState.AugmentSelection || _matchStateController.IsAugmentLimitReached))
            {
                FinishPendingChoice();
            }
        }

        private void OpenAugmentPopup()
        {
            // 뽑을 증강이 없으면 OpenPopup 안에서 바로 선택이 정해지므로 열기 전에 켠다.
            _isChoicePending = true;

            if (_augmentPopupUI == null)
            {
                _augmentPopupUI = FindFirstObjectByType<AugmentPopupUI>(FindObjectsInactive.Include);
            }

            if (_augmentPopupUI == null)
            {
                Debug.LogWarning("[PvpAugmentPopupPresenter] AugmentPopupUI is missing.");
            }
            else
            {
                Debug.Log("[PvpAugmentPopupPresenter] Open augment popup.");

                _augmentPopupUI.OpenPopup();
            }

            // 열리지 못한 창은 기다려도 고를 카드가 없으므로 제한 시간까지 상대를 붙잡지 않는다.
            if (_isChoicePending && !IsPopupShown())
            {
                FinishPendingChoice();
            }
        }

        // AugmentPopupUI.IsOpen은 창이 열린 채 씬이 바뀌면 켜진 채 남으므로 이 창이 실제로 켜져 있는지를 본다.
        private bool IsPopupShown()
        {
            return _augmentPopupUI != null && _augmentPopupUI.gameObject.activeInHierarchy;
        }

        // 떠 있는 카드 중 하나를 누른 것처럼 고르고, 창이 없으면 증강 없이 완료만 알린다. 한 번의 선택 단계에 한 번만 불린다.
        private void FinishPendingChoice()
        {
            _isChoicePending = false;

            if (!IsPopupShown())
            {
                ReportWithoutAugment();
                return;
            }

            AugmentCardUI card = PickShownCard(_augmentPopupUI.GetComponentsInChildren<AugmentCardUI>());
            if (card == null)
            {
                // 누른 카드의 연출이 도는 중이다. 연출이 끝나면 그 선택이 완료를 알린다.
                return;
            }

            Debug.Log($"[PvpAugmentPopupPresenter] Augment auto-picked: {card.name}");

            card.Choose();
        }

        private void ReportWithoutAugment()
        {
            if (_selectionBridge == null)
            {
                Debug.LogWarning("[PvpAugmentPopupPresenter] PvpAugmentSelectionBridge is missing.");
                return;
            }

            Debug.LogWarning("[PvpAugmentPopupPresenter] Augment popup is not open. Completing without augment.");

            _selectionBridge.NotifySelectionCompleted();
        }

        // 고를 수 있는 카드 중 증강이 담긴 것을 무작위로 하나 준다. 모두 빈 카드면 증강 없이 창을 닫을 빈 카드를, 고를 수 있는 카드가 없으면 null을 준다.
        private static AugmentCardUI PickShownCard(AugmentCardUI[] cards)
        {
            List<AugmentCardUI> filledCards = new List<AugmentCardUI>();
            AugmentCardUI emptyCard = null;

            foreach (AugmentCardUI card in cards)
            {
                if (!card.IsAwaitingChoice)
                {
                    continue;
                }

                if (card.HasAugment)
                {
                    filledCards.Add(card);
                }
                else
                {
                    emptyCard = card;
                }
            }

            List<AugmentCardUI> picked = new List<AugmentCardUI>();
            RandomPick.PickDistinct(filledCards, 1, NextRandomIndex, picked);

            return picked.Count > 0 ? picked[0] : emptyCard;
        }
    }
}
