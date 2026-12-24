# 보여 준 경로대로 날아가는 화살 — 조준선과 실제 판정 맞추기

> 단계: 4 막고 쏘기 (PvP 포함) · [기획 지도](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=combat)

## 의도 — 어떤 경험을 주고 싶었나

조준선은 플레이어가 쏘기 전에 화살 경로를 미리 보고 전략을 세우게 하는 장치입니다. 보여 준 경로와 실제 화살이 다르면 막고 쏘기의 판단을 믿을 수 없습니다.

## 설계 — 그 경험을 위해 정한 규칙

- 조준선은 실제 화살과 같은 시작점·두께·벽 기준으로 경로를 계산합니다.
- 난반사 증강이 있으면 튕기는 방향을 미리 알 수 없으므로, 조준선은 첫 벽에서 끝납니다.

## 구조 — 규칙을 지키려고 만든 구조

조준선(`AimLineRenderer`)은 팀원이 처음 만들었고, 실제 화살과 어긋나는 부분을 직접 리팩터링했습니다. 조준선이 스스로 값을 추측하지 않고, 현재 무기의 발사 처리기가 실제 발사 기준을 알려 주게 했습니다(`IProjectileAimPredictionProvider`). 벽을 찾는 방법(`SweepHits`)과 튕긴 뒤의 위치·방향(`ProjectileWallBounce`)도 실제 화살과 같은 코드를 씁니다.

```text
AimLineRenderer
→ 현재 WeaponBase.ProjectileFireHandler
→ IProjectileAimPredictionProvider
→ GetPredictedProjectileOrigin
→ TryGetProjectileCollisionRadius
→ AimBounceCount: 정반사 레벨과 난반사 여부로 그릴 반사 횟수 결정
→ AimBouncePath: SphereCast로 벽을 찾아 꺾이는 점 계산
```

## 만들며 막힌 문제와 해결

- **문제:** PvP에서 조준선과 실제 네트워크 화살 경로가 미세하게 어긋났습니다. 원인은 하나가 아니었습니다.
  - 실제 네트워크 화살은 `firePoint.position`이 아니라 `firePoint.position + direction * spawnForwardOffset`에서 생성됨
  - 조준선은 로컬 화살 두께를, 실제 네트워크 화살은 네트워크 프리팹의 두께를 사용함
  - `PvpWall` 레이어가 조준선 판정 대상에 빠진 프리팹이 있음<br>
  **해결:** 시작점과 두께는 발사 처리기에서 받아 쓰고, 벽 레이어는 화살 프리팹의 설정을 읽되 알 수 없으면 조준선에 지정한 레이어(`PvpWall` 포함)를 써서 조준선과 실제 판정이 같은 기준을 쓰게 했습니다.

단순한 선 그리기 보정이 아니라, 화면에 보여 주는 예측과 실제 전투 판정이 같은 기준을 공유해야 한다는 설계 문제였습니다.

## 데모에서 남은 한계

난반사는 의도적으로 예측할 수 없게 튀므로, 난반사 증강이 붙은 화살은 첫 벽 뒤의 경로를 조준선으로 보여 주지 못합니다.

## 코드에서 확인할 수 있는 지점

- `AimLineRenderer`: 발사 기준을 모아 조준선 그리기
- `AimBouncePath`, `AimBounceCount`: 조준선이 지나는 점과 반사 횟수 계산
- `ProjectileWallBounce`: 실제 화살과 조준선이 함께 쓰는 벽 반사 규칙
- `IProjectileAimPredictionProvider`: 실제 발사 기준 제공 계약
- `NetworkProjectileFireHandler`, `ProjectileShooter`: PvP·로컬 각각의 발사 기준 제공
