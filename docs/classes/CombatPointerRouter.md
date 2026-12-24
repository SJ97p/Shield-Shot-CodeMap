# CombatPointerRouter — 시작 위치로 정한 공격·방어 역할을 유지

> 단계: 4 막고 쏘기 · 시스템 문서: [Input V1 → V2](../systems/input-system-v2-refactoring.md)

## 맡은 일

정규화된 포인터 샘플을 공격 또는 방어 Gesture 경로로 전달한다.

## 협력 객체

- `ICombatInputChannelResolver`: 현재 레이아웃에서 입력 채널 판정. 구현인 `SplitCombatInputChannelResolver`는 영역 규칙을 `CombatInputRegions`에서 받는다
- 공격 `IPointerSampleSink`: 공격 쪽 `PointerGestureTracker`
- 방어 `IPointerSampleSink`: 방어 쪽 `PointerGestureTracker`

## 설계 이유

Router가 좌우·상하 계산식까지 소유하면 설정 정책과 전달 책임이 함께 바뀐다. 영역 계산은 Resolver와 `CombatInputRegions`로 분리하고 Router는 채널별 전달과 활성 포인터 추적에 집중한다.

## 소스

- `src/Assets/_Project/_Scripts/InputSystemV2/Application/Combat/CombatPointerRouter.cs`
- `src/Assets/_Project/_Scripts/InputSystemV2/Application/Combat/SplitCombatInputChannelResolver.cs`
- `src/Assets/_Project/_Scripts/InputSystem/CombatInputRegions.cs`
