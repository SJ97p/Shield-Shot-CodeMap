# 두 화면에 같은 전장 — 시드 기반 전장 생성

> 단계: 8 1대1 결투 (3 전장 열기의 랜덤 필드를 PvP로 확장) · 문제와 판단: [상대 화살은 막고 내 화살은 맞히는 1대1 결투](https://sj97p.github.io/Shield-Shot-CodeMap/#case=fusion-pvp) · [기획 지도](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=duel)

## 의도 — 어떤 경험을 주고 싶었나

혼자 할 때는 판마다 다른 전장이 재미의 중심이었습니다. 1대1에서도 랜덤 전장은 유지하되, 두 플레이어는 같은 전장을 보고 싸워야 했습니다.

## 설계 — 그 경험을 위해 정한 규칙

- 지형·물웅덩이·반사벽은 PvP에서도 판마다 새로 만듭니다.
- 두 화면의 전장 결과는 같아야 합니다. 다르면 전투 판정과 화면이 어긋납니다.

## 구조 — 규칙을 지키려고 만든 구조

모든 칸의 상태를 네트워크로 보내지 않고, 시드와 생성 규칙을 공유해 같은 결과를 각자 만들게 했습니다. 시드를 제한 시간 안에 받지 못한 화면은 다른 전장으로 싸우게 되므로, 대전을 이어 가지 않고 로비로 돌아갑니다.

```text
StateAuthority
→ ArenaSeed 생성
→ 네트워크 상태로 공유
→ 각 화면이 같은 시드로 지형 생성
→ 같은 물웅덩이·벽·테마 재현
```

## 데모에서 남은 한계

전장 생성은 두 화면이 같게 맞췄지만, 전투 중 바뀌는 칸의 활성 상태는 네트워크 상태로 올리지 않았습니다. 이 상태를 판정에 쓸지는 기획이 정해지지 않은 채 데모를 마쳤습니다.

## 코드에서 확인할 수 있는 지점

- `PvpMatchStateController`, `PvpBattleSceneController`: `ArenaSeed` 공유와 전장 생성 시작
- `ArenaTerrainPainter`, `ArenaPondPlacer`: 시드·테마 기반 지형 생성과 물웅덩이 배치
- `ArenaRandomReflectWallBuilder`, `CellRectPlacer`: 시드 기반 반사벽 생성과 겹치지 않는 칸 고르기
