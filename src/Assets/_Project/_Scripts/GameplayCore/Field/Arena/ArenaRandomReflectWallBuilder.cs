using System.Collections.Generic;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    /// <summary>시드에 따라 필드 안에 반사용 벽을 무작위로 배치한다.</summary>
    public sealed class ArenaRandomReflectWallBuilder : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ArenaBoundaryBuilder _boundaryBuilder;
        [SerializeField] private ElementFieldGrid _fieldGrid;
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

            ReflectWallPlacer placer = new ReflectWallPlacer(
                new ReflectWallPlacementRules(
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

            for (int i = 0; i < wallRects.Count; i++)
            {
                CreateWall(i, wallRects[i]);
            }

            Debug.Log(
                $"[ArenaRandomReflectWallBuilder] Built random reflect walls. " +
                $"Seed: {seed}, Requested: {targetCount}, Generated: {wallRects.Count}");
        }

        /// <summary>외곽 벽 생성기를 연결해 비어 있는 참조를 채우고 타일링 설정을 가져온다.</summary>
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

            if (_boundaryBuilder != null)
            {
                _fitGeneratedWallMaterialTiling = _boundaryBuilder.FitGeneratedWallMaterialTiling;
                _wallMaterialWorldUnitsPerTile = _boundaryBuilder.WallMaterialWorldUnitsPerTile;
            }
        }

        private List<Vector2Int> CollectValidReservedCells()
        {
            List<Vector2Int> validCells = new();

            if (_reservedCells == null)
            {
                return validCells;
            }

            for (int i = 0; i < _reservedCells.Length; i++)
            {
                Vector2Int reservedCell = _reservedCells[i];
                if (_fieldGrid.IsValidCell(reservedCell))
                {
                    validCells.Add(reservedCell);
                }
            }

            return validCells;
        }

        private void CreateWall(int index, RectInt wallRect)
        {
            Vector3 localScale = GetWallLocalScale(wallRect);
            GameObject wall = GeneratedWallFactory.Create(
                _wallPrefab,
                _wallRoot,
                $"{GeneratedWallPrefix}{index}_{wallRect.x}_{wallRect.y}_{wallRect.width}x{wallRect.height}",
                GetWallLocalPosition(wallRect),
                localScale);
            ApplyGeneratedWallLayer(wall);

            if (_fitGeneratedWallMaterialTiling)
            {
                GeneratedWallFactory.FitMaterialTiling(wall, localScale, _wallMaterialWorldUnitsPerTile);
            }
        }

        private Vector3 GetWallLocalPosition(RectInt wallRect)
        {
            Vector2 fieldSize = _fieldGrid.FieldWorldSize;
            Vector2 cellSize = _fieldGrid.CellWorldSize;

            float centerX = -fieldSize.x * 0.5f + (wallRect.x + wallRect.width * 0.5f) * cellSize.x;
            float centerZ = -fieldSize.y * 0.5f + (wallRect.y + wallRect.height * 0.5f) * cellSize.y;

            return new Vector3(centerX, _wallHeight * 0.5f, centerZ);
        }

        private Vector3 GetWallLocalScale(RectInt wallRect)
        {
            Vector2 cellSize = _fieldGrid.CellWorldSize;
            return new Vector3(
                wallRect.width * cellSize.x,
                _wallHeight,
                wallRect.height * cellSize.y
            );
        }

        private void ApplyGeneratedWallLayer(GameObject wall)
        {
            if (!_overrideGeneratedWallLayer || wall == null || string.IsNullOrWhiteSpace(_generatedWallLayerName))
            {
                return;
            }

            int layer = ResolveGeneratedWallLayer();
            if (layer < 0)
            {
                Debug.LogWarning($"[ArenaRandomReflectWallBuilder] Wall layer not found. Requested: {_generatedWallLayerName}");
                return;
            }

            GeneratedWallFactory.SetLayer(wall, layer);
        }

        private int ResolveGeneratedWallLayer()
        {
            int configuredLayer = LayerMask.NameToLayer(_generatedWallLayerName);
            if (configuredLayer >= 0)
            {
                return configuredLayer;
            }

            int pvpWallLayer = LayerMask.NameToLayer("PvpWall");
            if (pvpWallLayer >= 0)
            {
                return pvpWallLayer;
            }

            int pvpwallLayer = LayerMask.NameToLayer("Pvpwall");
            if (pvpwallLayer >= 0)
            {
                return pvpwallLayer;
            }

            return LayerMask.NameToLayer("Wall");
        }
    }
}
