# NetworkProjectileFireHandler — PvP에서 화살을 쏘는 입구

> 단계: 8 1대1 결투 · 시스템 문서: [PvP 화살 동기화](../systems/pvp-network-projectile-sync.md)

## 맡은 일

PvP 발사 요청, 화살 생성과 초기화, 조준선에 실제 발사 기준 제공을 맡습니다(`Fire → RPC_RequestFire → SpawnProjectile`).

초기화에 필요한 일은 나눠 맡깁니다. 증강 전송 묶음은 `PvpProjectileAugmentSnapshotProvider`가 만들고, 피해와 속도는 `ProjectileBase.LoadShot`이 싣고, 증강 행동은 `NetworkProjectileAugmentApplier`가 붙입니다. 활을 최대 충전으로 쏜 화살에 더할 관통 횟수는 `BowFullChargePierce`가 정합니다.

## 설계 이유

혼자 할 때처럼 화살을 직접 만들면 네트워크 권한·동기화와 충돌합니다. 발사 요청은 권한 쪽에서 처리하고, 네트워크 화살에는 필요한 최소 상태만 넘기게 했습니다.

## 소스

- `src/Assets/_Project/_Scripts/Network/PvP/Projectile/NetworkProjectileFireHandler.cs`
- `src/Assets/_Project/_Scripts/Network/PvP/Augment/PvpProjectileAugmentSnapshotProvider.cs`
- `src/Assets/_Project/_Scripts/GameplayCore/Weapon/Projectile/BowFullChargePierce.cs`
