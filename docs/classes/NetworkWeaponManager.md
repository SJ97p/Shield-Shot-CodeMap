# NetworkWeaponManager — 장착한 무기를 상대 화면에도

> 단계: 8 1대1 결투 · 시스템 문서: [네트워크 무기·방패 생성](../systems/network-weapon-shield-spawn.md)

## 맡은 일

로비에서 장착한 무기를 무기 ID로 PvP 네트워크 캐릭터에 복구하고, 상대 화면에서도 같은 무기 프리팹을 생성합니다. 주무기와 보조무기의 교체, 조준 방향 동기화도 맡습니다.

## 설계 이유

로컬 무기 관리와 네트워크 생성 순서·권한을 나눠야 했습니다. 장착한 무기를 읽어 보낼 값으로 바꾸는 일은 `LocalWeaponLoadout`이 맡습니다. 네트워크로 공유한 무기 ID로 각 화면의 `NetworkWeaponPrefabResolver`가 프리팹을 찾고, `NetworkWeaponFactory`가 무기 장착 위치 아래에 직접 생성(`Instantiate`)합니다.

## 소스

- `src/Assets/_Project/_Scripts/Network/PvP/Weapon/NetworkWeaponManager.cs`
- `src/Assets/_Project/_Scripts/Network/PvP/Weapon/LocalWeaponLoadout.cs`
- `src/Assets/_Project/_Scripts/Network/PvP/Weapon/NetworkWeaponFactory.cs`
- `src/Assets/_Project/_Scripts/Network/PvP/Weapon/NetworkWeaponPrefabResolver.cs`
