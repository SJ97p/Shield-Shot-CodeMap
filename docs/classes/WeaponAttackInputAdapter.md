# WeaponAttackInputAdapter — 공격 입력을 무기 조작으로

> 단계: 4 막고 쏘기 · 시스템 문서: [Input V1 → V2](../systems/input-system-v2-refactoring.md)

## 맡은 일

`AttackInputSample`을 기존 `WeaponBase` 입력 API로 번역한다. 먼저 잡은 공격 포인터 하나만 `PointerOwnership`으로 기억하고, 입력 시작 당시 무기를 함께 기억해 무기 교체 또는 입력 취소 상황을 안전하게 처리한다. 증강 창이 열려 있거나 시간이 멈춘 동안에는 조준·충전 적용과 발사를 막는다.

## 설계 이유

공격 Interpreter가 `WeaponManager`, `WeaponBase`, 활 발사 규칙을 직접 알면 V2 도메인이 기존 게임플레이 구현에 결합된다. Adapter가 두 세계 사이의 변환 책임을 맡는다.

## 소스

- `src/Assets/_Project/_Scripts/InputSystemV2/Integration/WeaponAttackInputAdapter.cs`
- `src/Assets/_Project/_Scripts/InputSystemV2/Domain/Pointer/PointerOwnership.cs`
