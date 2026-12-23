# ShieldDefenseInputAdapter — 방어 입력을 방패 회전으로

> 단계: 4 막고 쏘기 · 시스템 문서: [Input V1 → V2](../systems/input-system-v2-refactoring.md)

## 맡은 일

`DefenseInputSample`을 현재 방패의 `ShieldOrbitController` 호출로 번역한다. 하나의 활성 방어 포인터를 추적하고 해제·취소 시 상태를 초기화한다.

## 설계 이유

방패 생성과 장착은 `WeaponManager`의 책임으로 유지하고, V2는 `CurrentShield` 계약만 사용한다. 방어 Gesture 해석과 실제 궤도 회전을 분리해 양쪽 변경의 파급 범위를 줄였다.

## 소스

- `src/Assets/_Project/_Scripts/InputSystemV2/Integration/ShieldDefenseInputAdapter.cs`
