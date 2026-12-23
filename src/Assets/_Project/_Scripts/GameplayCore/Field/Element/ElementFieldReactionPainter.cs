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

            int cellRadius = Mathf.Max(0, hotWindReaction.SpreadCellRadius);
            for (int x = -cellRadius; x <= cellRadius; x++)
            {
                for (int y = -cellRadius; y <= cellRadius; y++)
                {
                    Vector2Int coord = origin + new Vector2Int(x, y);

                    if (coord == origin || !CanSpreadToCell(hotWindReaction, coord))
                    {
                        continue;
                    }

                    PaintCell(coord, fireContext, fireDuration, false);
                }
            }
        }

        /// <summary>지워진 칸의 열풍 주기 기록을 버린다.</summary>
        public void ForgetCell(Vector2Int coord)
        {
            _nextHotWindFireRefreshTimeByCell.Remove(coord);
        }

        private void PaintCell(Vector2Int coord, ElementPaintContext paintContext, float duration, bool allowSpread)
        {
            if (paintContext.Element == ElementType.None ||
                !_grid.TryGetCellData(coord, out ElementFieldCellData data))
            {
                return;
            }

            ElementReactionResult reaction = ElementReactionResolver.Resolve(
                data.TerrainElement,
                data.CurrentElement,
                paintContext
            );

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

            ElementType previousElement = data.CurrentElement;
            data.CurrentElement = resultElement;
            data.ElementLevel = previousElement == resultElement
                ? Mathf.Max(data.ElementLevel, paintContext.ElementLevel)
                : paintContext.ElementLevel;
            data.RemainingTime = Mathf.Max(data.RemainingTime, duration * Mathf.Max(0f, reaction.DurationMultiplier));
            data.LastReactionType = reaction.ReactionType;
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

            if (allowSpread && reaction.SpreadCellRadius > 0)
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
            int cellRadius = Mathf.Max(0, reaction.SpreadCellRadius);
            float spreadDuration = sourceDuration * Mathf.Max(0f, reaction.SpreadDurationMultiplier);
            int spreadCount = 0;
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
                    spreadCount++;
                }
            }

            _spreadCellBuffer.Sort((left, right) =>
            {
                int leftDistance = Mathf.Abs(left.x - origin.x) + Mathf.Abs(left.y - origin.y);
                int rightDistance = Mathf.Abs(right.x - origin.x) + Mathf.Abs(right.y - origin.y);
                return leftDistance.CompareTo(rightDistance);
            });

            if (_spreadCellBuffer.Count > 0)
            {
                // 그리드 컴포넌트에서 돌려 그리드가 사라지면 확산도 함께 멈추게 한다.
                _grid.StartCoroutine(PaintReactionSpreadRoutine(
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
                    $"CellRadius: {cellRadius}, PaintedCells: {spreadCount}"
                );
            }
        }

        private IEnumerator PaintReactionSpreadRoutine(
            Vector2Int[] spreadCells,
            ElementPaintContext paintContext,
            float spreadDuration,
            float spreadDelay,
            ElementReactionResult reaction)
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

        private bool CanSpreadToCell(ElementReactionResult reaction, Vector2Int coord)
        {
            if (!_grid.TryGetCellData(coord, out ElementFieldCellData data))
            {
                return false;
            }

            if (reaction.ReactionType == ElementReactionType.SpreadFire)
            {
                return data.TerrainElement == TerrainElementType.Grass;
            }

            if (reaction.ReactionType == ElementReactionType.HotWind)
            {
                return data.CurrentElement != ElementType.Wind;
            }

            return true;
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

                ElementType previousElement = data.CurrentElement;
                data.TerrainElement = TerrainElementType.Ice;
                data.CurrentElement = ElementType.Ice;
                data.ElementLevel = previousElement == ElementType.Ice
                    ? Mathf.Max(data.ElementLevel, paintContext.ElementLevel)
                    : paintContext.ElementLevel;
                data.RemainingTime = Mathf.Max(data.RemainingTime, freezeDuration);
                data.LastReactionType = ElementReactionType.Freeze;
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
    }
}
