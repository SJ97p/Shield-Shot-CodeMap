# PvpMatchStateController — 한 판의 결투 흐름

> 단계: 8 1대1 결투 · 시스템 문서: [PvP 복구 회고](../systems/pvp-network-recovery-postmortem.md)

## 맡은 일

PvP 매치의 카운트다운, 전투, 라운드 종료, 증강 선택, 점수, 매치 종료 상태를 네트워크 상태로 관리합니다. 두 화면이 같은 전장을 만들도록 전장 시드(`ArenaSeed`)도 공유합니다.

## 설계 이유

전투 상태가 개별 오브젝트에 흩어지면 생성·사망 상황에서 흐름을 되살리기 어렵습니다. 결투 흐름의 기준점을 이 컨트롤러 하나에 두었습니다.

## 소스

- `src/Assets/_Project/_Scripts/Network/PvP/Match/PvpMatchStateController.cs`
