# 클래스 다이어그램

축 순서(4 막고 쏘기 → 6 전장이 반응한다 → 8 1대1 결투)로 직접 만든 핵심 클래스의 관계를 모았습니다. 멤버 이름은 소스에 선언된 그대로입니다.

## 4 막고 쏘기 — 양손 입력 V2

손떨림은 경계에서 거르고, 시작 위치로 정한 역할을 끝까지 유지하는 입력 단계입니다.

```mermaid
classDiagram
    class UnityPointerInputDriver {
        -ICancelablePointerSource source
        -IPointerFrameSink pipeline
        +SetPipeline(pointerPipeline)
        -Update()
    }
    class PointerStartBlockFilter {
        +Accept(sample)
        +Reset()
    }
    class PointerMoveCoalescingSink {
        +Receive(sample)
        +CompleteFrame()
        +Reset()
    }
    class PointerMovementThresholdFilter {
        +Accept(sample)
        +Reset()
    }
    class CombatPointerRouter {
        -ICombatInputChannelResolver channelResolver
        -IPointerSampleSink attackSink
        -IPointerSampleSink defenseSink
        +Receive(sample)
        +Reset()
    }
    class SplitCombatInputChannelResolver {
        +Resolve(beganSample)
    }
    class CombatInputRegions {
        +ZoneAt(screenRect, axis, splitRatio, isInverted, point)
    }
    class PointerGestureTracker {
        +Receive(sample)
        +Reset()
    }
    class AttackGestureInterpreter {
        +Receive(gesture)
        +Tick()
        +Reset()
    }
    class AttackChargeCalculator {
        +Evaluate(isAimEligible, aimEligibleTimestamp, timestamp, chargeStartDelay, fullChargeDuration, chargeRatio)
    }
    class DefenseGestureInterpreter {
        +Receive(gesture)
    }
    class WeaponAttackInputAdapter {
        +Receive(sample)
        +ResetInput()
    }
    class ShieldDefenseInputAdapter {
        +Receive(sample)
        +ResetInput()
    }
    class PointerOwnership {
        +bool HasOwner
        +TryAcquire(pointer)
        +IsOwner(pointer)
        +Release()
    }

    UnityPointerInputDriver --> PointerStartBlockFilter
    PointerStartBlockFilter --> PointerMoveCoalescingSink
    PointerMoveCoalescingSink --> PointerMovementThresholdFilter
    PointerMovementThresholdFilter --> CombatPointerRouter
    CombatPointerRouter --> SplitCombatInputChannelResolver
    SplitCombatInputChannelResolver --> CombatInputRegions
    CombatPointerRouter --> PointerGestureTracker
    PointerGestureTracker --> AttackGestureInterpreter
    PointerGestureTracker --> DefenseGestureInterpreter
    AttackGestureInterpreter --> WeaponAttackInputAdapter
    DefenseGestureInterpreter --> ShieldDefenseInputAdapter
    AttackGestureInterpreter --> AttackChargeCalculator
    WeaponAttackInputAdapter --> PointerOwnership
    ShieldDefenseInputAdapter --> PointerOwnership
```

각 연결은 구체 MonoBehaviour를 직접 호출하는 대신 작은 입력/출력 계약을 통과합니다. 따라서 입력 소스, 필터, 영역 정책, 공격·방어 해석기, 기존 무기 연결부를 서로 독립적으로 교체하고 측정할 수 있습니다. 영역 규칙(`CombatInputRegions`), 충전 계산(`AttackChargeCalculator`), 먼저 잡은 포인터 판정(`PointerOwnership`)은 Unity 컴포넌트를 모르는 작은 클래스입니다.

## 2·5 전장 — 칸 단위 속성 필드와 전장 생성

판마다 새 전장을 만들고, 화살이 지나간 칸의 속성이 지형과 반응하게 하는 클래스입니다.

