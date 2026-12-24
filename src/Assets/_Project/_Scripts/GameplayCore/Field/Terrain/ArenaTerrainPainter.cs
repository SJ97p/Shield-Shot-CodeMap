using Shield_Shot.GameplayCore.Monster.Stage;
using System.Collections.Generic;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    /// <summary>테마에 따라 필드 지형과 연못을 만들고 Terrain과 물 표면에 반영한다.</summary>
    public class ArenaTerrainPainter : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ElementFieldGrid _fieldGrid;
        [SerializeField] private Terrain _terrain;
        [SerializeField] private ArenaSpawnPointProvider _spawnPointProvider;
        [SerializeField] private ArenaTerrainThemeSO _theme;
        [SerializeField] private List<ArenaTerrainThemeSO> _themeDB;

        [Header("Generate")]
        [SerializeField] private bool _fillGridWithBaseTerrain = true;
        [SerializeField] private bool _resizeTerrainToField = true;
        [SerializeField] private bool _alignSurfaceToFieldPlane = true;
        [SerializeField] private float _targetSurfaceYOffset;
        [SerializeField, Min(16)] private int _alphamapResolution = 256;

        [Header("Theme Generation")]
        [SerializeField] private int _seed = 12345;
        [SerializeField] private bool _randomizeSeed;

        [Header("Test Pond")]
        [SerializeField] private Vector2Int _pondCenterCell = new Vector2Int(-1, -1);
        [SerializeField, Min(1)] private int _pondRadiusCells = 3;
        [SerializeField, Min(0)] private int _pondBankWidthCells = 1;
        [SerializeField] private bool _usePondBankTerrain;
        [SerializeField] private TerrainElementType _pondBankTerrain = TerrainElementType.Mud;
        [SerializeField, Min(0f)] private float _pondDepth = 0.45f;
        [SerializeField, Range(0f, 1f)] private float _pondFloorBlend = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _pondEdgeNoise = 0.35f;
        [SerializeField] private bool _autoRaiseBaseHeightForPonds = true;
        [SerializeField, Range(0f, 1f)] private float _baseHeight = 0f;
        [SerializeField] private Transform _waterSurfaceRoot;

        [Header("Water Surface")]
        [SerializeField] private bool _useProceduralWaterSurface = true;
        [SerializeField, Range(8, 96)] private int _waterSurfaceSegments = 40;
        [SerializeField, Range(0f, 0.5f)] private float _waterSurfaceEdgeNoise = 0.18f;
        [SerializeField, Range(0f, 1f)] private float _waterFillDepthRatio = 0.55f;
        [SerializeField] private Material _iceWaterSurfaceMaterial;

        private readonly ArenaTerrainLayerPainter _layerPainter = new();
        private readonly ArenaWaterSurfaces _waterSurfaces = new();
        private TerrainData _sourceTerrainData;
        private TerrainData _runtimeTerrainData;

        private Transform WaterSurfaceParent => _waterSurfaceRoot != null ? _waterSurfaceRoot : transform;

        private void Reset()
        {
            _fieldGrid = FindFirstObjectByType<ElementFieldGrid>();
            _terrain = GetComponent<Terrain>();

            if (_terrain == null)
            {
                _terrain = FindFirstObjectByType<Terrain>();
            }
        }

        private void OnEnable()
        {
            ElementFieldGrid grid = ResolveGrid();
            if (grid != null)
            {
                grid.TerrainChanged += HandleTerrainChanged;
            }
        }

        private void OnDisable()
        {
            ElementFieldGrid grid = ResolveGrid();
            if (grid != null)
            {
                grid.TerrainChanged -= HandleTerrainChanged;
            }
        }

        private void OnDestroy()
        {
            ReleaseRuntimeTerrainData();
        }

        /// <summary>지형을 초기화한 뒤 등장 칸을 피해 연못을 무작위로 만들고 Terrain과 물 표면을 다시 그린다. 같은 시드는 같은 지형을 만든다.</summary>
        [ContextMenu("Generate Theme Terrain")]
        public void GenerateThemeTerrain()
        {
            ElementFieldGrid grid = ResolveGrid();
            TerrainData terrainData = PrepareTerrainForGeneration(grid, resetGridTerrain: true);

            if (grid == null || terrainData == null)
            {
                return;
            }

            int seed = _randomizeSeed ? Random.Range(int.MinValue, int.MaxValue) : _seed;
            List<ArenaPond> ponds = CreatePondPlacer(grid).PlaceRandomPonds(
                _theme.Pond,
                new System.Random(seed),
                CollectReservedCells());

            FinishGeneration(grid, terrainData, ponds);

            Debug.Log(
                $"[ArenaTerrainPainter] Generated theme terrain. " +
                $"Seed: {seed}, Ponds: {ponds.Count}"
            );
        }

        /// <summary>현재 챕터 바이옴의 이름으로 테마를 골라 지형을 다시 생성한다.</summary>
        public void ValidateTheme()
        {
            StageManager stageManager = StageManager.Instance;
            ValidateTheme(stageManager != null ? stageManager.CurrentBiom.ToString() : null);
        }

        /// <summary>이름이 같은 테마로 바꿔 지형을 다시 생성하며, 찾지 못하면 쓰던 테마로 생성한다.</summary>
        public void ValidateTheme(string themeName)
        {
            if (_themeDB == null || _themeDB.Count == 0)
            {
                return;
            }

            ArenaTerrainThemeSO matchedTheme = string.IsNullOrEmpty(themeName)
                ? null
                : _themeDB.Find(theme => theme != null && theme.ThemeName == themeName);

            if (matchedTheme != null)
            {
                _theme = matchedTheme;
            }

            GenerateThemeTerrain();
        }

        /// <summary>시드를 고정해 테마 지형을 생성한다.</summary>
        public void GenerateThemeTerrain(int seed)
        {
            _seed = seed;
            _randomizeSeed = false;
            GenerateThemeTerrain();
        }

        /// <summary>물 표면을 지우고 Terrain을 평평하게 만든 뒤 테마 레이어로 칠하며, 설정에 따라 칸 지형도 기본값으로 채운다.</summary>
        [ContextMenu("Apply Theme To Terrain")]
        public void ApplyThemeToTerrain()
        {
            ElementFieldGrid grid = ResolveGrid();
            TerrainData terrainData = PrepareTerrainForGeneration(grid, resetGridTerrain: _fillGridWithBaseTerrain);

            if (terrainData == null)
            {
                return;
            }

            FinishGeneration(grid, terrainData, System.Array.Empty<ArenaPond>());

            Debug.Log(
                $"[ArenaTerrainPainter] Applied terrain theme. Theme: {_theme.ThemeName}, " +
                $"BaseTerrain: {_theme.BaseTerrain}, Alphamap: {terrainData.alphamapWidth}x{terrainData.alphamapHeight}"
            );
        }

        /// <summary>지형을 초기화하고 지정 칸이나 중앙에 시험용 연못 하나를 제품과 같은 순서로 만든다.</summary>
        [ContextMenu("Generate Test Pond")]
        public void GenerateTestPond()
        {
            ElementFieldGrid grid = ResolveGrid();
            TerrainData terrainData = PrepareTerrainForGeneration(grid, resetGridTerrain: true);

            if (grid == null || terrainData == null)
            {
                return;
            }

            Vector2Int centerCell = ResolvePondCenterCell(grid);
            ArenaPond pond = CreatePondPlacer(grid).PlacePond(centerCell, _pondRadiusCells);

            FinishGeneration(grid, terrainData, new[] { pond });

            Debug.Log(
                $"[ArenaTerrainPainter] Generated test pond. Center: {centerCell}, " +
                $"RadiusCells: {_pondRadiusCells}, BankCells: {_pondBankWidthCells}, Depth: {_pondDepth:0.00}"
            );
        }

        /// <summary>칸 지형을 테마 기본값으로 되돌리고 Terrain 높이와 색을 다시 칠한다.</summary>
        [ContextMenu("Reset Arena Terrain")]
        public void ResetArenaTerrain()
        {
            ElementFieldGrid grid = ResolveGrid();
            TerrainData terrainData = PrepareTerrainForGeneration(grid, resetGridTerrain: true);

            if (terrainData == null)
            {
                return;
            }

            FinishGeneration(grid, terrainData, System.Array.Empty<ArenaPond>());

            Debug.Log(
                $"[ArenaTerrainPainter] Reset arena terrain. Theme: {_theme.ThemeName}, " +
                $"BaseTerrain: {_theme.BaseTerrain}"
            );
        }

        /// <summary>이 컴포넌트가 기억하는 물 표면 오브젝트를 모두 없앤다.</summary>
        [ContextMenu("Clear Generated Water Surfaces")]
        public void ClearGeneratedWaterSurfaces()
        {
            _waterSurfaces.Clear();
        }

        // 칸 지형과 Terrain 높이를 바닥 상태로 되돌린다. 칠은 FinishGeneration이 한 번만 한다.
        private TerrainData PrepareTerrainForGeneration(ElementFieldGrid grid, bool resetGridTerrain)
        {
            if (grid == null)
            {
                Debug.LogWarning("[ArenaTerrainPainter] ElementFieldGrid is missing.");
                return null;
            }

            if (_terrain == null)
            {
                Debug.LogWarning("[ArenaTerrainPainter] Terrain is missing.");
                return null;
            }

            if (_theme == null)
            {
                Debug.LogWarning("[ArenaTerrainPainter] ArenaTerrainThemeSO is missing.");
                return null;
            }

            TerrainData terrainData = ResolveWritableTerrainData();

            if (terrainData == null)
            {
                Debug.LogWarning("[ArenaTerrainPainter] TerrainData is missing.");
                return null;
            }

            ClearGeneratedWaterSurfaces();

            if (resetGridTerrain)
            {
                grid.FillTerrain(_theme.BaseTerrain);
            }

            ArenaTerrainHeightSculptor sculptor = CreateHeightSculptor(terrainData);
            FitTerrainToField(grid, terrainData, sculptor);

            if (!_layerPainter.ConfigureLayers(terrainData, _theme))
            {
                return null;
            }

            sculptor.Flatten();

            return terrainData;
        }

        // 생성의 마지막 단계다. 연못 자리를 파고 물 표면을 만든 뒤 칸 지형대로 한 번 칠한다.
        private void FinishGeneration(ElementFieldGrid grid, TerrainData terrainData, IReadOnlyList<ArenaPond> ponds)
        {
            ArenaTerrainHeightSculptor sculptor = CreateHeightSculptor(terrainData);
            sculptor.CarvePonds(grid, ponds);
            _waterSurfaces.RebuildForPonds(
                grid,
                ponds,
                sculptor.ResolveWaterLevel(_waterFillDepthRatio),
                CreateWaterSurfaceSettings()
            );
            _layerPainter.Paint(grid, _terrain, terrainData, _theme.BaseTerrain);
        }

        // 실행 중에는 공유 에셋 대신 복제본을 Terrain에 꽂아 고치고, 편집 중에는 에셋을 그대로 고친다.
        private TerrainData ResolveWritableTerrainData()
        {
            TerrainData terrainData = _terrain.terrainData;

            if (!Application.isPlaying || terrainData == null || terrainData == _runtimeTerrainData)
            {
                return terrainData;
            }

            ReleaseRuntimeTerrainData();

            _sourceTerrainData = terrainData;
            _runtimeTerrainData = Instantiate(terrainData);
            _runtimeTerrainData.name = terrainData.name;
            SwapTerrainData(_sourceTerrainData, _runtimeTerrainData);

            return _runtimeTerrainData;
        }

        private void ReleaseRuntimeTerrainData()
        {
            if (_runtimeTerrainData == null)
            {
                return;
            }

            if (_terrain != null)
            {
                SwapTerrainData(_runtimeTerrainData, _sourceTerrainData);
            }

            Destroy(_runtimeTerrainData);
            _runtimeTerrainData = null;
            _sourceTerrainData = null;
        }

        private void SwapTerrainData(TerrainData from, TerrainData to)
        {
            if (_terrain.terrainData == from)
            {
                _terrain.terrainData = to;
            }

            if (_terrain.TryGetComponent(out TerrainCollider terrainCollider) && terrainCollider.terrainData == from)
            {
                terrainCollider.terrainData = to;
            }
        }

        private ElementFieldGrid ResolveGrid()
        {
            if (_fieldGrid == null)
            {
                _fieldGrid = ElementFieldGrid.Instance != null
                    ? ElementFieldGrid.Instance
                    : FindFirstObjectByType<ElementFieldGrid>();
            }

            return _fieldGrid;
        }

        // 연못이 피할 칸이다. 반사 벽도 같은 곳에서 등장 칸을 읽는다.
        private List<Vector2Int> CollectReservedCells()
        {
            List<Vector2Int> reservedCells = new();

            if (_spawnPointProvider == null)
            {
                _spawnPointProvider = transform.root.GetComponentInChildren<ArenaSpawnPointProvider>(true);
            }

            if (_spawnPointProvider == null)
            {
                _spawnPointProvider = FindFirstObjectByType<ArenaSpawnPointProvider>();
            }

            if (_spawnPointProvider != null)
            {
                _spawnPointProvider.CollectSpawnCells(reservedCells);
            }

            return reservedCells;
        }

        private void FitTerrainToField(
            ElementFieldGrid grid,
            TerrainData terrainData,
            ArenaTerrainHeightSculptor sculptor)
        {
            if (_resizeTerrainToField)
            {
                Vector2 fieldSize = grid.FieldWorldSize;
                Vector3 terrainSize = terrainData.size;
                terrainData.size = new Vector3(fieldSize.x, terrainSize.y, fieldSize.y);

                Vector3 fieldCenter = grid.FieldCenter;
                _terrain.transform.position = new Vector3(
                    fieldCenter.x - fieldSize.x * 0.5f,
                    _terrain.transform.position.y,
                    fieldCenter.z - fieldSize.y * 0.5f
                );
            }

            if (_alignSurfaceToFieldPlane)
            {
                Vector3 terrainPosition = _terrain.transform.position;
                float baseHeight = sculptor.ResolveBaseHeight();
                float targetSurfaceY = grid.FieldCenter.y + _targetSurfaceYOffset;
                terrainPosition.y = targetSurfaceY - baseHeight * terrainData.size.y;
                _terrain.transform.position = terrainPosition;
            }

            if (terrainData.alphamapResolution != _alphamapResolution)
            {
                terrainData.alphamapResolution = _alphamapResolution;
            }
        }

        private Vector2Int ResolvePondCenterCell(ElementFieldGrid grid)
        {
            if (grid.IsValidCell(_pondCenterCell))
            {
                return _pondCenterCell;
            }

            Vector2Int cellCount = grid.CellCount;
            return new Vector2Int(
                Mathf.Max(0, cellCount.x / 2),
                Mathf.Max(0, cellCount.y / 2)
            );
        }

        private ArenaPondPlacer CreatePondPlacer(ElementFieldGrid grid)
        {
            return new ArenaPondPlacer(grid, new ArenaPondBankSettings
            {
                UseBankTerrain = _usePondBankTerrain,
                BankTerrain = _pondBankTerrain,
                BankWidthCells = _pondBankWidthCells,
                EdgeNoise = _pondEdgeNoise
            });
        }

        private ArenaTerrainHeightSculptor CreateHeightSculptor(TerrainData terrainData)
        {
            return new ArenaTerrainHeightSculptor(_terrain, terrainData, new ArenaTerrainHeightSettings
            {
                BaseHeight = _baseHeight,
                AutoRaiseBaseHeightForPonds = _autoRaiseBaseHeightForPonds,
                PondDepth = _pondDepth,
                PondFloorBlend = _pondFloorBlend,
                PondBankWidthCells = _pondBankWidthCells
            });
        }

        private ArenaWaterSurfaceSettings CreateWaterSurfaceSettings()
        {
            return new ArenaWaterSurfaceSettings
            {
                Prefab = _theme.WaterSurfacePrefab,
                YOffset = _theme.WaterSurfaceYOffset,
                Parent = WaterSurfaceParent,
                UseProceduralMesh = _useProceduralWaterSurface,
                Segments = _waterSurfaceSegments,
                IceMaterial = _iceWaterSurfaceMaterial
            };
        }

        private void HandleTerrainChanged(Vector2Int coord, ElementFieldCellData data)
        {
            if (data.TerrainElement == TerrainElementType.Ice)
            {
                _waterSurfaces.ApplyIceAt(coord, _iceWaterSurfaceMaterial);
            }
        }
    }
}
