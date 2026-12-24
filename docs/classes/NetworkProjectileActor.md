# NetworkProjectileActor — 두 화면에서 같은 화살과 같은 피격 연출

> 단계: 8 1대1 결투 · 시스템 문서: [PvP 화살 동기화](../systems/pvp-network-projectile-sync.md)

## 맡은 일

네트워크 화살의 이동(`FixedUpdateNetwork`)과 피격·충돌 연출 전달(`RPC_PlayHitVfx`, `RPC_PlayCollisionVfx`), 분열한 자식 화살의 네트워크 생성을 맡습니다. 이동과 충돌 계산은 권한 쪽에서 `ProjectileBase.Simulate`를 불러 진행하고, 자식이 물려받는 값은 `SplitChildInheritance`가 정합니다.

## 설계 이유

혼자 할 때의 효과 흐름을 그대로 쓰면 상대 화면에서 연출과 속성 표현이 빠졌습니다. 화살이 사라진 뒤에도 피격·충돌 연출이 두 화면에서 재생되도록 네트워크 사건으로 보냈습니다.

## 소스

- `src/Assets/_Project/_Scripts/Network/PvP/Projectile/NetworkProjectileActor.cs`
