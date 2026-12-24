# PvpProjectileAugmentPayload — 증강을 상대 화면으로 보내는 작은 묶음

> 단계: 8 1대1 결투 · 시스템 문서: [PvP 화살 동기화](../systems/pvp-network-projectile-sync.md)

## 맡은 일

PvP 화살에 붙을 증강 목록을 네트워크로 보내는 묶음입니다. 데이터(ScriptableObject) 참조 대신 증강 코드와 레벨로 이뤄지고, 최대 8개를 담습니다. `PvpProjectileAugmentSnapshotProvider`가 쏜 플레이어의 증강 목록에서 만듭니다.

## 설계 이유

ScriptableObject 참조는 그대로 동기화할 수 없고, 여러 증강이 동시에 붙을 수 있습니다. 증강 상태를 다시 만들 수 있는 작은 데이터로 줄이고, 발사 쪽과 화살 쪽이 같은 묶음을 해석하게 했습니다.

## 소스

- `src/Assets/_Project/_Scripts/Network/PvP/Augment/PvpProjectileAugmentPayload.cs`
- `src/Assets/_Project/_Scripts/Network/PvP/Augment/PvpProjectileAugmentSnapshotProvider.cs`
