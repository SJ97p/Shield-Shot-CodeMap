# 클래스 다이어그램

축 순서(4 막고 쏘기 → 6 전장이 반응한다 → 8 1대1 결투)로 직접 만든 핵심 클래스의 관계를 모았습니다. 멤버 이름은 소스에 선언된 그대로입니다.

## 4 막고 쏘기 — 양손 입력 V2

손떨림은 경계에서 거르고, 시작 위치로 정한 역할을 끝까지 유지하는 입력 단계입니다.

```mermaid
classDiagram
    class UnityPointerInputDriver {
        -ICancelablePointerSource source
        -IPointerFrameSink pipeline
        +Update()
    }
    class PointerMovementThresholdFilter {
        +Accept(sample)
        +Reset(pointerId)
    }
    class PointerMoveCoalescingSink {
        +Receive(sample)
        +CompleteFrame()
    }
    class CombatPointerRouter {
        -IPointerSampleSink attackSink
        -IPointerSampleSink defenseSink
        +Receive(sample)
        +Reset()
    }
    class PointerGestureTracker {
        +Receive(sample)
        +Reset()
    }
    class AttackGestureInterpreter {
        +Receive(gesture)
        +Tick(deltaTime)
    }
    class DefenseGestureInterpreter {
        +Receive(gesture)
    }
    class WeaponAttackInputAdapter {
        +Receive(state)
        +ResetInput()
    }
    class ShieldDefenseInputAdapter {
        +Receive(state)
        +ResetInput()
    }

    UnityPointerInputDriver --> PointerMovementThresholdFilter
    PointerMovementThresholdFilter --> PointerMoveCoalescingSink
    PointerMoveCoalescingSink --> CombatPointerRouter
    CombatPointerRouter --> PointerGestureTracker
    PointerGestureTracker --> AttackGestureInterpreter
    PointerGestureTracker --> DefenseGestureInterpreter
    AttackGestureInterpreter --> WeaponAttackInputAdapter
    DefenseGestureInterpreter --> ShieldDefenseInputAdapter
```

각 연결은 구체 MonoBehaviour를 직접 호출하는 대신 작은 입력/출력 계약을 통과합니다. 따라서 입력 소스, 필터, 영역 정책, 공격·방어 해석기, 기존 무기 연결부를 서로 독립적으로 교체하고 측정할 수 있습니다.

## 2·5 전장 — 칸 단위 속성 필드와 전장 생성

판마다 새 전장을 만들고, 화살이 지나간 칸의 속성이 지형과 반응하게 하는 클래스입니다.

```mermaid
classDiagram
    class ElementFieldGrid {
        +CellToWorld(coord)
        +WorldToCell(position)
        +Paint(position, context, duration)
        +PaintCircle(position, context, duration, radius)
        +SetTerrainCell(coord, terrain)
    }

    class ElementFieldCellData {
        +Vector2Int Coord
        +ElementType CurrentElement
        +TerrainElementType TerrainElement
    }

    class ElementReactionResolver {
        +Resolve(current, terrain, incoming)
    }

    class ElementFieldEffectSystem {
        +RegisterTarget(target)
        +UnregisterTarget(target)
        -BuildSamplePoints(grid, target)
    }

    class ArenaTerrainPainter {
        +GenerateThemeTerrain(seed)
        +ResetArenaTerrain()
    }

    class ArenaRandomReflectWallBuilder {
        +Build(seed)
    }

    ElementFieldGrid --> ElementFieldCellData
    ElementFieldGrid --> ElementReactionResolver
    ElementFieldEffectSystem --> ElementFieldGrid
    ArenaTerrainPainter --> ElementFieldGrid
    ArenaRandomReflectWallBuilder --> ElementFieldGrid
```

## 8 1대1 결투 — 화살·증강 전송과 피격

증강을 코드·레벨로 보내 상대 화면에서 되살리고, 피격과 피해 숫자를 두 화면에 같게 보여 주는 흐름입니다.

```mermaid
classDiagram
    class NetworkProjectileFireHandler {
        +Fire(firePoint, aimDirection, chargeRatio, isCritical)
        -CreateAugmentPayload()
        -SpawnProjectile(position, direction, chargeRatio, isCritical, payload)
        +GetPredictedProjectileOrigin(position, direction)
        +TryGetProjectileCollisionRadius(weaponType, radius)
    }

    class PvpProjectileAugmentPayload {
        +bool HasAnyAugment
        +PvpProjectileAugmentEntry Entry0..Entry7
    }

    class ProjectileBehaviorRegistry {
        +TryGet(behaviorCode)
    }

    class NetworkProjectileActor {
        +FixedUpdateNetwork()
        +SetElementVisual(element)
        -RPC_PlayHitVfx()
        -RPC_PlayCollisionVfx()
    }

    class PvpWeaponHitTarget {
        +CanBeHitBy(projectile)
        +NotifyHit(projectile, hitCollider)
    }

    class PvpWeaponHealth {
        +ApplyDamage(damage, sourceProjectile, hitPosition, isCritical)
        -RPC_ShowDamagePopup()
    }

    NetworkProjectileFireHandler --> PvpProjectileAugmentPayload
    NetworkProjectileFireHandler --> NetworkProjectileAugmentApplier
    NetworkProjectileAugmentApplier --> ProjectileBehaviorRegistry
    NetworkProjectileFireHandler --> NetworkProjectileActor
    NetworkProjectileActor --> PvpWeaponHitTarget
    PvpWeaponHitTarget --> PvpWeaponHealth
```
