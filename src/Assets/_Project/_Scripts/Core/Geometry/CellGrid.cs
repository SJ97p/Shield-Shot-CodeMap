using UnityEngine;

namespace Shield_Shot.Core.Geometry
{
    /// <summary>평면을 같은 크기의 칸으로 나눈 격자다. 평면의 원점은 격자 중심이고 칸 (0, 0)은 왼쪽 아래다.</summary>
    public readonly struct CellGrid
    {
        /// <summary>격자 전체의 가로와 세로 길이다.</summary>
        public readonly Vector2 Size;

        /// <summary>가로와 세로의 칸 개수다.</summary>
        public readonly Vector2Int CellCount;

        /// <summary>전체 크기와 칸 개수로 격자를 만든다.</summary>
        public CellGrid(Vector2 size, Vector2Int cellCount)
        {
            Size = size;
            CellCount = cellCount;
        }

        /// <summary>칸 하나의 가로와 세로 길이다.</summary>
        public Vector2 CellSize => new Vector2(
            Size.x / Mathf.Max(1, CellCount.x),
            Size.y / Mathf.Max(1, CellCount.y)
        );

        /// <summary>칸의 가로와 세로 가운데 짧은 쪽 길이다.</summary>
        public float MinCellSize
        {
            get
            {
                Vector2 cellSize = CellSize;
                return Mathf.Min(cellSize.x, cellSize.y);
            }
        }

        /// <summary>칸 좌표가 격자 범위 안인지 알려 준다.</summary>
        public bool Contains(Vector2Int cell)
        {
            return cell.x >= 0 &&
                   cell.x < CellCount.x &&
                   cell.y >= 0 &&
                   cell.y < CellCount.y;
        }

        /// <summary>칸 좌표를 격자 범위 안으로 당겨 돌려준다.</summary>
        public Vector2Int Clamp(Vector2Int cell)
        {
            return new Vector2Int(
                Mathf.Clamp(cell.x, 0, Mathf.Max(0, CellCount.x - 1)),
                Mathf.Clamp(cell.y, 0, Mathf.Max(0, CellCount.y - 1))
            );
        }

        /// <summary>평면 위치가 속한 칸 좌표를 주며, 격자 밖이면 범위를 벗어난 값을 준다.</summary>
        public Vector2Int PositionToCell(Vector2 position)
        {
            float normalizedX = (position.x / Size.x) + 0.5f;
            float normalizedY = (position.y / Size.y) + 0.5f;

            return new Vector2Int(
                Mathf.FloorToInt(normalizedX * CellCount.x),
                Mathf.FloorToInt(normalizedY * CellCount.y)
            );
        }

        /// <summary>평면 위치를 소수 칸 좌표로 바꾼다. 정수 값이 칸 중심이다.</summary>
        public Vector2 PositionToCellPoint(Vector2 position)
        {
            return new Vector2(
                ((position.x / Size.x) + 0.5f) * CellCount.x - 0.5f,
                ((position.y / Size.y) + 0.5f) * CellCount.y - 0.5f
            );
        }

        /// <summary>칸 중심의 평면 위치를 주며, 범위 검사는 하지 않는다.</summary>
        public Vector2 CellToPosition(Vector2Int cell)
        {
            return CellPointToPosition(cell);
        }

        /// <summary>소수 칸 좌표를 평면 위치로 바꾼다. 정수 값이 칸 중심이다.</summary>
        public Vector2 CellPointToPosition(Vector2 cellPoint)
        {
            Vector2 cellSize = CellSize;

            return new Vector2(
                -Size.x * 0.5f + (cellPoint.x + 0.5f) * cellSize.x,
                -Size.y * 0.5f + (cellPoint.y + 0.5f) * cellSize.y
            );
        }

        /// <summary>칸 영역의 중심을 평면 위치로 준다.</summary>
        public Vector2 RectCenter(RectInt cells)
        {
            Vector2 cellSize = CellSize;

            return new Vector2(
                -Size.x * 0.5f + (cells.x + cells.width * 0.5f) * cellSize.x,
                -Size.y * 0.5f + (cells.y + cells.height * 0.5f) * cellSize.y
            );
        }

        /// <summary>칸 영역의 가로와 세로 길이를 준다.</summary>
        public Vector2 RectSize(RectInt cells)
        {
            Vector2 cellSize = CellSize;
            return new Vector2(cells.width * cellSize.x, cells.height * cellSize.y);
        }

        /// <summary>중심에서 반경 안에 칸 중심이 드는 칸들을 차례로 준다. 격자 밖의 칸도 나오므로 쓰는 쪽이 거른다.</summary>
        public CircleCells CellsInCircle(Vector2 center, float radius)
        {
            return new CircleCells(this, center, radius);
        }

        /// <summary>원 안의 칸을 할당 없이 foreach로 도는 열거자다.</summary>
        public struct CircleCells
        {
            private readonly CellGrid _grid;
            private readonly Vector2 _center;
            private readonly float _sqrRadius;
            private readonly Vector2Int _centerCell;
            private readonly int _cellRadius;
            private int _x;
            private int _y;
            private Vector2Int _current;

            /// <summary>격자와 원으로 열거자를 만든다.</summary>
            public CircleCells(CellGrid grid, Vector2 center, float radius)
            {
                _grid = grid;
                _center = center;
                _sqrRadius = radius * radius;
                _centerCell = grid.PositionToCell(center);
                _cellRadius = Mathf.CeilToInt(radius / Mathf.Max(0.0001f, grid.MinCellSize));
                _x = -_cellRadius;
                _y = -_cellRadius;
                _current = default;
            }

            /// <summary>지금 가리키는 칸 좌표다.</summary>
            public Vector2Int Current => _current;

            /// <summary>foreach가 쓰도록 자신을 돌려준다.</summary>
            public CircleCells GetEnumerator()
            {
                return this;
            }

            /// <summary>원 안의 다음 칸으로 옮기고, 더 없으면 false를 준다.</summary>
            public bool MoveNext()
            {
                while (_x <= _cellRadius)
                {
                    while (_y <= _cellRadius)
                    {
                        Vector2Int cell = _centerCell + new Vector2Int(_x, _y);
                        _y++;

                        if ((_grid.CellToPosition(cell) - _center).sqrMagnitude > _sqrRadius)
                        {
                            continue;
                        }

                        _current = cell;
                        return true;
                    }

                    _y = -_cellRadius;
                    _x++;
                }

                return false;
            }
        }
    }
}
