using System.Collections.Generic;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    /// <summary>반사 벽의 개수, 칸 크기, 여백, 간격, 시도 횟수 설정을 담는 값이다.</summary>
    internal readonly struct ReflectWallPlacementRules
    {
        public readonly int MinWallCount;
        public readonly int MaxWallCount;
        public readonly int MinHorizontalCells;
        public readonly int MaxHorizontalCells;
        public readonly int VerticalCells;
        public readonly int EdgePaddingCells;
        public readonly int ReservedCellPadding;
        public readonly int WallSpacingCells;
        public readonly int MaxPlacementAttemptsPerWall;

        public ReflectWallPlacementRules(
            int minWallCount,
            int maxWallCount,
            int minHorizontalCells,
            int maxHorizontalCells,
            int verticalCells,
            int edgePaddingCells,
            int reservedCellPadding,
            int wallSpacingCells,
            int maxPlacementAttemptsPerWall)
        {
            MinWallCount = minWallCount;
            MaxWallCount = maxWallCount;
            MinHorizontalCells = minHorizontalCells;
            MaxHorizontalCells = maxHorizontalCells;
            VerticalCells = verticalCells;
            EdgePaddingCells = edgePaddingCells;
            ReservedCellPadding = reservedCellPadding;
            WallSpacingCells = wallSpacingCells;
            MaxPlacementAttemptsPerWall = maxPlacementAttemptsPerWall;
        }
    }

    /// <summary>시드에 따라 겹침과 예약 칸을 피해 반사 벽이 놓일 칸 영역을 고른다.</summary>
    internal sealed class ReflectWallPlacer
    {
        private readonly ReflectWallPlacementRules _rules;
        private readonly Vector2Int _cellCount;
        private readonly IReadOnlyList<Vector2Int> _reservedCells;

        public ReflectWallPlacer(
            ReflectWallPlacementRules rules,
            Vector2Int cellCount,
            IReadOnlyList<Vector2Int> reservedCells)
        {
            _rules = rules;
            _cellCount = cellCount;
            _reservedCells = reservedCells;
        }

        /// <summary>시드로 벽 개수를 뽑고, 자리를 찾은 벽의 칸 영역 목록을 돌려준다.</summary>
        public List<RectInt> Place(int seed, out int requestedCount)
        {
            List<RectInt> placedWallRects = new();
            System.Random random = new System.Random(seed);
            int minCount = Mathf.Max(0, _rules.MinWallCount);
            int maxCount = Mathf.Max(minCount, _rules.MaxWallCount);
            requestedCount = random.Next(minCount, maxCount + 1);

            for (int i = 0; i < requestedCount; i++)
            {
                if (!TryFindWallRect(random, placedWallRects, out RectInt wallRect))
                {
                    continue;
                }

                placedWallRects.Add(wallRect);
            }

            return placedWallRects;
        }

        private bool TryFindWallRect(System.Random random, List<RectInt> placedWallRects, out RectInt wallRect)
        {
            int horizontalCells = Mathf.Max(1, _rules.MaxHorizontalCells);
            int verticalCells = Mathf.Max(1, _rules.VerticalCells);
            int edgePadding = Mathf.Max(0, _rules.EdgePaddingCells);

            if (_cellCount.x <= edgePadding * 2 + horizontalCells ||
                _cellCount.y <= edgePadding * 2 + verticalCells)
            {
                wallRect = default;
                return false;
            }

            for (int attempt = 0; attempt < _rules.MaxPlacementAttemptsPerWall; attempt++)
            {
                int width = random.Next(
                    Mathf.Max(1, _rules.MinHorizontalCells),
                    Mathf.Max(_rules.MinHorizontalCells, _rules.MaxHorizontalCells) + 1);
                int height = verticalCells;
                int x = random.Next(edgePadding, _cellCount.x - edgePadding - width + 1);
                int y = random.Next(edgePadding, _cellCount.y - edgePadding - height + 1);

                RectInt candidate = new RectInt(x, y, width, height);
                if (!CanPlaceWall(candidate, placedWallRects))
                {
                    continue;
                }

                wallRect = candidate;
                return true;
            }

            wallRect = default;
            return false;
        }

        private bool CanPlaceWall(RectInt candidate, List<RectInt> placedWallRects)
        {
            if (OverlapsReservedCells(candidate))
            {
                return false;
            }

            RectInt paddedCandidate = Expand(candidate, _rules.WallSpacingCells);

            for (int i = 0; i < placedWallRects.Count; i++)
            {
                if (Overlaps(paddedCandidate, placedWallRects[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private bool OverlapsReservedCells(RectInt candidate)
        {
            RectInt paddedCandidate = Expand(candidate, _rules.ReservedCellPadding);

            for (int i = 0; i < _reservedCells.Count; i++)
            {
                if (paddedCandidate.Contains(_reservedCells[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static RectInt Expand(RectInt rect, int padding)
        {
            int safePadding = Mathf.Max(0, padding);
            return new RectInt(
                rect.x - safePadding,
                rect.y - safePadding,
                rect.width + safePadding * 2,
                rect.height + safePadding * 2
            );
        }

        private static bool Overlaps(RectInt a, RectInt b)
        {
            return a.xMin < b.xMax &&
                   a.xMax > b.xMin &&
                   a.yMin < b.yMax &&
                   a.yMax > b.yMin;
        }
    }
}
