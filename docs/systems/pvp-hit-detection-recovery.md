# 맞힌 화살이 확실히 맞은 것으로 — PvP 피격 판정 복구

> 단계: 8 1대1 결투 · 문제와 판단: [상대 화살은 막고 내 화살은 맞히는 1대1 결투](https://sj97p.github.io/Shield-Shot-CodeMap/#case=fusion-pvp) · [기획 지도](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=duel)

## 의도 — 어떤 경험을 주고 싶었나

1대1의 짜릿함은 "내 화살이 상대에게 맞았다"는 순간에서 나옵니다. 화살이 상대에게 닿으면 반드시 맞은 것으로 처리되고, 그 결과가 체력과 피해 숫자로 보여야 했습니다.

## 설계 — 그 경험을 위해 정한 규칙

- 피격 판정은 상대 플레이어의 피격 범위(hitbox)에서만 일어납니다.
- 화살 자신이나 다른 오브젝트의 충돌체는 피격 대상이 되면 안 됩니다.

## 구조 — 규칙을 지키려고 만든 구조

화살 충돌을 "충돌 후보 찾기 → 피격 대상 확인(`PvpWeaponHitTarget.CanBeHitBy`) → 피해 적용" 단계로 보고, 이름 또는 태그가 `Player`인 피격 범위만 PvP 피격 대상으로 정리합니다(`PvpWeaponActorIdentity`). 그 범위는 루트 기준으로 위치를 보정하고, 루트와 그 아래 충돌체만 `PvpWeapon` 레이어로 둡니다. 충돌 후보를 찾고 피격 대상에게 알리는 일은 `ProjectileBase`가, 후보를 가까운 순서로 정리하는 일은 `SweepHits`가 맡습니다.

## 만들며 막힌 문제와 해결

- **문제:** PvP에서 화살이 상대에게 닿아도 피격이 일어나지 않고 그냥 지나갔습니다. 처음에는 피해 처리나 `CanBeHitBy()` 문제처럼 보였지만, 로그상 피격 후보 단계까지 도달하지도 못했습니다.<br>
  **해결:** 원인을 좁히려고 화살 충돌 단계마다 진단 로그를 넣었습니다. 원인을 찾은 뒤에는 필요 없어 지금 코드에는 없습니다.

  ```text
  No sphere cast hit
  Sphere cast environment hit
  Sphere cast target hit candidate
  ExecuteHit candidate
  ExecuteHit rejected by PvpWeaponHitTarget.CanBeHitBy
  ```

- **문제:** 원인은 피해 로직이 아니라 피격 범위의 위치와 레이어였습니다. 네트워크 무기 프리팹 안 `Player` 피격 범위에 `localPosition = (5, 0, 1)`이 남아 실제 위치와 어긋나 있었습니다. 또 기존 보정은 모든 자식 충돌체를 `PvpWeapon` 레이어로 바꿔, 화살 풀의 충돌체까지 피격 대상이 되는 부작용이 있었습니다.

  ```text
  Actor position: (-2.54, 2.08, 8.86)
  Player collider bounds center: (5.00, 0.00, 1.00)
  ```

  **해결:** 모든 자식을 바꾸는 방식을 멈추고, `Player` 피격 범위만 정규화해 그 충돌체만 피격 대상 레이어로 두었습니다. 그 결과 피해가 체력·피해 숫자 표시로 이어졌습니다.

증상을 곧바로 피해 로직으로 단정하지 않고, 충돌 후보·피격 필터·피해 적용 단계를 나눠 원인을 좁힌 과정입니다.

## 코드에서 확인할 수 있는 지점

- `PvpWeaponActorIdentity`: 피격 범위 정규화와 레이어 설정
- `ProjectileBase`, `SweepHits`: 충돌 후보 찾기와 처리 순서
- `PvpWeaponHitTarget`: 피격 대상 확인
- `PvpWeaponHealth`: 체력과 피해 숫자 표시
