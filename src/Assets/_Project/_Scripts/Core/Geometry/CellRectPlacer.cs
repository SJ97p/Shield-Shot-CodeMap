using System.Collections.Generic;
using UnityEngine;

namespace Shield_Shot.Core.Geometry
{
    /// <summary>칸 사각형을 무작위로 놓을 때의 개수, 크기, 여백, 간격, 시도 횟수를 담는 값이다.</summary>
    public readonly struct CellRectPlacementRules
    {
        /// <summary>놓을 사각형의 최소 개수다.</summary>
        public readonly int MinCount;

        /// <summary>놓을 사각형의 최대 개수다.</summary>
        public readonly int MaxCount;

        /// <summary>사각형 가로의 최소 칸 수다.</summary>
        public readonly int MinWidth;

        /// <summary>사각형 가로의 최대 칸 수다.</summary>
        public readonly int MaxWidth;

        /// <summary>사각형 세로의 칸 수다.</summary>
        public readonly int Height;

        /// <summary>격자 가장자리에서 비워 둘 칸 수다.</summary>
        public readonly int EdgePadding;

        /// <summary>비워 둘 칸에서 떨어뜨릴 칸 수다.</summary>
        public readonly int ReservedPadding;

        /// <summary>사각형끼리 떨어뜨릴 칸 수다.</summary>
        public readonly int Spacing;

        /// <summary>사각형 하나의 자리를 찾을 때 시도할 최대 횟수다.</summary>
        public readonly int MaxAttemptsPerRect;

        /// <summary>배치 규칙 값을 만든다.</summary>
        public CellRectPlacementRules(
            int minCount,
            int maxCount,
            int minWidth,
            int maxWidth,
            int height,
            int edgePadding,
            int reservedPadding,
            int spacing,
            int maxAttemptsPerRect)
        {
            MinCount = minCount;
            MaxCount = maxCount;
            MinWidth = minWidth;
            MaxWidth = maxWidth;
            Height = height;
            EdgePadding = edgePadding;
            ReservedPadding = reservedPadding;
            Spacing = spacing;
            MaxAttemptsPerRect = maxAttemptsPerRect;
        }
    }

    /// <summary>시드에 따라 서로 겹치지 않고 비워 둘 칸을 피하는 칸 사각형들을 고른다.</summary>
    public sealed class CellRectPlacer
    {
        private readonly CellRectPlacementRules _rules;
        private readonly Vector2Int _cellCount;
        private readonly IReadOnlyList<Vector2Int> _reservedCells;

        /// <summary>배치 규칙, 격자의 칸 개수, 비워 둘 칸으로 만든다.</summary>
        public CellRectPlacer(
            CellRectPlacementRules rules,
            Vector2Int cellCount,
            IReadOnlyList<Vector2Int> reservedCells)
        {
            _rules = rules;
            _cellCount = cellCount;
            _reservedCells = reservedCells;
        }

        /// <summary>시드로 개수를 뽑고, 자리를 찾은 사각형의 목록을 돌려준다. 같은 시드는 같은 결과를 낸다.</summary>
        public List<RectInt> Place(int seed, out int requestedCount)
        {
            List<RectInt> placedRects = new();
            System.Random random = new System.Random(seed);
            int minCount = Mathf.Max(0, _rules.MinCount);
            int maxCount = Mathf.Max(minCount, _rules.MaxCount);
            requestedCount = random.Next(minCount, maxCount + 1);

            for (int i = 0; i < requestedCount; i++)
            {
                if (!TryFindRect(random, placedRects, out RectInt rect))
                {
                    continue;
                }

                placedRects.Add(rect);
            }

            return placedRects;
        }

        private bool TryFindRect(System.Random random, List<RectInt> placedRects, out RectInt rect)
        {
            int maxWidth = Mathf.Max(1, _rules.MaxWidth);
            int height = Mathf.Max(1, _rules.Height);
            int edgePadding = Mathf.Max(0, _rules.EdgePadding);

            if (_cellCount.x <= edgePadding * 2 + maxWidth ||
                _cellCount.y <= edgePadding * 2 + height)
            {
                rect = default;
                return false;
            }

            for (int attempt = 0; attempt < _rules.MaxAttemptsPerRect; attempt++)
            {
                int width = random.Next(
                    Mathf.Max(1, _rules.MinWidth),
                    Mathf.Max(_rules.MinWidth, _rules.MaxWidth) + 1);
                int x = random.Next(edgePadding, _cellCount.x - edgePadding - width + 1);
                int y = random.Next(edgePadding, _cellCount.y - edgePadding - height + 1);

                RectInt candidate = new RectInt(x, y, width, height);
                if (!CanPlace(candidate, placedRects))
                {
                    continue;
                }

                rect = candidate;
                return true;
            }

            rect = default;
            return false;
        }

        private bool CanPlace(RectInt candidate, List<RectInt> placedRects)
        {
            if (ContainsReservedCell(Expand(candidate, _rules.ReservedPadding)))
            {
                return false;
            }

            RectInt paddedCandidate = Expand(candidate, _rules.Spacing);

            for (int i = 0; i < placedRects.Count; i++)
            {
                if (paddedCandidate.Overlaps(placedRects[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private bool ContainsReservedCell(RectInt rect)
        {
            for (int i = 0; i < _reservedCells.Count; i++)
            {
                if (rect.Contains(_reservedCells[i]))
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
    }
}
