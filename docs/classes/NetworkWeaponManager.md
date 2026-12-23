# NetworkWeaponManager — 장착한 무기를 상대 화면에도

> 단계: 8 1대1 결투 · 시스템 문서: [네트워크 무기·방패 생성](../systems/network-weapon-shield-spawn.md)

## 맡은 일

로비에서 장착한 무기를 무기 ID로 PvP 네트워크 캐릭터에 복구하고, 상대 화면에서도 같은 무기 프리팹을 생성합니다.

## 설계 이유

로컬 무기 관리와 네트워크 생성 순서·권한을 나눠야 했습니다. 네트워크로 공유한 무기 ID로 각 화면이 프리팹을 불러와(`Resources.Load`) 무기 장착 위치 아래에 직접 생성(`Instantiate`)합니다.

## 소스

- `src/Assets/_Project/_Scripts/Network/PvP/Weapon/NetworkWeaponManager.cs`
