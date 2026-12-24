# ElementReactionResolver — 속성끼리 만났을 때의 반응 규칙

> 단계: 6 전장이 반응한다 · 시스템 문서: [칸 단위 속성 필드](../systems/element-field-grid.md)

## 맡은 일

기존 지형·속성과 새로 들어온 속성이 만났을 때 어떤 반응을 낼지 정합니다. 불 번짐, 바람과 사막의 열풍, 물·얼음 동결 같은 규칙의 중심입니다. 칠한 뒤의 칸 값(`ApplyPaint`), 확산을 새로 시작할 수 있는지(`CanStartSpread`), 어느 칸으로 퍼질 수 있는지(`CanSpreadTo`)도 여기서 정합니다. 빙결 중인 얼음 지형에 얼음이 또 들어오면 둔화로 바꾸지 않고 다시 얼리기 반응을 냅니다.

## 설계 이유

반응 규칙이 격자 안에 박히면 지형 테마나 속성을 더할 때마다 격자를 고쳐야 합니다. 규칙을 칸 칠하기와 분리해, 규칙만 바꿀 수 있게 했습니다.

## 소스

- `src/Assets/_Project/_Scripts/GameplayCore/Field/Element/ElementReactionResolver.cs`
