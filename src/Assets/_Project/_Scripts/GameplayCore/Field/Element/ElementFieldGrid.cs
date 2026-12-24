using System;
using System.Collections.Generic;
using Shield_Shot.Core.Geometry;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    /// <summary>칸마다 지형과 칠해진 속성, 남은 시간을 관리하고 속성 반응을 적용한다.</summary>
    public class ElementFieldGrid : MonoBehaviour
    {
        public static ElementFieldGrid Instance { get; private set; }

        public event Action<Vector2Int, ElementFieldCellData, ElementReactionResult> CellChanged;
        public event Action<Vector2Int, ElementFieldCellData> CellCleared;
        public event Action<Vector2Int, ElementFieldCellData> TerrainChanged;

        [Header("Design Space")]
        [SerializeField] private Vector2Int _designResolution = new Vector2Int(1080, 1920);
        [SerializeField] private Vector2Int _cellCount = new Vector2Int(27, 48);
        [SerializeField, Min(1f)] private float _pixelsPerWorldUnit = 100f;
        [SerializeField] private Transform _fieldSpace;

        [Header("Cell")]
        [SerializeField] private ElementFieldCell _cellPrefab;
        [SerializeField] private bool _generateCellObjects = false;
        [SerializeField] private bool _syncDebugCellObjects = true;

        [Header("Generated Cells")]
        [SerializeField] private Transform _cellRoot;

        [Header("Reaction Debug")]
        [SerializeField] private bool _logReactionPaint = true;

        [Header("Ongoing Reactions")]
        [SerializeField] private bool _refreshHotWindFireWhileActive = true;
        [SerializeField, Min(0.05f)] private float _hotWindFireRefreshInterval = 0.35f;
        [SerializeField, Min(0.05f)] private float _hotWindFireBaseDuration = 0.9f;

        private readonly Dictionary<Vector2Int, ElementFieldCell> _cells = new();
        private readonly HashSet<Vector2Int> _activeCells = new();
        private readonly List<Vector2Int> _activeCellBuffer = new();
        private ElementFieldReactionPainter _reactionPainter;
        private ElementFieldCellData[,] _cellData;

        public Vector2 FieldWorldSize => new Vector2(
            _designResolution.x / _pixelsPerWorldUnit,
            _designResolution.y / _pixelsPerWorldUnit
        );

        public Vector2Int CellCount => _cellCount;
        public Transform FieldSpace => _fieldSpace != null ? _fieldSpace : transform;
        public Vector3 FieldCenter => FieldSpace.TransformPoint(Vector3.zero);

        /// <summary>필드 크기와 칸 개수만으로 계산하는 격자 값이다. 위치는 필드 공간의 평면 좌표로 주고받는다.</summary>
        public CellGrid Cells => new CellGrid(FieldWorldSize, _cellCount);

        public Vector2 CellWorldSize => Cells.CellSize;

        public float CellSize => Cells.MinCellSize;

        internal bool LogReactionPaint => _logReactionPaint;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (_fieldSpace == null)
            {
                _fieldSpace = transform;
            }

            if (_cellRoot == null)
            {
                _cellRoot = transform;
            }

            BuildGrid();
        }

        private void OnDisable()
        {
            // 컴포넌트만 꺼지면 코루틴이 저절로 멈추지 않는다. 중복 인스턴스는 준비 전에 파괴되어 칠 담당이 없다.
            _reactionPainter?.StopAllSpreads();
        }

        private void Update()
        {
            TickActiveCells(Time.deltaTime);
        }
        private void BuildGrid()
        {
            _cells.Clear();
            _activeCells.Clear();
            _activeCellBuffer.Clear();
            _reactionPainter = new ElementFieldReactionPainter(this);
            _cellData = new ElementFieldCellData[
                Mathf.Max(1, _cellCount.x),
                Mathf.Max(1, _cellCount.y)
            ];

            for (int x = 0; x < _cellData.GetLength(0); x++)
            {
                for (int y = 0; y < _cellData.GetLength(1); y++)
                {
                    Vector2Int coord = new Vector2Int(x, y);
                    _cellData[x, y] = new ElementFieldCellData(coord, TerrainElementType.None);
                }
            }

            if (!_generateCellObjects)
            {
                return;
            }

            if (_cellPrefab == null)
            {
                Debug.LogWarning("[ElementFieldGrid] Cell prefab is missing.");
                return;
            }

            for (int x = 0; x < _cellCount.x; x++)
            {
                for (int y = 0; y < _cellCount.y; y++)
                {
                    Vector2Int coord = new Vector2Int(x, y);
                    CreateDebugCellObject(coord);
                }
            }
        }

        /// <summary>월드 위치의 칸에 단계와 배율을 담은 속성을 칠해 반응을 적용한다.</summary>
        public void Paint(Vector3 worldPosition, ElementPaintContext paintContext, float duration)
        {
            Vector2Int coord = WorldToCell(worldPosition);

            if (_logReactionPaint)
            {
                string terrainText = TryGetCellData(coord, out ElementFieldCellData data)
                    ? data.TerrainElement.ToString()
                    : "Invalid";

                Debug.Log(
                    $"[ElementFieldGrid] Paint request. World: {worldPosition}, Cell: {coord}, " +
                    $"Terrain: {terrainText}, Element: {paintContext.Element}, " +
                    $"Level: {paintContext.ElementLevel}, Duration: {duration:0.00}"
                );
            }

            PaintCell(coord, paintContext, duration);
        }

        /// <summary>칸의 지형을 바꾸고 TerrainChanged를 알리며, 범위 밖은 무시한다.</summary>
        public void SetTerrainCell(Vector2Int coord, TerrainElementType terrain)
        {
            if (!IsValidCell(coord) || _cellData == null)
            {
                return;
            }

            ElementFieldCellData data = _cellData[coord.x, coord.y];
            data.TerrainElement = terrain;
            _cellData[coord.x, coord.y] = data;

            if (_syncDebugCellObjects && _cells.TryGetValue(coord, out ElementFieldCell cell))
            {
                cell.SetTerrainElement(terrain);
            }

            TerrainChanged?.Invoke(coord, data);
        }
        /// <summary>퍼지는 중인 확산을 멈추고 모든 칸의 지형을 지정한 종류로 바꾸며 칸마다 변경을 알린다.</summary>
        public void FillTerrain(TerrainElementType terrain)
        {
            if (_cellData == null)
            {
                return;
            }

            _reactionPainter.StopAllSpreads();

            for (int x = 0; x < _cellData.GetLength(0); x++)
            {
                for (int y = 0; y < _cellData.GetLength(1); y++)
                {
                    SetTerrainCell(new Vector2Int(x, y), terrain);
                }
            }
        }

        /// <summary>반경 안의 칸들에 단계와 배율을 담은 속성을 칠해 각 칸에 반응을 적용한다.</summary>
        public void PaintCircle(Vector3 worldPosition, ElementPaintContext paintContext, float duration, float radius)
        {
            foreach (Vector2Int coord in Cells.CellsInCircle(WorldToFieldPlane(worldPosition), radius))
            {
                PaintCell(coord, paintContext, duration);
            }

            if (_logReactionPaint)
            {
                Debug.Log(
                    $"[ElementFieldGrid] PaintCircle request. World: {worldPosition}, " +
                    $"CenterCell: {WorldToCell(worldPosition)}, Radius: {radius:0.00}, " +
                    $"Element: {paintContext.Element}, Level: {paintContext.ElementLevel}, Duration: {duration:0.00}"
                );
            }
        }

        /// <summary>좌표의 칸 정보를 돌려주며, 범위 밖이면 false를 준다.</summary>
        public bool TryGetCellData(Vector2Int coord, out ElementFieldCellData data)
        {
            if (!IsValidCell(coord) || _cellData == null)
            {
                data = default;
                return false;
            }

            data = _cellData[coord.x, coord.y];
            return true;
        }

        /// <summary>월드 위치가 속한 칸의 정보를 돌려주며, 필드 밖이면 false를 준다.</summary>
        public bool TryGetCellData(Vector3 worldPosition, out ElementFieldCellData data)
        {
            return TryGetCellData(WorldToCell(worldPosition), out data);
        }

        /// <summary>월드 위치의 칸 오브젝트를 찾으며, 칸 오브젝트를 만들지 않았으면 false다.</summary>
        public bool TryGetCell(Vector3 worldPosition, out ElementFieldCell cell)
        {
            Vector2Int coord = WorldToCell(worldPosition);
            return _cells.TryGetValue(coord, out cell);
        }
        /// <summary>월드 위치가 속한 칸의 속성을 지운다.</summary>
        public void Clear(Vector3 worldPosition)
        {
            ClearCell(WorldToCell(worldPosition));
        }

        /// <summary>지정한 좌표 칸의 속성을 지우고 CellCleared를 알린다.</summary>
        public void ClearCellAt(Vector2Int coord)
        {
            ClearCell(coord);
        }

        /// <summary>월드 위치 반경 안 칸들의 속성을 지운다.</summary>
        public void ClearCircle(Vector3 worldPosition, float radius)
        {
            foreach (Vector2Int coord in Cells.CellsInCircle(WorldToFieldPlane(worldPosition), radius))
            {
                ClearCell(coord);
            }
        }

        /// <summary>좌표가 필드 칸 범위 안인지 알려 준다.</summary>
        public bool IsValidCell(Vector2Int coord)
        {
            return Cells.Contains(coord);
        }

        /// <summary>좌표를 필드 칸 범위 안으로 당겨 돌려준다.</summary>
        public Vector2Int ClampCell(Vector2Int coord)
        {
            return Cells.Clamp(coord);
        }

        /// <summary>칸 중심의 월드 위치를 구하며, 범위 밖 좌표면 false를 준다.</summary>
        public bool TryCellToWorld(Vector2Int coord, out Vector3 worldPosition)
        {
            if (!IsValidCell(coord))
            {
                worldPosition = default;
                return false;
            }

            worldPosition = CellToWorld(coord);
            return true;
        }

        /// <summary>월드 위치를 칸 좌표로 바꾸며, 필드 밖이면 범위를 벗어난 값을 준다.</summary>
        public Vector2Int WorldToCell(Vector3 worldPosition)
        {
            return Cells.PositionToCell(WorldToFieldPlane(worldPosition));
        }

        /// <summary>월드 위치를 소수 칸 좌표로 바꾼다. 정수 값이 칸 중심이다.</summary>
        public Vector2 WorldToCellPoint(Vector3 worldPosition)
        {
            return Cells.PositionToCellPoint(WorldToFieldPlane(worldPosition));
        }

        /// <summary>칸 좌표의 중심을 월드 위치로 바꾸며, 범위 검사는 하지 않는다.</summary>
        public Vector3 CellToWorld(Vector2Int coord)
        {
            return FieldPlaneToWorld(Cells.CellToPosition(coord));
        }

        /// <summary>소수 칸 좌표를 월드 위치로 바꾼다. 정수 값이 칸 중심이다.</summary>
        public Vector3 CellPointToWorld(Vector2 cellPoint)
        {
            return FieldPlaneToWorld(Cells.CellPointToPosition(cellPoint));
        }

        private Vector2 WorldToFieldPlane(Vector3 worldPosition)
        {
            Vector3 local = FieldSpace.InverseTransformPoint(worldPosition);
            return new Vector2(local.x, local.z);
        }

        private Vector3 FieldPlaneToWorld(Vector2 planePosition)
        {
            return FieldSpace.TransformPoint(new Vector3(planePosition.x, 0f, planePosition.y));
        }

        private void PaintCell(Vector2Int coord, ElementPaintContext paintContext, float duration)
        {
            if (_cellData == null)
            {
                return;
            }

            _reactionPainter.Paint(coord, paintContext, duration);
        }

        /// <summary>반응 계산이 끝난 칸 값을 저장해 활성 칸으로 올리고 CellChanged를 알린다.</summary>
        internal void CommitPaintedCell(
            Vector2Int coord,
            ElementFieldCellData data,
            ElementReactionResult reaction,
            ElementType paintedElement,
            float paintedDuration)
        {
            _cellData[coord.x, coord.y] = data;
            _activeCells.Add(coord);

            if (_syncDebugCellObjects && _cells.TryGetValue(coord, out ElementFieldCell cell))
            {
                cell.ApplyElement(paintedElement, paintedDuration);
            }

            CellChanged?.Invoke(coord, data, reaction);
        }

        /// <summary>얼어붙은 칸 값을 저장하고 TerrainChanged, CellChanged 순서로 알린다.</summary>
        internal void CommitFrozenCell(
            Vector2Int coord,
            ElementFieldCellData data,
            ElementReactionResult reaction,
            float freezeDuration)
        {
            _cellData[coord.x, coord.y] = data;
            _activeCells.Add(coord);

            if (_syncDebugCellObjects && _cells.TryGetValue(coord, out ElementFieldCell cell))
            {
                cell.SetTerrainElement(TerrainElementType.Ice);
                cell.ApplyElement(ElementType.Ice, freezeDuration);
            }

            TerrainChanged?.Invoke(coord, data);
            CellChanged?.Invoke(coord, data, reaction);
        }

        private void ClearCell(Vector2Int coord)
        {
            if (!IsValidCell(coord) || _cellData == null)
            {
                return;
            }

            ElementFieldCellData data = _cellData[coord.x, coord.y];
            data.Clear();
            _cellData[coord.x, coord.y] = data;
            _activeCells.Remove(coord);
            _reactionPainter.ForgetCell(coord);

            if (_syncDebugCellObjects && _cells.TryGetValue(coord, out ElementFieldCell cell))
            {
                cell.ClearElement();
            }

            CellCleared?.Invoke(coord, data);
        }

        private void TickActiveCells(float deltaTime)
        {
            if (_activeCells.Count == 0 || _cellData == null)
            {
                return;
            }

            _activeCellBuffer.Clear();
            _activeCellBuffer.AddRange(_activeCells);

            for (int i = 0; i < _activeCellBuffer.Count; i++)
            {
                Vector2Int coord = _activeCellBuffer[i];

                if (!IsValidCell(coord))
                {
                    _activeCells.Remove(coord);
                    continue;
                }

                ElementFieldCellData data = _cellData[coord.x, coord.y];

                if (!data.IsActive)
                {
                    ClearCell(coord);
                    continue;
                }

                data.RemainingTime -= deltaTime;

                if (data.RemainingTime <= 0f)
                {
                    ClearCell(coord);
                    continue;
                }

                _cellData[coord.x, coord.y] = data;

                if (_refreshHotWindFireWhileActive)
                {
                    _reactionPainter.TickHotWind(
                        coord,
                        data,
                        _hotWindFireRefreshInterval,
                        _hotWindFireBaseDuration
                    );
                }
            }
        }

        private void CreateDebugCellObject(Vector2Int coord)
        {
            Vector3 worldPosition = CellToWorld(coord);

            ElementFieldCell cell = Instantiate(
                _cellPrefab,
                worldPosition,
                _fieldSpace.rotation,
                _cellRoot
            );

            cell.name = $"ElementCell_{coord.x}_{coord.y}";
            cell.Initialize(coord, _cellData[coord.x, coord.y].TerrainElement, CellWorldSize);
            _cells.Add(coord, cell);
        }

        private void OnDrawGizmosSelected()
        {
            Transform space = _fieldSpace != null ? _fieldSpace : transform;
            Vector2 fieldSize = new Vector2(
                _designResolution.x / Mathf.Max(1f, _pixelsPerWorldUnit),
                _designResolution.y / Mathf.Max(1f, _pixelsPerWorldUnit)
            );

            Vector3 bottomLeft = space.TransformPoint(new Vector3(-fieldSize.x * 0.5f, 0f, -fieldSize.y * 0.5f));
            Vector3 bottomRight = space.TransformPoint(new Vector3(fieldSize.x * 0.5f, 0f, -fieldSize.y * 0.5f));
            Vector3 topRight = space.TransformPoint(new Vector3(fieldSize.x * 0.5f, 0f, fieldSize.y * 0.5f));
            Vector3 topLeft = space.TransformPoint(new Vector3(-fieldSize.x * 0.5f, 0f, fieldSize.y * 0.5f));

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(bottomLeft, bottomRight);
            Gizmos.DrawLine(bottomRight, topRight);
            Gizmos.DrawLine(topRight, topLeft);
            Gizmos.DrawLine(topLeft, bottomLeft);
        }
    }
}
