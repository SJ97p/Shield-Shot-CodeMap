using System;
using System.Collections.Generic;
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

        [Header("Terrain Provider")]
        [SerializeField] private ElementFieldTerrainProvider _terrainProvider;

        [Header("Terrain Rules")]
        [SerializeField] private bool _useTerrainRules = true;
        [SerializeField, Range(0f, 0.5f)] private float _sandEdgeBand = 0.08f;
        [SerializeField] private Rect _waterRect = new Rect(0.4f, 0.45f, 0.2f, 0.1f);
        [SerializeField] private Rect _grassRect = new Rect(0.15f, 0.15f, 0.2f, 0.2f);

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

        public Vector2 CellWorldSize => new Vector2(
            FieldWorldSize.x / Mathf.Max(1, _cellCount.x),
            FieldWorldSize.y / Mathf.Max(1, _cellCount.y)
        );

        public float CellSize => Mathf.Min(CellWorldSize.x, CellWorldSize.y);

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

            if (_terrainProvider == null)
            {
                _terrainProvider = FindFirstObjectByType<ElementFieldTerrainProvider>();
            }

            BuildGrid();
        }

        private void Update()
        {
            TickActiveCells(Time.deltaTime);
        }
        private void Reset()
        {
            _terrainProvider = FindFirstObjectByType<ElementFieldTerrainProvider>();
        }
        private void BuildGrid()
        {
            _cells.Clear();
            _activeCells.Clear();
            _activeCellBuffer.Clear();
            _reactionPainter = new ElementFieldReactionPainter(this);
            RefreshTerrainProviderAreas();
            _cellData = new ElementFieldCellData[
                Mathf.Max(1, _cellCount.x),
                Mathf.Max(1, _cellCount.y)
            ];

            for (int x = 0; x < _cellData.GetLength(0); x++)
            {
                for (int y = 0; y < _cellData.GetLength(1); y++)
                {
                    Vector2Int coord = new Vector2Int(x, y);
                    _cellData[x, y] = new ElementFieldCellData(coord, ResolveTerrain(coord));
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

        /// <summary>월드 위치의 칸 하나에 속성을 칠한다.</summary>
        public void Paint(Vector3 worldPosition, ElementType element, float duration)
        {
            Paint(worldPosition, new ElementPaintContext(element), duration);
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

        /// <summary>월드 위치를 중심으로 반경 안의 칸들에 속성을 칠한다.</summary>
        public void PaintCircle(Vector3 worldPosition, ElementType element, float duration, float radius)
        {
            PaintCircle(worldPosition, new ElementPaintContext(element), duration, radius);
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
        /// <summary>모든 칸의 지형을 지정한 종류로 바꾸고 칸마다 변경을 알린다.</summary>
        public void FillTerrain(TerrainElementType terrain)
        {
            if (_cellData == null)
            {
                return;
            }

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
            float cellSize = Mathf.Min(CellWorldSize.x, CellWorldSize.y);
            int cellRadius = Mathf.CeilToInt(radius / cellSize);
            Vector2Int center = WorldToCell(worldPosition);
            int candidateCells = 0;
            int validCells = 0;
            int grassCells = 0;

            for (int x = -cellRadius; x <= cellRadius; x++)
            {
                for (int y = -cellRadius; y <= cellRadius; y++)
                {
                    Vector2Int coord = center + new Vector2Int(x, y);
                    Vector3 cellPosition = CellToWorld(coord);

                    Vector3 localCellPosition = FieldSpace.InverseTransformPoint(cellPosition);
                    Vector3 localPaintPosition = FieldSpace.InverseTransformPoint(worldPosition);
                    Vector2 flatDelta = new Vector2(
                        localCellPosition.x - localPaintPosition.x,
                        localCellPosition.z - localPaintPosition.z
                    );

                    if (flatDelta.sqrMagnitude > radius * radius)
                    {
                        continue;
                    }

                    candidateCells++;

                    if (TryGetCellData(coord, out ElementFieldCellData data))
                    {
                        validCells++;

                        if (data.TerrainElement == TerrainElementType.Grass)
                        {
                            grassCells++;
                        }
                    }

                    PaintCell(coord, paintContext, duration);
                }
            }

            if (_logReactionPaint)
            {
                Debug.Log(
                    $"[ElementFieldGrid] PaintCircle request. World: {worldPosition}, CenterCell: {center}, " +
                    $"Radius: {radius:0.00}, CellRadius: {cellRadius}, CandidateCells: {candidateCells}, " +
                    $"ValidCells: {validCells}, GrassCells: {grassCells}, Element: {paintContext.Element}, " +
                    $"Level: {paintContext.ElementLevel}, Duration: {duration:0.00}"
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
            float cellSize = Mathf.Min(CellWorldSize.x, CellWorldSize.y);
            int cellRadius = Mathf.CeilToInt(radius / cellSize);
            Vector2Int center = WorldToCell(worldPosition);

            for (int x = -cellRadius; x <= cellRadius; x++)
            {
                for (int y = -cellRadius; y <= cellRadius; y++)
                {
                    Vector2Int coord = center + new Vector2Int(x, y);
                    Vector3 cellPosition = CellToWorld(coord);

                    Vector3 localCellPosition = FieldSpace.InverseTransformPoint(cellPosition);
                    Vector3 localClearPosition = FieldSpace.InverseTransformPoint(worldPosition);
                    Vector2 flatDelta = new Vector2(
                        localCellPosition.x - localClearPosition.x,
                        localCellPosition.z - localClearPosition.z
                    );

                    if (flatDelta.sqrMagnitude > radius * radius)
                    {
                        continue;
                    }

                    ClearCell(coord);
                }
            }
        }

        /// <summary>속성이 활성화된 모든 칸을 지운다.</summary>
        public void ClearAll()
        {
            if (_cellData == null)
            {
                return;
            }

            _activeCellBuffer.Clear();
            _activeCellBuffer.AddRange(_activeCells);

            for (int i = 0; i < _activeCellBuffer.Count; i++)
            {
                ClearCell(_activeCellBuffer[i]);
            }

            _activeCells.Clear();
            _activeCellBuffer.Clear();
        }

        /// <summary>좌표가 필드 칸 범위 안인지 알려 준다.</summary>
        public bool IsValidCell(Vector2Int coord)
        {
            return coord.x >= 0 &&
                   coord.x < _cellCount.x &&
                   coord.y >= 0 &&
                   coord.y < _cellCount.y;
        }

        /// <summary>좌표를 필드 칸 범위 안으로 당겨 돌려준다.</summary>
        public Vector2Int ClampCell(Vector2Int coord)
        {
            return new Vector2Int(
                Mathf.Clamp(coord.x, 0, Mathf.Max(0, _cellCount.x - 1)),
                Mathf.Clamp(coord.y, 0, Mathf.Max(0, _cellCount.y - 1))
            );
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
            Vector3 local = FieldSpace.InverseTransformPoint(worldPosition);
            Vector2 fieldSize = FieldWorldSize;

            float normalizedX = (local.x / fieldSize.x) + 0.5f;
            float normalizedY = (local.z / fieldSize.y) + 0.5f;

            int x = Mathf.FloorToInt(normalizedX * _cellCount.x);
            int y = Mathf.FloorToInt(normalizedY * _cellCount.y);

            return new Vector2Int(x, y);
        }

        /// <summary>칸 좌표의 중심을 월드 위치로 바꾸며, 범위 검사는 하지 않는다.</summary>
        public Vector3 CellToWorld(Vector2Int coord)
        {
            Vector2 fieldSize = FieldWorldSize;
            Vector2 cellSize = CellWorldSize;

            Vector3 localPosition = new Vector3(
                -fieldSize.x * 0.5f + (coord.x + 0.5f) * cellSize.x,
                0f,
                -fieldSize.y * 0.5f + (coord.y + 0.5f) * cellSize.y
            );

            return FieldSpace.TransformPoint(localPosition);
        }

        /// <summary>칸 중심을 설계 해상도 기준의 픽셀 좌표로 바꾼다.</summary>
        public Vector2 CellToDesignPosition(Vector2Int coord)
        {
            return new Vector2(
                (coord.x + 0.5f) * (_designResolution.x / Mathf.Max(1f, _cellCount.x)),
                (coord.y + 0.5f) * (_designResolution.y / Mathf.Max(1f, _cellCount.y))
            );
        }

        /// <summary>지형 제공자가 있으면 그 값을, 없으면 사각 영역 규칙으로 칸 지형을 정한다.</summary>
        public TerrainElementType ResolveTerrain(Vector2Int coord)
        {
            if (_terrainProvider != null && TryCellToWorld(coord, out Vector3 worldPosition))
            {
                return _terrainProvider.GetTerrain(worldPosition);
            }

            if (!_useTerrainRules)
            {
                return TerrainElementType.None;
            }

            Vector2 normalized = new Vector2(
                (coord.x + 0.5f) / Mathf.Max(1f, _cellCount.x),
                (coord.y + 0.5f) / Mathf.Max(1f, _cellCount.y)
            );

            if (IsInsideRect(normalized, _waterRect))
            {
                return TerrainElementType.Water;
            }

            if (IsInsideRect(normalized, _grassRect))
            {
                return TerrainElementType.Grass;
            }

            if (normalized.x < _sandEdgeBand ||
                normalized.x > 1f - _sandEdgeBand ||
                normalized.y < _sandEdgeBand ||
                normalized.y > 1f - _sandEdgeBand)
            {
                return TerrainElementType.Sand;
            }

            return TerrainElementType.None;
        }

        private static bool IsInsideRect(Vector2 point, Rect rect)
        {
            return point.x >= rect.xMin &&
                   point.x <= rect.xMax &&
                   point.y >= rect.yMin &&
                   point.y <= rect.yMax;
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

        private void RefreshTerrainProviderAreas()
        {
            if (_terrainProvider == null)
            {
                return;
            }

            _terrainProvider.RefreshAreas();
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
            cell.Initialize(coord, ResolveTerrain(coord), CellWorldSize);
            _cells.Add(coord, cell);
        }

        /// <summary>지형 영역을 다시 읽어 모든 칸의 지형을 덮어쓰며, 변경 알림은 보내지 않는다.</summary>
        [ContextMenu("Refresh Terrain Data")]
        public void RefreshTerrainData()
        {
            if (_terrainProvider != null)
            {
                _terrainProvider.RefreshAreas();
            }

            if (_cellData == null)
            {
                return;
            }

            for (int x = 0; x < _cellData.GetLength(0); x++)
            {
                for (int y = 0; y < _cellData.GetLength(1); y++)
                {
                    Vector2Int coord = new Vector2Int(x, y);
                    ElementFieldCellData data = _cellData[x, y];

                    data.TerrainElement = ResolveTerrain(coord);
                    _cellData[x, y] = data;
                }
            }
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
