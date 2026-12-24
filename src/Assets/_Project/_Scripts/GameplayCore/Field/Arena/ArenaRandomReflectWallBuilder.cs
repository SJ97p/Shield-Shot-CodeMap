using System.Collections.Generic;
using Shield_Shot.Core.Geometry;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    /// <summary>시드에 따라 필드 안에 반사용 벽을 무작위로 배치한다.</summary>
    public sealed class ArenaRandomReflectWallBuilder : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ArenaBoundaryBuilder _boundaryBuilder;
        [SerializeField] private ElementFieldGrid _fieldGrid;
        [SerializeField] private ArenaSpawnPointProvider _spawnPointProvider;
        [SerializeField] private Transform _fieldSpace;
        [SerializeField] private Transform _wallRoot;
        [SerializeField] private GameObject _wallPrefab;

        [Header("Seed")]
        [SerializeField] private int _seed = 12345;
        [SerializeField] private bool _buildOnAwake;
        [SerializeField] private bool _randomizeSeedOnAwake;

        [Header("Wall Count")]
        [SerializeField, Min(0)] private int _minWallCount = 1;
        [SerializeField, Min(0)] private int _maxWallCount = 5;

        [Header("Cell Size")]
        [SerializeField, Min(1)] private int _minHorizontalCells = 4;
        [SerializeField, Min(1)] private int _maxHorizontalCells = 6;
        [SerializeField, Min(1)] private int _verticalCells = 2;

        [Header("Placement Rules")]
        [SerializeField, Min(0)] private int _edgePaddingCells = 2;
        [SerializeField, Min(0)] private int _reservedCellPadding = 3;
        [SerializeField, Min(0)] private int _wallSpacingCells = 1;
        [SerializeField, Min(1)] private int _maxPlacementAttemptsPerWall = 40;
        [SerializeField] private Vector2Int[] _reservedCells =
        {
            new Vector2Int(4, 2),
            new Vector2Int(13, 4),
            new Vector2Int(13, 43)
        };

        [Header("Wall Settings")]
        [SerializeField, Min(0.01f)] private float _wallHeight = 1.5f;
        [SerializeField] private bool _clearExistingGeneratedWalls = true;
        [SerializeField] private bool _overrideGeneratedWallLayer = true;
        [SerializeField] private string _generatedWallLayerName = "Wall";

        [Header("Material Tiling")]
        [SerializeField] private bool _fitGeneratedWallMaterialTiling = true;
        [SerializeField, Min(0.01f)] private float _wallMaterialWorldUnitsPerTile = 1f;

        private const string GeneratedWallPrefix = "GeneratedRandomReflectWall_";

        private void Reset()
        {
            _boundaryBuilder = GetComponent<ArenaBoundaryBuilder>();
            _fieldGrid = FindFirstObjectByType<ElementFieldGrid>();
            _fieldSpace = _fieldGrid != null ? _fieldGrid.FieldSpace : transform;
            _wallRoot = _fieldSpace != null ? _fieldSpace : transform;
        }

        private void Awake()
        {
            if (_buildOnAwake)
            {
                int seed = _randomizeSeedOnAwake
                    ? UnityEngine.Random.Range(int.MinValue, int.MaxValue)
                    : _seed;

                BuildRandomWalls(seed);
            }
        }

        /// <summary>저장된 시드로 반사 벽을 무작위 배치한다.</summary>
        [ContextMenu("Build Random Reflect Walls")]
        public void BuildRandomWalls()
        {
            BuildRandomWalls(_seed);
        }

        /// <summary>주어진 시드를 저장하고 겹침과 예약 칸을 피해 반사 벽을 배치한다.</summary>
        public void BuildRandomWalls(int seed)
        {
            _seed = seed;
            ResolveReferences();

            if (_fieldGrid == null)
            {
                Debug.LogWarning("[ArenaRandomReflectWallBuilder] ElementFieldGrid is missing.");
                return;
            }

            if (_fieldSpace == null)
            {
                Debug.LogWarning("[ArenaRandomReflectWallBuilder] FieldSpace is missing.");
                return;
            }

            if (_wallPrefab == null)
            {
                Debug.LogWarning("[ArenaRandomReflectWallBuilder] Wall prefab is missing.");
                return;
            }

            if (_wallRoot == null)
            {
                _wallRoot = _fieldSpace;
            }

            if (_clearExistingGeneratedWalls)
            {
                ClearGeneratedWalls();
            }

            CellRectPlacer placer = new CellRectPlacer(
                new CellRectPlacementRules(
                    _minWallCount,
                    _maxWallCount,
                    _minHorizontalCells,
                    _maxHorizontalCells,
                    _verticalCells,
                    _edgePaddingCells,
                    _reservedCellPadding,
                    _wallSpacingCells,
                    _maxPlacementAttemptsPerWall),
                _fieldGrid.CellCount,
                CollectValidReservedCells());
            List<RectInt> wallRects = placer.Place(seed, out int targetCount);
            GeneratedWallStyle style = ResolveWallStyle();

            for (int i = 0; i < wallRects.Count; i++)
            {
                CreateWall(i, wallRects[i], style);
            }

            Debug.Log(
                $"[ArenaRandomReflectWallBuilder] Built random reflect walls. " +
                $"Seed: {seed}, Requested: {targetCount}, Generated: {wallRects.Count}");
        }

        /// <summary>외곽 벽 생성기를 연결해 비어 있는 참조를 채운다. 연결된 동안 타일링은 외곽 벽의 설정을 따른다.</summary>
        public void ConfigureFromBoundaryBuilder(ArenaBoundaryBuilder boundaryBuilder)
        {
            if (boundaryBuilder == null)
            {
                return;
            }

            _boundaryBuilder = boundaryBuilder;
            ResolveReferences();
        }

        /// <summary>생성 벽에 적용할 레이어 이름을 바꾸며, 빈 문자열은 무시한다.</summary>
        public void SetGeneratedWallLayerName(string layerName)
        {
            if (string.IsNullOrWhiteSpace(layerName))
            {
                return;
            }

            _generatedWallLayerName = layerName;
        }

        /// <summary>벽 루트 아래에서 이 컴포넌트가 만든 반사 벽을 모두 없앤다.</summary>
        [ContextMenu("Clear Random Reflect Walls")]
        public void ClearGeneratedWalls()
        {
            ResolveReferences();

            if (_wallRoot == null)
            {
                return;
            }

            GeneratedWallFactory.DestroyAll(_wallRoot, GeneratedWallPrefix);
        }

        private void ResolveReferences()
        {
            if (_boundaryBuilder == null)
            {
                _boundaryBuilder = GetComponent<ArenaBoundaryBuilder>();
            }

            if (_fieldGrid == null)
            {
                _fieldGrid = _boundaryBuilder != null && _boundaryBuilder.FieldGrid != null
                    ? _boundaryBuilder.FieldGrid
                    : GetComponent<ElementFieldGrid>();
            }

            if (_fieldGrid == null)
            {
                _fieldGrid = ElementFieldGrid.Instance != null
                    ? ElementFieldGrid.Instance
                    : FindFirstObjectByType<ElementFieldGrid>();
            }

            if (_fieldSpace == null && _fieldGrid != null)
            {
                _fieldSpace = _boundaryBuilder != null && _boundaryBuilder.FieldSpace != null
                    ? _boundaryBuilder.FieldSpace
                    : _fieldGrid.FieldSpace;
            }

            if (_wallRoot == null)
            {
                _wallRoot = _boundaryBuilder != null && _boundaryBuilder.WallRoot != null
                    ? _boundaryBuilder.WallRoot
                    : _fieldSpace != null ? _fieldSpace : transform;
            }

            if (_wallPrefab == null && _boundaryBuilder != null)
            {
                _wallPrefab = _boundaryBuilder.WallPrefab;
            }

            if (_boundaryBuilder != null && string.IsNullOrWhiteSpace(_generatedWallLayerName))
            {
                _generatedWallLayerName = _boundaryBuilder.GeneratedWallLayerName;
            }

            if (_spawnPointProvider == null)
            {
                _spawnPointProvider = transform.root.GetComponentInChildren<ArenaSpawnPointProvider>(true);
            }

            if (_spawnPointProvider == null)
            {
                _spawnPointProvider = FindFirstObjectByType<ArenaSpawnPointProvider>();
            }
        }

        // 등장 칸은 ArenaSpawnPointProvider에서 읽고, _reservedCells는 그 밖에 더 비워 둘 칸이다.
        private List<Vector2Int> CollectValidReservedCells()
        {
            List<Vector2Int> candidateCells = new();

            if (_spawnPointProvider != null)
            {
                _spawnPointProvider.CollectSpawnCells(candidateCells);
            }

            if (_reservedCells != null)
            {
                candidateCells.AddRange(_reservedCells);
            }

            List<Vector2Int> validCells = new();

            for (int i = 0; i < candidateCells.Count; i++)
            {
                Vector2Int reservedCell = candidateCells[i];
                if (_fieldGrid.IsValidCell(reservedCell) && !validCells.Contains(reservedCell))
                {
                    validCells.Add(reservedCell);
                }
            }

            return validCells;
        }

        private GeneratedWallStyle ResolveWallStyle()
        {
            bool fitMaterialTiling = _boundaryBuilder != null
                ? _boundaryBuilder.FitGeneratedWallMaterialTiling
                : _fitGeneratedWallMaterialTiling;
            float worldUnitsPerTile = _boundaryBuilder != null
                ? _boundaryBuilder.WallMaterialWorldUnitsPerTile
                : _wallMaterialWorldUnitsPerTile;

            return GeneratedWallFactory.ResolveStyle(
                _overrideGeneratedWallLayer,
                _generatedWallLayerName,
                fitMaterialTiling,
                worldUnitsPerTile,
                nameof(ArenaRandomReflectWallBuilder));
        }

        private void CreateWall(int index, RectInt wallRect, in GeneratedWallStyle style)
        {
            CellGrid cells = _fieldGrid.Cells;
            Vector2 center = cells.RectCenter(wallRect);
            Vector2 size = cells.RectSize(wallRect);

            GeneratedWallFactory.Create(
                _wallPrefab,
                _wallRoot,
                $"{GeneratedWallPrefix}{index}_{wallRect.x}_{wallRect.y}_{wallRect.width}x{wallRect.height}",
                new Vector3(center.x, _wallHeight * 0.5f, center.y),
                new Vector3(size.x, _wallHeight, size.y),
                style);
        }
    }
}
