# 상대 화면에서도 같은 증강 화살 — PvP 화살 동기화

> 단계: 8 1대1 결투 · 문제와 판단: [상대 화살은 막고 내 화살은 맞히는 1대1 결투](https://sj97p.github.io/Shield-Shot-CodeMap/#case=fusion-pvp) · [기획 지도](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=duel)

## 의도 — 어떤 경험을 주고 싶었나

1대1에서는 증강과 무기 속성에 따라 상대를 다르게 공략하고, 상대 화살은 막고 내 화살은 맞히는 짜릿함을 주고 싶었습니다.

## 설계 — 그 경험을 위해 정한 규칙

- 공략이 다양하려면 PvP에서도 증강이 수치가 아니라 화살의 행동으로 살아 있어야 합니다.
- 맞힌 순간의 피해·피격 연출·피해 숫자는 두 화면에서 같은 사건으로 보여야 합니다.

## 구조 — 규칙을 지키려고 만든 구조

혼자 할 때의 화살은 `ProjectileShooter`가 만들고 `ProjectileBase.Update`에서 직접 움직입니다. PvP 화살은 Photon Fusion의 네트워크 오브젝트 흐름을 따라 StateAuthority에서 생성되고 `NetworkProjectileActor.FixedUpdateNetwork`에서 움직입니다.

그래서 네트워크 발사는 `NetworkProjectileFireHandler`가 맡고, 선택한 증강은 데이터(ScriptableObject) 참조 대신 증강 코드·레벨만 담은 `PvpProjectileAugmentPayload`로 바꿔 보냅니다(`PvpProjectileAugmentSnapshotProvider`). 화살을 생성하는 쪽에서는 `NetworkProjectileAugmentApplier`가 `ProjectileBehaviorRegistry`에서 코드에 맞는 행동을 찾아, 혼자 할 때와 같은 증강 구조로 화살에 다시 붙입니다. 활을 최대 충전으로 쏘면 1대1에서도 관통이 한 번 늘어나며, 조건은 `BowFullChargePierce`가 정하고 권한 쪽이 화살에 더합니다.

```mermaid
flowchart TD
    Input[InputAuthority 발사] --> Snapshot[PvpProjectileAugmentSnapshotProvider]
    Snapshot --> Payload[PvpProjectileAugmentPayload]
    Payload --> RPC[RPC_RequestFire]
    RPC --> Spawn[StateAuthority Runner.Spawn]
    Spawn --> Projectile[ProjectileBase]
    Spawn --> Applier[NetworkProjectileAugmentApplier]
    Registry[ProjectileBehaviorRegistry] -->|코드로 행동 조회| Applier
    Applier -->|행동을 붙임| Projectile
    Projectile --> Actor[NetworkProjectileActor]
    Actor --> Hit[피격·충돌 사건]
    Hit --> VFX[RPC 연출·피해 숫자]
```

## 만들며 막힌 문제와 해결

- **문제:** 혼자 할 때 동작하던 증강·피해·연출이 네트워크 화살에서는 빠졌습니다. 단순히 데이터가 없는 문제가 아니라, 두 화살의 생성·소멸 흐름이 달라서였습니다. 네트워크 화살에는 발사자(`Launcher`)나 로컬 정보가 없을 수 있고, ScriptableObject 참조는 그대로 보낼 수 없습니다.<br>
  **해결:** 증강 코드·레벨 묶음과 `ProjectileBehaviorRegistry` 변환 구조를 두고, 화살 생성 직후 피해(`ProjectileBase.LoadShot`)와 행동을 명시적으로 붙이게 했습니다.
- **문제:** 연출과 일부 피드백은 팀원이 증강과 비슷한 방식으로 만든 요소라, PvP 흐름 안에서는 재생되지 않았습니다.<br>
  **해결:** 새로 만들기보다 그 요소들이 네트워크 사건(RPC) 경로를 타고 두 화면에서 정상 출력되도록 연결·복구했습니다.

## 데모에서 남은 한계

1대1에서 증강은 두 플레이어의 화살 모두에 적용되지만, 무기 속성 화살은 1대1에 붙이지 못한 채 데모가 끝났습니다. 피해 증가 증강도 1대1 화살에는 붙지 않습니다. 칸의 활성 상태도 네트워크 상태로 올리지 않았습니다.

## 코드에서 확인할 수 있는 지점

- `NetworkProjectileFireHandler`: 발사 요청, 화살 생성
- `PvpProjectileAugmentSnapshotProvider`: 증강 묶음 생성
- `PvpProjectileAugmentPayload`, `ProjectileBehaviorRegistry`, `NetworkProjectileAugmentApplier`: 증강 전송, 행동 조회, 화살에 적용
- `BowFullChargePierce`: 활 최대 충전의 관통 조건
- `SplitChildInheritance`: 갈라진 자식 화살이 물려받는 값
- `NetworkProjectileActor`: 네트워크 화살 이동과 피격·연출 사건