```mermaid
classDiagram
    class ElementFieldGrid {
        +CellToWorld(coord)
        +WorldToCell(worldPosition)
        +Paint(worldPosition, paintContext, duration)
        +PaintCircle(worldPosition, paintContext, duration, radius)
        +SetTerrainCell(coord, terrain)
    }

    class CellGrid {
        +PositionToCell(position)
        +CellToPosition(cell)
        +CellsInCircle(center, radius)
    }

    class ElementFieldReactionPainter {
        +Paint(coord, paintContext, duration)
        +TickHotWind(origin, data, refreshInterval, baseFireDuration)
        +StopAllSpreads()
        -FreezeConnectedWaterTerrain(origin, paintContext, duration, reaction)
    }

    class ElementFieldCellData {
        +Vector2Int Coord
        +ElementType CurrentElement
        +TerrainElementType TerrainElement
        +int ElementLevel
        +float RemainingTime
        +ElementReactionType LastReactionType
    }

    class ElementReactionResolver {
        +Resolve(data, paintContext)
        +ApplyPaint(data, resultElement, paintLevel, paintDuration, reaction)
        +CanStartSpread(reaction, isSameSpreadRunning)
        +CanSpreadTo(reactionType, targetTerrain, targetElement)
    }

    class ElementFieldEffectSystem {
        +RegisterTarget(target)
        +UnregisterTarget(target)
    }

    class ElementFieldTargetSampler {
        +TryFindCell(grid, target, settings, cellData)
        -BuildSamplePoints(grid, target, settings)
    }

    class ElementFieldStatusRule {
        +TryCreate(element, lastReactionType, settings, source, effect)
    }

    class ArenaTerrainPainter {
        +GenerateThemeTerrain(seed)
        +ResetArenaTerrain()
    }

    class ArenaPondPlacer {
        +PlaceRandomPonds(rule, random, reservedCells)
    }

    class ArenaRandomReflectWallBuilder {
        +BuildRandomWalls(seed)
    }

    class CellRectPlacer {
        +Place(seed, requestedCount)
    }

    ElementFieldGrid --> ElementFieldCellData
    ElementFieldGrid --> CellGrid
    ElementFieldGrid --> ElementFieldReactionPainter
    ElementFieldReactionPainter --> ElementReactionResolver
    ElementFieldEffectSystem --> ElementFieldGrid
    ElementFieldEffectSystem --> ElementFieldTargetSampler
    ElementFieldEffectSystem --> ElementFieldStatusRule
    ArenaTerrainPainter --> ElementFieldGrid
    ArenaTerrainPainter --> ArenaPondPlacer
    ArenaRandomReflectWallBuilder --> ElementFieldGrid
    ArenaRandomReflectWallBuilder --> CellRectPlacer
```

## 8 1대1 결투 — 화살·증강 전송과 피격

증강을 코드·레벨로 보내 상대 화면에서 되살리고, 피격과 피해 숫자를 두 화면에 같게 보여 주는 흐름입니다.

```mermaid
classDiagram
    class NetworkProjectileFireHandler {
        +Fire(firePoint, aimDirection, chargeRatio, isCritical)
        -SpawnProjectile(position, worldDirection, chargeRatio, isCritical, payload)
        +GetPredictedProjectileOrigin(firePointPosition, worldDirection)
        +TryGetProjectileCollisionRadius(weaponType, radius)
    }

    class PvpProjectileAugmentSnapshotProvider {
        +CreatePayloadFrom(playerStatus)
    }

    class NetworkProjectileAugmentApplier {
        +Apply(projectile, payload)
    }

    class BowFullChargePierce {
        +GetBonus(weaponType, chargeRatio, threshold, bonus)
    }

    class ProjectileBase {
        +LoadShot(shooter, worldDirection, chargeRatio, isCritical)
        +Simulate(deltaTime)
        +ExecuteHit(targetInfo)
    }

    class PvpProjectileAugmentPayload {
        +bool HasAnyAugment
        +PvpProjectileAugmentEntry Entry0..Entry7
    }

    class ProjectileBehaviorRegistry {
        +TryGet(behaviorCode, behaviorSO)
    }

    class NetworkProjectileActor {
        +FixedUpdateNetwork()
        +SetElementVisual(element)
        -RPC_PlayHitVfx()
        -RPC_PlayCollisionVfx()
    }

    class SplitChildInheritance {
        +Apply(parent, child, childDirection)
    }

    class PvpWeaponHitTarget {
        +CanBeHitBy(projectile)
        +NotifyHit(projectile, hitCollider)
    }

    class PvpWeaponHealth {
        +ApplyDamage(damage, sourceProjectile, hitPosition, isCritical)
        -RPC_ShowDamagePopup()
    }

    NetworkProjectileFireHandler --> PvpProjectileAugmentSnapshotProvider
    PvpProjectileAugmentSnapshotProvider --> PvpProjectileAugmentPayload
    NetworkProjectileFireHandler --> NetworkProjectileAugmentApplier
    NetworkProjectileAugmentApplier --> ProjectileBehaviorRegistry
    NetworkProjectileFireHandler --> BowFullChargePierce
    NetworkProjectileFireHandler --> ProjectileBase
    NetworkProjectileFireHandler --> NetworkProjectileActor
    NetworkProjectileActor --> ProjectileBase
    NetworkProjectileActor --> SplitChildInheritance
    ProjectileBase --> PvpWeaponHitTarget
    PvpWeaponHitTarget --> PvpWeaponHealth
```
