# PvpWeaponHitTarget — 맞을 수 있는 대상인지 확인

> 단계: 8 1대1 결투 · 시스템 문서: [PvP 피격 판정 복구](../systems/pvp-hit-detection-recovery.md)

## 맡은 일

PvP 무기 캐릭터가 화살에 맞을 수 있는 대상인지 확인하고(`CanBeHitBy`), 맞으면 피해를 체력 쪽으로 넘깁니다(`NotifyHit`).

## 설계 이유

피격 후보가 안 잡히는 문제와 피해가 안 들어가는 문제를 구분해야 했습니다. 피격 확인과 체력 변경을 나눠, 어느 단계에서 막혔는지 추적하기 쉽게 했습니다.

## 소스

- `src/Assets/_Project/_Scripts/Network/PvP/Player/PvpWeaponHitTarget.cs`
