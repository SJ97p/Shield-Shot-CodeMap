using System.Collections.Generic;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    internal struct ArenaTerrainHeightSettings
    {
        public float BaseHeight;
        public bool AutoRaiseBaseHeightForPonds;
        public float PondDepth;
        public float PondFloorBlend;
        public int PondBankWidthCells;
    }

    /// <summary>Terrain 높이를 바닥 기준으로 맞추고 연못 자리를 파낸다.</summary>
    internal sealed class ArenaTerrainHeightSculptor
    {
        private readonly Terrain _terrain;
        private readonly TerrainData _terrainData;
        private readonly ArenaTerrainHeightSettings _settings;

        public ArenaTerrainHeightSculptor(
            Terrain terrain,
            TerrainData terrainData,
            ArenaTerrainHeightSettings settings)
        {
            _terrain = terrain;
            _terrainData = terrainData;
            _settings = settings;
        }

        /// <summary>연못을 팔 여유까지 반영한 바닥의 정규화 높이를 돌려준다.</summary>
        public float ResolveBaseHeight()
        {
            if (!_settings.AutoRaiseBaseHeightForPonds)
            {
                return _settings.BaseHeight;
            }

            return Mathf.Clamp01(Mathf.Max(_settings.BaseHeight, ResolveNormalizedPondDepth() + 0.02f));
        }

        /// <summary>연못 깊이를 주어진 비율만큼 채웠을 때 물 표면의 월드 높이를 돌려준다.</summary>
        public float ResolveWaterLevel(float fillDepthRatio)
        {
            float baseWorldHeight = _terrain.transform.position.y + ResolveBaseHeight() * _terrainData.size.y;
            float fillDepth = _settings.PondDepth * Mathf.Clamp01(fillDepthRatio);
            return baseWorldHeight - fillDepth;
        }

        /// <summary>Terrain 전체를 바닥 높이로 평평하게 만든다.</summary>
        public void Flatten()
        {
            int resolution = _terrainData.heightmapResolution;
            float[,] heights = new float[resolution, resolution];
            float baseHeight = ResolveBaseHeight();

            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    heights[y, x] = baseHeight;
                }
            }

            _terrainData.SetHeights(0, 0, heights);
        }

        /// <summary>현재 높이에서 연못 하나만큼 깎아 낸다.</summary>
        public void CarvePond(ElementFieldGrid grid, ArenaPond pond)
        {
            int resolution = _terrainData.heightmapResolution;
            float[,] heights = _terrainData.GetHeights(0, 0, resolution, resolution);
            Vector3 pondCenter = grid.CellToWorld(pond.CenterCell);
            float cellSize = grid.CellSize;
            float pondRadius = Mathf.Max(cellSize, pond.RadiusCells * cellSize);
            float bankWidth = ResolveBankWidth(cellSize);
            float totalRadius = pondRadius + bankWidth;
            float normalizedDepth = ResolveNormalizedPondDepth();

            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float distance = FlatDistance(HeightmapToWorldPosition(x, y, resolution), pondCenter);

                    if (distance > totalRadius)
                    {
                        continue;
                    }

                    float targetDepth = distance <= pondRadius
                        ? normalizedDepth
                        : normalizedDepth * Mathf.SmoothStep(1f, 0f, (distance - pondRadius) / bankWidth);

                    heights[y, x] = Mathf.Max(0f, heights[y, x] - targetDepth * Mathf.Lerp(1f, _settings.PondFloorBlend, distance / totalRadius));
                }
            }

            _terrainData.SetHeights(0, 0, heights);
        }

        /// <summary>연못들을 바닥 기준 깊이로 파며, 겹치는 곳은 가장 깊은 연못을 따른다.</summary>
        public void CarvePonds(ElementFieldGrid grid, IReadOnlyList<ArenaPond> ponds)
        {
            if (ponds.Count == 0)
            {
                return;
            }

            int resolution = _terrainData.heightmapResolution;
            float[,] heights = _terrainData.GetHeights(0, 0, resolution, resolution);
            float cellSize = grid.CellSize;
            float bankWidth = ResolveBankWidth(cellSize);
            float normalizedDepth = ResolveNormalizedPondDepth();
            float baseHeight = ResolveBaseHeight();

            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    Vector3 worldPosition = HeightmapToWorldPosition(x, y, resolution);
                    float lowestTargetHeight = baseHeight;

                    for (int i = 0; i < ponds.Count; i++)
                    {
                        float pondRadius = Mathf.Max(cellSize, ponds[i].RadiusCells * cellSize);
                        float totalRadius = pondRadius + bankWidth;
                        float distance = FlatDistance(worldPosition, grid.CellToWorld(ponds[i].CenterCell));

                        if (distance > totalRadius)
                        {
                            continue;
                        }

                        float depth01 = distance <= pondRadius
                            ? 1f
                            : Mathf.SmoothStep(1f, 0f, (distance - pondRadius) / Mathf.Max(0.001f, bankWidth));
                        float floorBlend = Mathf.Lerp(1f, _settings.PondFloorBlend, distance / Mathf.Max(0.001f, totalRadius));
                        float targetHeight = baseHeight - normalizedDepth * depth01 * floorBlend;
                        lowestTargetHeight = Mathf.Min(lowestTargetHeight, targetHeight);
                    }

                    heights[y, x] = Mathf.Min(heights[y, x], Mathf.Max(0f, lowestTargetHeight));
                }
            }

            _terrainData.SetHeights(0, 0, heights);
        }

        private float ResolveNormalizedPondDepth()
        {
            return _settings.PondDepth / Mathf.Max(0.001f, _terrainData.size.y);
        }

        private float ResolveBankWidth(float cellSize)
        {
            return Mathf.Max(cellSize * 0.25f, _settings.PondBankWidthCells * cellSize);
        }

        private static float FlatDistance(Vector3 from, Vector3 to)
        {
            return new Vector2(from.x - to.x, from.z - to.z).magnitude;
        }

        private Vector3 HeightmapToWorldPosition(int x, int y, int resolution)
        {
            float normalizedX = resolution > 1 ? x / (float)(resolution - 1) : 0f;
            float normalizedZ = resolution > 1 ? y / (float)(resolution - 1) : 0f;
            Vector3 terrainPosition = _terrain.transform.position;
            Vector3 terrainSize = _terrainData.size;

            return new Vector3(
                terrainPosition.x + normalizedX * terrainSize.x,
                terrainPosition.y,
                terrainPosition.z + normalizedZ * terrainSize.z
            );
        }
    }
}
