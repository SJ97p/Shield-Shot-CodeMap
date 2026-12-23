# 문서 안내

처음이라면 [사례](https://sj97p.github.io/Shield-Shot-CodeMap/)부터 보세요. 사례마다 기획 의도 → 설계 → 구조 → 만들며 막힌 문제와 해결 순서로 읽힙니다. 아래 문서는 사례를 더 깊게 풀거나, 사례에 담지 못한 부분을 같은 순서로 적은 것입니다.

- [전체 구조 — 한 판의 흐름으로 본 여덟 단계](architecture.md)
- [데모에서 멈춘 지점과 남은 한계](systems/current-status-and-roadmap.md)
- [클래스 다이어그램](class-diagram.md)
- [개발 전에 그린 설계 다이어그램과 최종 코드 대조](initial-design.md)

## 단계별 문서

| 단계 | 사례 | 문서 |
|---|---|---|
| 2 판 고르기 | — | [씬 전환 구조](systems/scene-context-flow.md) |
| 3 전장 열기 | — | [두 화면에 같은 전장 — 시드 기반 전장 생성](systems/seed-based-arena-generation.md) |
| 4 막고 쏘기 | [손이 엇갈려도 흔들리지 않는 양손 조작](https://sj97p.github.io/Shield-Shot-CodeMap/#case=input-v1-v2) | [Input V1 → V2](systems/input-system-v2-refactoring.md) · [결정론적 입력 벤치마크](systems/input-system-v2-benchmark.md) · [조준선과 실제 판정 맞추기](systems/projectile-aim-prediction.md) |
| 5 증강으로 강해지기 | [화살의 행동을 바꾸는 증강](https://sj97p.github.io/Shield-Shot-CodeMap/#case=projectile-augment) | [투사체 행동 조립 구조](systems/projectile-behavior-augment-injection.md) |
| 6 전장이 반응한다 | [같은 라운드, 다른 전장](https://sj97p.github.io/Shield-Shot-CodeMap/#case=grid-cell) | [칸 단위 속성 필드](systems/element-field-grid.md) |
| 8 1대1 결투 | [상대 화살은 막고 내 화살은 맞히는 1대1 결투](https://sj97p.github.io/Shield-Shot-CodeMap/#case=fusion-pvp) | [PvP 화살 동기화](systems/pvp-network-projectile-sync.md) · [피격 판정 복구](systems/pvp-hit-detection-recovery.md) · [네트워크 무기·방패 생성](systems/network-weapon-shield-spawn.md) · [PvP 복구 회고](systems/pvp-network-recovery-postmortem.md) |

## 클래스 문서

| 단계 | 클래스 |
|---|---|
| 4 막고 쏘기 | [InputSystemV2RuntimeBehaviour](classes/InputSystemV2RuntimeBehaviour.md) · [CombatPointerRouter](classes/CombatPointerRouter.md) · [PointerMovementThresholdFilter](classes/PointerMovementThresholdFilter.md) · [WeaponAttackInputAdapter](classes/WeaponAttackInputAdapter.md) · [ShieldDefenseInputAdapter](classes/ShieldDefenseInputAdapter.md) |
| 6 전장이 반응한다 | [ElementFieldGrid](classes/ElementFieldGrid.md) · [ElementFieldCellData](classes/ElementFieldCellData.md) · [ElementReactionResolver](classes/ElementReactionResolver.md) |
| 8 1대1 결투 | [NetworkProjectileFireHandler](classes/NetworkProjectileFireHandler.md) · [NetworkProjectileActor](classes/NetworkProjectileActor.md) · [PvpProjectileAugmentPayload](classes/PvpProjectileAugmentPayload.md) · [ProjectileBehaviorRegistry](classes/ProjectileBehaviorRegistry.md) · [PvpWeaponHitTarget](classes/PvpWeaponHitTarget.md) · [PvpWeaponHealth](classes/PvpWeaponHealth.md) · [NetworkWeaponManager](classes/NetworkWeaponManager.md) · [NetworkShieldActor](classes/NetworkShieldActor.md) · [PvpMatchStateController](classes/PvpMatchStateController.md) |
