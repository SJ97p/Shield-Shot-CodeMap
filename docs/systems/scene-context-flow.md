# 로비에서 전투, 다시 로비로 — 씬 전환 구조

> 단계: 2 판 고르기 · [기획 지도](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=select/sceneFlow)

## 의도 — 어떤 경험을 주고 싶었나

로비에서 전투로, 전투에서 결과로, PvP가 끝나면 다시 로비로 — 한 판의 흐름이 끊기거나 꼬이지 않고 이어져야 했습니다.

## 설계 — 그 경험을 위해 정한 규칙

- 로비·인게임·PvP·로딩 씬은 각기 다른 진입 데이터를 받지만, 진입과 종료는 같은 규칙을 따릅니다.
- 씬 사이에 넘길 데이터는 전환할 때 한 묶음으로 넘깁니다.

## 구조 — 규칙을 지키려고 만든 구조

씬 전환의 뼈대는 직접 만들었고, 서버 연동과 로딩 화면은 팀원이 이 위에 얹었습니다. 씬마다 `BaseSceneController`를 상속한 컨트롤러가 전환 데이터를 받아 초기화합니다.

```text
SceneFlowManager
→ SceneTransitionData
→ 로딩 씬
→ 대상 씬 컨트롤러 (BaseSceneController 상속)
→ 이 씬을 목적지로 한 전환 데이터만 받아 초기화 (없으면 빈 데이터)
→ 진입
```

## 만들며 막힌 문제와 해결

- **문제:** 씬마다 진입·종료 규칙이 다르면 로비 → 전투, 전투 → 결과, PvP 종료 → 로비 복귀 같은 흐름이 쉽게 꼬였습니다.<br>
  **해결:** 화면 하나하나를 고치기보다, 모든 씬이 같은 수명 규칙을 따르도록 공통 컨트롤러와 전환 데이터를 먼저 정했습니다.

## 코드에서 확인할 수 있는 지점

- `SceneFlowManager`: 씬 전환 진입점
- `SceneTransitionData`: 목적지 씬과 씬 사이에 넘기는 데이터
- `BaseSceneController`와 씬별 컨트롤러(`LoadingSceneController`, `PvpBattleSceneController` 등)
