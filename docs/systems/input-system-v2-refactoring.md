# 손이 엇갈려도 흔들리지 않는 양손 조작 — Input V1 → V2

> 단계: 4 막고 쏘기 · 문제와 판단: [손이 엇갈려도 흔들리지 않는 양손 조작](https://sj97p.github.io/Shield-Shot-CodeMap/#case=input-v1-v2) · [기획 지도](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=combat) · 측정: [결정론적 입력 벤치마크](input-system-v2-benchmark.md)

## 의도 — 어떤 경험을 주고 싶었나

이 게임의 핵심은 한 손으로 방패를 유지하고 다른 손으로 무기를 조작하는, 콜로세움 결투사 같은 경험입니다. 플레이어가 세운 전략대로 정확히 막고 쏠 수 있어야 했습니다.

## 설계 — 그 경험을 위해 정한 규칙

- 역할은 터치를 시작한 위치로 정하고, 그 손가락을 뗄 때까지 유지합니다. 손가락이 화면 경계를 넘거나 엇갈려도 방패와 공격이 뒤바뀌지 않습니다.
- 손떨림 같은 작은 흔들림은 조준과 방패에 전달하지 않습니다. 의도한 만큼만 움직입니다.

## 구조 — 규칙을 지키려고 만든 구조

V2는 Unity 입력 수집, 시작 위치 정책, 프레임 안 이동 병합, 미세 움직임 필터, 공격/방어 분기, 제스처 해석, 기존 무기·방패 API 연결을 단계로 나눴습니다. 작은 흔들림은 걸러내기 단계에서, 역할 유지는 분기 단계에서 한 번만 판단하므로 무기와 방패는 정리된 입력만 받습니다.

```text
Unity Pointer
 → 화면 밖·UI 위에서 시작한 입력 차단
 → 프레임 안 이동 병합
 → 작은 움직임 필터
 → 공격 / 방어 분기 (Router)
 → 제스처 해석
 → WeaponAttackInputAdapter / ShieldDefenseInputAdapter
```

`PointerMovementThresholdFilter`는 최소 거리보다 작은 움직임을 걸러내고, `CombatPointerRouter`는 시작 위치에서 정한 공격·방어 역할을 손가락이 떨어질 때까지 유지합니다. 화면을 공격·방어 영역으로 나누는 규칙은 `CombatInputRegions` 하나에 있고, V1과 V2가 함께 씁니다.

## 만들며 막힌 문제와 해결

- **문제:** V1은 원시 터치를 곧바로 제스처와 무기에 전달해, 손떨림 같은 의미 없는 움직임까지 조준과 방패로 흘러갔습니다. 수집·제스처·전달 주기가 프레임 흐름에 묶여 있어 어느 단계에서 보정할지도 분명하지 않았습니다.<br>
  **해결:** V1 안에서 조건을 덧대는 대신, 마감 전에 V1을 비교 기준으로 남기고 V2를 별도 경로로 만들었습니다. 작은 이동은 입력 경계에서 먼저 걸러냅니다.
- **문제:** 구조를 바꾼 V2가 실제로 나은지 판단할 기준이 필요했습니다. V1을 바로 고치면 회귀가 생겼을 때 기준 동작과 비교할 수도 없었습니다.<br>
  **해결:** 같은 입력 시나리오를 반복 재생하는 벤치마크를 함께 만들었습니다. 입력 처리 구간 기준으로 Windows Development Build 76.36%, Galaxy S23+ 65.83% 감소를 확인했습니다. 이 수치는 전체 게임 CPU나 네트워크 트래픽이 아니라 입력 파이프라인만 비교한 결과입니다.

실제 모바일 장애를 수치로 해결했다는 이야기가 아닙니다. 마감 전에 입력 데이터의 책임을 명확히 쥐고, 이후 환경과 네트워크에 적용할 때도 같은 기준으로 다루기 위해 미리 다시 설계한 작업입니다.

## 데모에서 남은 한계

V2의 입력 경계를 네트워크 Tick과 전송 정책에 연결하는 것은 데모까지 하지 못했고, 그 효과도 측정하지 않았습니다.

## 코드에서 확인할 수 있는 지점

- `UnityPointerSource`, `UnityPointerInputDriver`: Unity 입력을 공통 샘플로 수집
- `PointerStartBlockFilter`, `PointerMoveCoalescingSink`: 시작 위치에 따른 차단, 프레임 안 이동 병합
- `PointerMovementThresholdFilter`: 미세 이동 필터링
- `CombatPointerRouter`: 터치 시작 위치 기반 공격/방어 분기
- `CombatInputRegions`: 공격·방어 영역 규칙
- `AttackGestureInterpreter`, `DefenseGestureInterpreter`: 역할별 제스처 해석
- `AttackChargeCalculator`: 충전 상태와 비율 계산
- `WeaponAttackInputAdapter`, `ShieldDefenseInputAdapter`: 기존 무기·방패 API 연결
- `PointerOwnership`: 먼저 잡은 포인터 하나만 무기·방패를 움직이게 하는 판정
