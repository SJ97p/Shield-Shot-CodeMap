using System.Collections.Generic;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    internal readonly struct ArenaPond
    {
        public readonly Vector2Int CenterCell;
        public readonly int RadiusCells;

        public ArenaPond(Vector2Int centerCell, int radiusCells)
        {
            CenterCell = centerCell;
            RadiusCells = radiusCells;
        }
    }

    internal struct ArenaPondBankSettings
    {
        public bool UseBankTerrain;
        public TerrainElementType BankTerrain;
        public int BankWidthCells;
        public float EdgeNoise;
    }

    /// <summary>연못이 들어갈 자리를 고르고 그 칸들의 지형을 물과 둑으로 바꾼다.</summary>
    internal sealed class ArenaPondPlacer
    {
        private const int MaxPlacementAttempts = 50;

        private readonly ElementFieldGrid _grid;
        private readonly ArenaPondBankSettings _settings;

        public ArenaPondPlacer(ElementFieldGrid grid, ArenaPondBankSettings settings)
        {
            _grid = grid;
            _settings = settings;
        }

        /// <summary>테마 규칙에 따라 연못을 무작위로 배치하고 배치된 연못들을 돌려준다.</summary>
        public List<ArenaPond> PlaceRandomPonds(ArenaTerrainThemeSO.PondRule rule)
        {
            List<ArenaPond> ponds = new();

            if (!rule.Enabled)
            {
                return ponds;
            }

            int minCount = Mathf.Max(0, rule.MinCount);
            int maxCount = Mathf.Max(minCount, rule.MaxCount);
            int count = Random.Range(minCount, maxCount + 1);

            for (int i = 0; i < count; i++)
            {
                int minRadius = Mathf.Max(1, rule.MinRadiusCells);
                int maxRadius = Mathf.Max(minRadius, rule.MaxRadiusCells);
                int radius = Random.Range(minRadius, maxRadius + 1);

                if (!TryFindPondCenter(ponds, rule, radius, out Vector2Int center))
                {
                    continue;
                }

                ArenaPond pond = new ArenaPond(center, radius);
                PlacePond(pond);
                ponds.Add(pond);
            }

            return ponds;
        }

        /// <summary>연못 하나의 범위에 드는 칸을 물로, 설정에 따라 가장자리를 둑 지형으로 바꾼다.</summary>
        public void PlacePond(ArenaPond pond)
        {
            Vector2Int centerCell = pond.CenterCell;
            int pondRadius = Mathf.Max(1, pond.RadiusCells);
            int bankWidth = _settings.UseBankTerrain ? Mathf.Max(0, _settings.BankWidthCells) : 0;
            int totalRadius = pondRadius + bankWidth;

            for (int x = -totalRadius; x <= totalRadius; x++)
            {
                for (int y = -totalRadius; y <= totalRadius; y++)
                {
                    Vector2Int coord = centerCell + new Vector2Int(x, y);

                    if (!_grid.IsValidCell(coord))
                    {
                        continue;
                    }

                    float distance = new Vector2(x, y).magnitude;
                    float edgeNoise = (Hash01(centerCell.x, centerCell.y, coord.x, coord.y) - 0.5f) *
                                      _settings.EdgeNoise * Mathf.Max(1f, pondRadius);
                    float waterRadius = pondRadius + edgeNoise;

                    if (distance <= waterRadius)
                    {
                        _grid.SetTerrainCell(coord, TerrainElementType.Water);
                        continue;
                    }

                    if (_settings.UseBankTerrain && distance <= totalRadius)
                    {
                        _grid.SetTerrainCell(coord, _settings.BankTerrain);
                    }
                }
            }
        }

        /// <summary>네 정수로 항상 같은 0~1 값을 만들며, 연못과 물 표면의 가장자리 모양에 쓴다.</summary>
        public static float Hash01(int a, int b, int c, int d)
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + a;
                hash = hash * 31 + b;
                hash = hash * 31 + c;
                hash = hash * 31 + d;
                hash ^= hash << 13;
                hash ^= hash >> 17;
                hash ^= hash << 5;
                return Mathf.Abs(hash % 10000) / 9999f;
            }
        }

        private bool TryFindPondCenter(
            List<ArenaPond> existingPonds,
            ArenaTerrainThemeSO.PondRule rule,
            int radiusCells,
            out Vector2Int center)
        {
            Vector2Int cellCount = _grid.CellCount;
            int minDistance = Mathf.Max(0, rule.MinDistanceCells);
            int margin = Mathf.Max(0, radiusCells + (_settings.UseBankTerrain ? _settings.BankWidthCells : 0));

            if (cellCount.x <= margin * 2 || cellCount.y <= margin * 2)
            {
                center = default;
                return false;
            }

            for (int attempt = 0; attempt < MaxPlacementAttempts; attempt++)
            {
                Vector2Int candidate = new Vector2Int(
                    Random.Range(margin, cellCount.x - margin),
                    Random.Range(margin, cellCount.y - margin)
                );

                if (IsTooClose(candidate, existingPonds, minDistance))
                {
                    continue;
                }

                center = candidate;
                return true;
            }

            center = default;
            return false;
        }

        private static bool IsTooClose(Vector2Int candidate, List<ArenaPond> existingPonds, int minDistance)
        {
            for (int i = 0; i < existingPonds.Count; i++)
            {
                if (Vector2Int.Distance(candidate, existingPonds[i].CenterCell) < minDistance)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
