# PvpWeaponHealth — 체력과 두 화면의 피해 숫자

> 단계: 8 1대1 결투 · 시스템 문서: [PvP 피격 판정 복구](../systems/pvp-hit-detection-recovery.md)

## 맡은 일

PvP 캐릭터의 체력, 피해, 사망·점수 연결, 피해 숫자 표시(`RPC_ShowDamagePopup`)를 맡습니다. 매치가 카운트다운에 들어가면 권한 쪽에서 체력을 스스로 되돌립니다.

## 설계 이유

피해는 들어가는데 피해 숫자와 연출이 화면마다 다르게 보일 수 있었습니다. 피해 적용 직후 같은 권한 흐름에서 피해 숫자를 두 화면에 보내게 했습니다.

## 소스

- `src/Assets/_Project/_Scripts/Network/PvP/Player/PvpWeaponHealth.cs`
