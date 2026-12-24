using System.Collections.Generic;
using Shield_Shot.Core.Geometry;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    /// <summary>연못 하나의 중심 칸, 반경, 가장자리 굴곡을 담고 방향마다의 가장자리 반경을 알려 주는 값이다.</summary>
    internal readonly struct ArenaPond
    {
        private const int EdgeLobeCount = 12;
        private const int EdgeHashSalt = 97;

        public readonly Vector2Int CenterCell;
        public readonly int RadiusCells;
        public readonly float EdgeNoise;

        public ArenaPond(Vector2Int centerCell, int radiusCells, float edgeNoise)
        {
            CenterCell = centerCell;
            RadiusCells = radiusCells;
            EdgeNoise = Mathf.Max(0f, edgeNoise);
        }

        /// <summary>가장자리가 가장 멀리 나갈 수 있는 반경을 칸 단위로 준다.</summary>
        public float MaxEdgeRadiusCells => Mathf.Max(1, RadiusCells) * (1f + EdgeNoise * 0.5f);

        /// <summary>중심에서 본 방향의 물 가장자리 반경을 칸 단위로 준다. 물 칸, 구덩이, 물 표면이 모두 이 값으로 가장자리를 정한다.</summary>
        public float EdgeRadiusCells(Vector2 direction)
        {
            return EdgeRadiusCellsAtTurn(Mathf.Atan2(direction.y, direction.x) / (Mathf.PI * 2f));
        }

        /// <summary>한 바퀴를 1로 센 각도의 물 가장자리 반경을 칸 단위로 준다. 0은 칸 x가 늘어나는 방향이다.</summary>
        public float EdgeRadiusCellsAtTurn(float turn)
        {
            float lobe = Mathf.Repeat(turn, 1f) * EdgeLobeCount;
            int index = Mathf.FloorToInt(lobe) % EdgeLobeCount;
            int nextIndex = (index + 1) % EdgeLobeCount;
            float blend = Mathf.SmoothStep(0f, 1f, lobe - Mathf.Floor(lobe));
            float noise = Mathf.Lerp(EdgeHash(index), EdgeHash(nextIndex), blend) - 0.5f;

            return Mathf.Max(1, RadiusCells) * (1f + noise * EdgeNoise);
        }

        /// <summary>칸이 이 연못의 물 범위에 드는지 알려 준다.</summary>
        public bool ContainsCell(Vector2Int cell)
        {
            Vector2 offset = new Vector2(cell.x - CenterCell.x, cell.y - CenterCell.y);
            return offset.magnitude <= EdgeRadiusCells(offset);
        }

        private float EdgeHash(int lobeIndex)
        {
            return StableHash.To01(CenterCell.x, CenterCell.y, lobeIndex, EdgeHashSalt);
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

        /// <summary>테마 규칙에 따라 비워 둘 칸을 피해 연못을 배치하고 배치된 연못들을 돌려준다. 같은 난수 상태는 같은 배치를 만든다.</summary>
        public List<ArenaPond> PlaceRandomPonds(
            ArenaTerrainThemeSO.PondRule rule,
            System.Random random,
            IReadOnlyList<Vector2Int> reservedCells)
        {
            List<ArenaPond> ponds = new();

            if (!rule.Enabled)
            {
                return ponds;
            }

            List<Vector2Int> centers = new();
            int minCount = Mathf.Max(0, rule.MinCount);
            int maxCount = Mathf.Max(minCount, rule.MaxCount);
            int count = random.Next(minCount, maxCount + 1);

            for (int i = 0; i < count; i++)
            {
                int minRadius = Mathf.Max(1, rule.MinRadiusCells);
                int maxRadius = Mathf.Max(minRadius, rule.MaxRadiusCells);
                int radius = random.Next(minRadius, maxRadius + 1);

                if (!TryFindPondCenter(random, centers, reservedCells, rule, radius, out Vector2Int center))
                {
                    continue;
                }

                ponds.Add(PlacePond(center, radius));
                centers.Add(center);
            }

            return ponds;
        }

        /// <summary>연못 하나를 만들어 물 범위의 칸을 물로, 설정에 따라 그 바깥 둘레를 둑 지형으로 바꾸고 연못을 돌려준다.</summary>
        public ArenaPond PlacePond(Vector2Int centerCell, int radiusCells)
        {
            ArenaPond pond = new ArenaPond(centerCell, radiusCells, _settings.EdgeNoise);
            int bankWidth = _settings.UseBankTerrain ? Mathf.Max(0, _settings.BankWidthCells) : 0;
            int reach = Mathf.CeilToInt(pond.MaxEdgeRadiusCells) + bankWidth;

            for (int x = -reach; x <= reach; x++)
            {
                for (int y = -reach; y <= reach; y++)
                {
                    Vector2Int coord = centerCell + new Vector2Int(x, y);

                    if (!_grid.IsValidCell(coord))
                    {
                        continue;
                    }

                    Vector2 offset = new Vector2(x, y);
                    float distance = offset.magnitude;
                    float edgeRadius = pond.EdgeRadiusCells(offset);

                    if (distance <= edgeRadius)
                    {
                        _grid.SetTerrainCell(coord, TerrainElementType.Water);
                        continue;
                    }

                    if (_settings.UseBankTerrain && distance <= edgeRadius + bankWidth)
                    {
                        _grid.SetTerrainCell(coord, _settings.BankTerrain);
                    }
                }
            }

            return pond;
        }

        private bool TryFindPondCenter(
            System.Random random,
            List<Vector2Int> existingCenters,
            IReadOnlyList<Vector2Int> reservedCells,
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

            // 구덩이의 비탈은 둑 지형을 쓰지 않아도 둑 폭만큼 나가므로 그 바깥까지 비운다.
            float reservedReach =
                new ArenaPond(default, radiusCells, _settings.EdgeNoise).MaxEdgeRadiusCells +
                Mathf.Max(0, _settings.BankWidthCells);

            for (int attempt = 0; attempt < MaxPlacementAttempts; attempt++)
            {
                int x = random.Next(margin, cellCount.x - margin);
                int y = random.Next(margin, cellCount.y - margin);
                Vector2Int candidate = new Vector2Int(x, y);

                if (!CellSpacing.IsClearOf(candidate, existingCenters, minDistance) ||
                    !CellSpacing.IsClearOf(candidate, reservedCells, reservedReach))
                {
                    continue;
                }

                center = candidate;
                return true;
            }

            center = default;
            return false;
        }
    }
}
