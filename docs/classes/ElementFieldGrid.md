# ElementFieldGrid — 전장의 칸과 속성 상태를 기억하는 중심 클래스

> 단계: 6 전장이 반응한다 · 시스템 문서: [칸 단위 속성 필드](../systems/element-field-grid.md)

## 맡은 일

속성 필드의 기준 좌표계와 칸 데이터를 관리합니다. `WorldToCell`, `CellToWorld`, `Paint`, `PaintCircle`로 화살 궤적·지형 반응·필드 효과가 모두 같은 칸 기준을 쓰게 합니다. 좌표와 칸을 바꾸는 계산은 `CellGrid`가 맡습니다. 번지고 어는 반응은 `ElementFieldReactionPainter`가 칠하고, 퍼지는 중인 확산도 기억해 같은 칸에서 같은 확산이 겹쳐 시작되지 않게 합니다. 연결된 물웅덩이를 한 번에 얼리는 탐색(`FreezeConnectedWaterTerrain`)도 그곳에 있습니다.

## 설계 이유

보이는 오브젝트가 아니라 데이터 격자가 전투 판정과 지형 반응의 기준이 되게 했습니다. 전장 모든 칸을 GameObject·Collider로 두면 상태 관리 비용과 좌표 기준이 복잡해지기 때문입니다. 화살·몬스터·벽의 물리 충돌은 그대로 둡니다.

## 소스

- `src/Assets/_Project/_Scripts/GameplayCore/Field/Element/ElementFieldGrid.cs`
- `src/Assets/_Project/_Scripts/GameplayCore/Field/Element/ElementFieldReactionPainter.cs`
- `src/Assets/_Project/_Scripts/Core/Geometry/CellGrid.cs`
