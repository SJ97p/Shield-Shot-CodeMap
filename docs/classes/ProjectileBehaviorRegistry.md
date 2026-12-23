# ProjectileBehaviorRegistry — 증강 코드로 화살 행동을 되살리는 곳

> 단계: 8 1대1 결투 · 시스템 문서: [PvP 화살 동기화](../systems/pvp-network-projectile-sync.md)

## 맡은 일

전송 묶음의 증강 코드에 맞는 행동을 찾아 줍니다. 찾은 행동을 레벨과 함께 화살에 붙이는 일은 `NetworkProjectileAugmentApplier`가 맡습니다.

## 설계 이유

Photon Fusion 전송에는 에셋 참조 대신 작은 코드값만 보내고 받는 쪽에서 복구해야 했습니다. 혼자 할 때의 증강 구조와 네트워크 생성 사이에 이 연결 계층이 없으면 네트워크 화살에 증강·연출이 붙지 않았습니다.

## 소스

- `src/Assets/_Project/_Scripts/Network/PvP/Augment/ProjectileBehaviorRegistry.cs`
- `src/Assets/_Project/_Scripts/Network/PvP/Projectile/NetworkProjectileAugmentApplier.cs`
