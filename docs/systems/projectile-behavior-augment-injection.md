# 화살의 행동을 바꾸는 증강 — 투사체 행동 조립 구조

> 단계: 5 증강으로 강해지기 · 문제와 판단: [화살의 행동을 바꾸는 증강](https://sj97p.github.io/Shield-Shot-CodeMap/#case=projectile-augment) · [기획 지도](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=augment)

## 의도 — 어떤 경험을 주고 싶었나

같은 라운드를 다시 해도 다른 전투가 되게 하고 싶었습니다. 웨이브를 버티며 고른 증강을 무기·속성과 조합해 적을 쓸어버리는 쾌감을 주는 장치였습니다.

## 설계 — 그 경험을 위해 정한 규칙

- 증강은 화살의 행동 자체를 바꿉니다. 기본 화살에 분열·난반사·관통·상태이상·속성 필드가 계속 겹쳐 붙습니다.
- 난반사는 예측할 수 없게 튀어야 재미있으므로, 분열과 겹쳐도 사라지면 안 됩니다.
- 갈라진 화살이 다시 갈라져 초반부터 지나치게 강해지면 안 됩니다.
- 지금 쓸 수 있는 무기 어느 것에도 효과가 없는 증강은 뽑기 후보에서 뺍니다.

## 구조 — 규칙을 지키려고 만든 구조

모든 경우를 `ProjectileBase`의 조건문으로 처리하면 효과가 늘 때마다 화살 본체를 고쳐야 합니다. 그래서 화살이 이동하고, 벽·환경에 부딪히고, 적에게 맞는 순간을 나눠 `IMovementBehavior`, `ICollisionBehavior`, `IHitBehavior`로 정의하고, `ProjectileBehaviorSO`가 발사할 때 필요한 효과를 화살에 붙이도록 했습니다.

```text
증강·무기 효과 선택
        ↓
ProjectileBehaviorSO
        ↓
ProjectileBase에 이동 · 충돌 · 피격 행동 조립
        ↓
발사 후 각 순간에 행동 실행
```

이 구조 덕분에 효과끼리 조합되고, 피해·넉백·상태이상·VFX처럼 다른 사람이 만든 효과도 같은 규격으로 화살과 대상에 연결할 수 있었습니다.

어떤 무기에 효과가 있는지도 증강 데이터가 스스로 답합니다(`ProjectileBehaviorSO.HasEffectWith`). 뽑기를 맡은 `AugmentManager`는 증강 종류를 나열하지 않고 `AugmentWeaponFilter`로 후보를 거릅니다.

## 만들며 막힌 문제와 해결

- **문제:** 분열과 난반사를 겹치면 어느 쪽이 먼저 적용되느냐에 따라 자식 화살의 궤적이 달라졌고, 순서에 따라 난반사가 무시될 수 있었습니다.<br>
  **해결:** 난반사가 살아 있도록 효과마다 실행 순서(`Priority`)를 정했습니다.
- **문제:** 갈라진 자식 화살이 다시 갈라져 화살 수가 계속 늘어날 수 있었습니다.<br>
  **해결:** 초반부터 오버밸런스가 된다고 판단해, 자식 화살에는 분열 효과가 이어지지 않도록 복사에서 제외했습니다(`ProjectileBase.CopyBehaviorsTo`).

## 데모에서 남은 한계

순서를 `Priority` 숫자로 정하는 방식은 원하는 결과를 빠르게 만들었지만, 증강이 늘면 개발자가 기존 효과를 기억한 채 우선순위를 계속 입력해야 합니다. 다시 만든다면 화살이나 증강이 직접 순서를 정하지 않고, 중간 판정 객체가 효과 종류와 실행 단계를 해석하게 하겠습니다.

## 코드에서 확인할 수 있는 지점

- `ProjectileBehaviorSO`: 증강 데이터와 화살에 붙는 행동의 규격
- `ProjectileBase`: 이동·충돌·피격 행동 분리와 `Priority` 정렬
- `ProjectileBase.CopyBehaviorsTo`: 자식 화살로의 효과 복사와 제외 규칙
- `SplitChildInheritance`: 1대1에서 갈라진 자식 화살이 물려받는 값
- `ProjectileWallBounce`: 정반사·난반사의 위치와 방향 규칙
- `AugmentManager`, `AugmentWeaponFilter`: 증강 후보 뽑기와 무기 조건
- `ProjectileShooter`: 발사 순간의 행동 적용
