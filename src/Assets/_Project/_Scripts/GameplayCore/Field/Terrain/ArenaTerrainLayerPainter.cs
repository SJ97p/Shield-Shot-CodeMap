using System.Collections.Generic;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    /// <summary>테마의 바닥 레이어를 Terrain에 등록하고 칸 지형에 맞는 레이어를 칠한다.</summary>
    internal sealed class ArenaTerrainLayerPainter
    {
        private readonly Dictionary<TerrainElementType, int> _layerIndexByTerrain = new();

        /// <summary>테마 레이어를 Terrain에 등록하며, 기본 지형 레이어가 없으면 경고하고 false를 준다.</summary>
        public bool ConfigureLayers(TerrainData terrainData, ArenaTerrainThemeSO theme)
        {
            _layerIndexByTerrain.Clear();

            ArenaTerrainThemeSO.TerrainLayerEntry[] entries = theme.TerrainLayers;

            if (entries == null || entries.Length == 0)
            {
                Debug.LogWarning("[ArenaTerrainPainter] Theme terrain layers are empty.");
                return false;
            }

            List<TerrainLayer> layers = new();

            for (int i = 0; i < entries.Length; i++)
            {
                ArenaTerrainThemeSO.TerrainLayerEntry entry = entries[i];

                if (entry.Layer == null || _layerIndexByTerrain.ContainsKey(entry.Terrain))
                {
                    continue;
                }

                _layerIndexByTerrain.Add(entry.Terrain, layers.Count);
                layers.Add(entry.Layer);
            }

            if (layers.Count == 0)
            {
                Debug.LogWarning("[ArenaTerrainPainter] No valid TerrainLayer entries found.");
                return false;
            }

            if (!_layerIndexByTerrain.ContainsKey(theme.BaseTerrain))
            {
                Debug.LogWarning(
                    $"[ArenaTerrainPainter] Base terrain layer is missing. " +
                    $"BaseTerrain: {theme.BaseTerrain}. Add a TerrainLayer entry for the base terrain."
                );
                return false;
            }

            terrainData.terrainLayers = layers.ToArray();
            return true;
        }

        /// <summary>Terrain 전체를 칸 지형의 레이어로 칠하며, 필드 밖은 기본 지형으로 칠한다.</summary>
        public void Paint(
            ElementFieldGrid grid,
            Terrain terrain,
            TerrainData terrainData,
            TerrainElementType baseTerrain)
        {
            int width = terrainData.alphamapWidth;
            int height = terrainData.alphamapHeight;
            int layerCount = terrainData.alphamapLayers;
            float[,,] alphamaps = new float[height, width, layerCount];
            int fallbackLayer = ResolveLayerIndex(baseTerrain, 0);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector3 worldPosition = AlphamapToWorldPosition(x, y, width, height, terrain, terrainData);
                    TerrainElementType cellTerrain = grid.TryGetCellData(worldPosition, out ElementFieldCellData data)
                        ? data.TerrainElement
                        : baseTerrain;
                    int layerIndex = ResolveLayerIndex(cellTerrain, fallbackLayer);

                    alphamaps[y, x, layerIndex] = 1f;
                }
            }

            terrainData.SetAlphamaps(0, 0, alphamaps);
        }

        private int ResolveLayerIndex(TerrainElementType terrain, int fallbackLayer)
        {
            return _layerIndexByTerrain.TryGetValue(terrain, out int layerIndex)
                ? layerIndex
                : fallbackLayer;
        }

        private static Vector3 AlphamapToWorldPosition(
            int x,
            int y,
            int width,
            int height,
            Terrain terrain,
            TerrainData terrainData)
        {
            float normalizedX = width > 1 ? x / (float)(width - 1) : 0f;
            float normalizedZ = height > 1 ? y / (float)(height - 1) : 0f;
            Vector3 terrainPosition = terrain.transform.position;
            Vector3 terrainSize = terrainData.size;

            return new Vector3(
                terrainPosition.x + normalizedX * terrainSize.x,
                terrainPosition.y,
                terrainPosition.z + normalizedZ * terrainSize.z
            );
        }
    }
}
