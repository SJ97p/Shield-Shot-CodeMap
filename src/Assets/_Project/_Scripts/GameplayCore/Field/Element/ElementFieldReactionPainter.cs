using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    /// <summary>칠한 속성의 반응을 계산해 확산, 물 얼리기, 열풍 불 붙이기를 칸에 적용한다.</summary>
    internal sealed class ElementFieldReactionPainter
    {
        private readonly ElementFieldGrid _grid;
        private readonly Dictionary<Vector2Int, float> _nextHotWindFireRefreshTimeByCell = new();
        private readonly List<Vector2Int> _spreadCellBuffer = new();
        private readonly HashSet<SpreadKey> _runningSpreads = new();
        private readonly Queue<Vector2Int> _terrainFloodQueue = new();
        private readonly HashSet<Vector2Int> _terrainFloodVisited = new();

        public ElementFieldReactionPainter(ElementFieldGrid grid)
        {
            _grid = grid;
        }

        /// <summary>칸에 속성을 칠하고 반응이 정한 만큼 주변 칸으로 퍼뜨린다.</summary>
        public void Paint(Vector2Int coord, ElementPaintContext paintContext, float duration)
        {
            PaintCell(coord, paintContext, duration, true);
        }

        /// <summary>열풍이 남아 있는 칸이면 주기마다 주변 칸에 불을 다시 붙인다.</summary>
        public void TickHotWind(
            Vector2Int origin,
            ElementFieldCellData data,
            float refreshInterval,
            float baseFireDuration)
        {
            if (data.CurrentElement != ElementType.Wind ||
                data.LastReactionType != ElementReactionType.HotWind)
            {
                return;
            }

            if (_nextHotWindFireRefreshTimeByCell.TryGetValue(origin, out float nextRefreshTime) &&
                Time.time < nextRefreshTime)
            {
                return;
            }

            ElementPaintContext windContext = new ElementPaintContext(
                ElementType.Wind,
                data.ElementLevel
            );
            ElementReactionResult hotWindReaction = ElementReactionResolver.Resolve(
                data.TerrainElement,
                data.CurrentElement,
                windContext
            );

            if (hotWindReaction.ReactionType != ElementReactionType.HotWind ||
                hotWindReaction.SpreadCellRadius <= 0)
            {
                return;
            }

            _nextHotWindFireRefreshTimeByCell[origin] = Time.time + refreshInterval;

            float fireDuration = baseFireDuration *
                Mathf.Max(0f, hotWindReaction.SpreadDurationMultiplier);
            ElementPaintContext fireContext = new ElementPaintContext(
                ElementType.Fire,
                data.ElementLevel
            );

            // 확산을 끈 칠은 버퍼를 다시 쓰지 않으므로 도는 동안 버퍼가 바뀌지 않는다.
            CollectSpreadCells(origin, hotWindReaction);
            for (int i = 0; i < _spreadCellBuffer.Count; i++)
            {
                PaintCell(_spreadCellBuffer[i], fireContext, fireDuration, false);
            }
        }

        /// <summary>지워진 칸의 열풍 주기 기록을 버린다.</summary>
        public void ForgetCell(Vector2Int coord)
        {
            _nextHotWindFireRefreshTimeByCell.Remove(coord);
        }

        /// <summary>퍼지는 중인 확산을 모두 멈추고 퍼지는 중이라는 기록도 비운다.</summary>
        public void StopAllSpreads()
        {
            // 그리드에서 도는 코루틴은 확산뿐이다.
            _grid.StopAllCoroutines();
            _runningSpreads.Clear();
        }

        private void PaintCell(Vector2Int coord, ElementPaintContext paintContext, float duration, bool allowSpread)
        {
            if (paintContext.Element == ElementType.None ||
                !_grid.TryGetCellData(coord, out ElementFieldCellData data))
            {
                return;
            }

            ElementReactionResult reaction = ElementReactionResolver.Resolve(data, paintContext);

            ElementType resultElement = reaction.HasReaction
                ? reaction.ResultElement
                : paintContext.Element;

            if (resultElement == ElementType.None)
            {
                _grid.ClearCellAt(coord);
                return;
            }

            if (reaction.ReactionType == ElementReactionType.Freeze &&
                data.TerrainElement == TerrainElementType.Water)
            {
                FreezeConnectedWaterTerrain(coord, paintContext, duration, reaction);
                return;
            }

            data = ElementReactionResolver.ApplyPaint(
                data,
                resultElement,
                paintContext.ElementLevel,
                duration,
                reaction);
            _grid.CommitPaintedCell(coord, data, reaction, paintContext.Element, duration);

            if (_grid.LogReactionPaint && reaction.ReactionType != ElementReactionType.Ignite)
            {
                Debug.Log(
                    $"[ElementFieldGrid] Paint reaction {reaction.ReactionType} at {coord}. " +
                    $"Terrain: {data.TerrainElement}, Incoming: {paintContext.Element}, " +
                    $"Level: {paintContext.ElementLevel}, Result: {resultElement}, Duration: {data.RemainingTime:0.00}, " +
                    $"SpreadCellRadius: {reaction.SpreadCellRadius}, " +
                    $"SpreadDelay: {reaction.SpreadDelay:0.00}"
                );
            }

            // 꺼진 그리드에서는 시작하지 않는다. 꺼질 때 비운 기록이 끝낼 코루틴 없이 다시 남지 않게 한다.
            if (allowSpread &&
                _grid.isActiveAndEnabled &&
                ElementReactionResolver.CanStartSpread(
                    reaction,
                    _runningSpreads.Contains(new SpreadKey(coord, reaction.ReactionType))))
            {
                ElementType spreadElement = reaction.SpreadElement != ElementType.None
                    ? reaction.SpreadElement
                    : resultElement;
                PaintReactionSpread(coord, paintContext, spreadElement, duration, reaction);
            }
        }

        private void PaintReactionSpread(
            Vector2Int origin,
            ElementPaintContext sourceContext,
            ElementType element,
            float sourceDuration,
            ElementReactionResult reaction)
        {
            float spreadDuration = sourceDuration * Mathf.Max(0f, reaction.SpreadDurationMultiplier);
            CollectSpreadCells(origin, reaction);
            int spreadCount = _spreadCellBuffer.Count;

            if (spreadCount > 0)
            {
                SortSpreadCellsByDistance(origin);

                // 지연이 0이면 StartCoroutine 안에서 확산이 끝나므로 기록을 먼저 남긴다.
                SpreadKey spreadKey = new SpreadKey(origin, reaction.ReactionType);
                _runningSpreads.Add(spreadKey);

                // 그리드 컴포넌트에서 돌려 그리드가 사라지면 확산도 함께 멈추게 한다.
                _grid.StartCoroutine(PaintReactionSpreadRoutine(
                    spreadKey,
                    _spreadCellBuffer.ToArray(),
                    new ElementPaintContext(
                        element,
                        sourceContext.ElementLevel,
                        sourceContext.PowerMultiplier,
                        sourceContext.Source
                    ),
                    spreadDuration,
                    reaction.SpreadDelay,
                    reaction
                ));
            }

            if (_grid.LogReactionPaint)
            {
                Debug.Log(
                    $"[ElementFieldGrid] Spread {reaction.ReactionType} from {origin}. " +
                    $"CellRadius: {reaction.SpreadCellRadius}, PaintedCells: {spreadCount}"
                );
            }
        }

        // 정렬용 람다가 출발 칸을 붙잡아 할당하므로, 확산을 시작할 때만 부르도록 나눠 둔다.
        private void SortSpreadCellsByDistance(Vector2Int origin)
        {
            _spreadCellBuffer.Sort((left, right) =>
            {
                int leftDistance = Mathf.Abs(left.x - origin.x) + Mathf.Abs(left.y - origin.y);
                int rightDistance = Mathf.Abs(right.x - origin.x) + Mathf.Abs(right.y - origin.y);
                return leftDistance.CompareTo(rightDistance);
            });
        }

        private IEnumerator PaintReactionSpreadRoutine(
            SpreadKey spreadKey,
            Vector2Int[] spreadCells,
            ElementPaintContext paintContext,
            float spreadDuration,
            float spreadDelay,
            ElementReactionResult reaction)
        {
            // 칠하는 도중 예외가 나도 기록이 남아 그 칸의 확산을 계속 막지 않게 한다.
            try
            {
                for (int i = 0; i < spreadCells.Length; i++)
                {
                    if (spreadDelay > 0f)
                    {
                        yield return new WaitForSeconds(spreadDelay);
                    }

                    if (!CanSpreadToCell(reaction, spreadCells[i]))
                    {
                        continue;
                    }

                    PaintCell(spreadCells[i], paintContext, spreadDuration, false);
                }
            }
            finally
            {
                _runningSpreads.Remove(spreadKey);
            }
        }

        private void CollectSpreadCells(Vector2Int origin, ElementReactionResult reaction)
        {
            int cellRadius = Mathf.Max(0, reaction.SpreadCellRadius);
            _spreadCellBuffer.Clear();

            for (int x = -cellRadius; x <= cellRadius; x++)
            {
                for (int y = -cellRadius; y <= cellRadius; y++)
                {
                    Vector2Int coord = origin + new Vector2Int(x, y);

                    if (coord == origin || !CanSpreadToCell(reaction, coord))
                    {
                        continue;
                    }

                    _spreadCellBuffer.Add(coord);
                }
            }
        }

        private bool CanSpreadToCell(ElementReactionResult reaction, Vector2Int coord)
        {
            return _grid.TryGetCellData(coord, out ElementFieldCellData data) &&
                   ElementReactionResolver.CanSpreadTo(
                       reaction.ReactionType,
                       data.TerrainElement,
                       data.CurrentElement);
        }

        private void FreezeConnectedWaterTerrain(
            Vector2Int origin,
            ElementPaintContext paintContext,
            float duration,
            ElementReactionResult reaction)
        {
            _terrainFloodQueue.Clear();
            _terrainFloodVisited.Clear();

            _terrainFloodQueue.Enqueue(origin);
            _terrainFloodVisited.Add(origin);

            float freezeDuration = duration * Mathf.Max(0f, reaction.DurationMultiplier);

            while (_terrainFloodQueue.Count > 0)
            {
                Vector2Int coord = _terrainFloodQueue.Dequeue();

                if (!_grid.TryGetCellData(coord, out ElementFieldCellData data) ||
                    data.TerrainElement != TerrainElementType.Water)
                {
                    continue;
                }

                data.TerrainElement = TerrainElementType.Ice;
                data = ElementReactionResolver.ApplyPaint(
                    data,
                    ElementType.Ice,
                    paintContext.ElementLevel,
                    duration,
                    reaction);
                _grid.CommitFrozenCell(coord, data, reaction, freezeDuration);

                EnqueueWaterNeighbor(coord + Vector2Int.right);
                EnqueueWaterNeighbor(coord + Vector2Int.left);
                EnqueueWaterNeighbor(coord + Vector2Int.up);
                EnqueueWaterNeighbor(coord + Vector2Int.down);
            }
        }

        private void EnqueueWaterNeighbor(Vector2Int coord)
        {
            if (_terrainFloodVisited.Contains(coord) ||
                !_grid.TryGetCellData(coord, out ElementFieldCellData data) ||
                data.TerrainElement != TerrainElementType.Water)
            {
                return;
            }

            _terrainFloodVisited.Add(coord);
            _terrainFloodQueue.Enqueue(coord);
        }

        // 매 프레임 찾으므로 박싱이 없도록 비교와 해시를 직접 정한다.
        private readonly struct SpreadKey : System.IEquatable<SpreadKey>
        {
            private readonly Vector2Int _origin;
            private readonly ElementReactionType _reactionType;

            public SpreadKey(Vector2Int origin, ElementReactionType reactionType)
            {
                _origin = origin;
                _reactionType = reactionType;
            }

            public bool Equals(SpreadKey other)
            {
                return _origin == other._origin && _reactionType == other._reactionType;
            }

            public override bool Equals(object obj)
            {
                return obj is SpreadKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                return (_origin.GetHashCode() * 397) ^ (int)_reactionType;
            }
        }
    }
}
