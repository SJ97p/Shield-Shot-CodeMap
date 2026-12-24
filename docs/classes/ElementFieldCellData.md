# ElementFieldCellData — 칸 하나의 지형과 속성 상태

> 단계: 6 전장이 반응한다 · 시스템 문서: [칸 단위 속성 필드](../systems/element-field-grid.md)

## 맡은 일

칸 하나의 지형과 현재 속성, 속성 단계, 남은 시간, 마지막 반응을 담는 데이터입니다.

## 설계 이유

연출과 게임 상태가 섞이면 효과 판정과 지형 칠하기가 서로 영향을 줍니다. 상태는 이 데이터에만 두고, 연출·효과·지형 시스템이 각자 필요한 값을 읽게 했습니다.

## 소스

- `src/Assets/_Project/_Scripts/GameplayCore/Field/Element/ElementFieldCellData.cs`
