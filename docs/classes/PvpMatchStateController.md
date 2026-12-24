# PvpMatchStateController — 한 판의 결투 흐름

> 단계: 8 1대1 결투 · 시스템 문서: [PvP 복구 회고](../systems/pvp-network-recovery-postmortem.md)

## 맡은 일

PvP 매치의 카운트다운, 전투, 라운드 종료, 증강 선택, 점수, 매치 종료 상태를 네트워크 상태로 관리합니다. 두 화면이 같은 전장을 만들도록 전장 시드(`ArenaSeed`)도 공유합니다. 승자는 `PvpMatchScore`가 점수로 판정합니다.

증강 선택에는 15초 제한 시간이 있습니다. 시간 안에 고르지 않은 쪽은 그 화면의 `PvpAugmentPopupPresenter`가 떠 있는 카드 하나를 무작위로 고릅니다. 완료 신호가 3초 더 오지 않으면 권한 쪽이 다음 라운드로 넘깁니다(`PvpAugmentSelectionLimit`).

## 설계 이유

전투 상태가 개별 오브젝트에 흩어지면 생성·사망 상황에서 흐름을 되살리기 어렵습니다. 결투 흐름의 기준점을 이 컨트롤러 하나에 두었습니다.

## 소스

- `src/Assets/_Project/_Scripts/Network/PvP/Match/PvpMatchStateController.cs`
- `src/Assets/_Project/_Scripts/Network/PvP/Match/PvpMatchScore.cs`
- `src/Assets/_Project/_Scripts/Network/PvP/Match/PvpAugmentSelectionLimit.cs`
- `src/Assets/_Project/_Scripts/Network/PvP/Augment/PvpAugmentPopupPresenter.cs`
