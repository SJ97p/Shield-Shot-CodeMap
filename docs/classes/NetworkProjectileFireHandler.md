# NetworkProjectileFireHandler — PvP에서 화살을 쏘는 입구

> 단계: 8 1대1 결투 · 시스템 문서: [PvP 화살 동기화](../systems/pvp-network-projectile-sync.md)

## 맡은 일

PvP 발사 요청, 화살 생성, 증강 전송 묶음 생성, 화살 초기화, 조준선에 실제 발사 기준 제공을 맡습니다(`Fire → RPC_RequestFire → SpawnProjectile`).

## 설계 이유

혼자 할 때처럼 화살을 직접 만들면 네트워크 권한·동기화와 충돌합니다. 발사 요청은 권한 쪽에서 처리하고, 네트워크 화살에는 필요한 최소 상태만 넘기게 했습니다.

## 소스

- `src/Assets/_Project/_Scripts/Network/PvP/Projectile/NetworkProjectileFireHandler.cs`
