using System.Collections.Generic;
using Shield_Shot.Core.Geometry;
using Shield_Shot.GameplayCore.Monster.Status;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    /// <summary>대상 Collider 범위에서 확인할 지점을 고르는 방식이다.</summary>
    internal enum BoundsSampleMode
    {
        Auto,
        Center,
        FivePoints,
        NinePoints
    }

    /// <summary>대상의 칸을 고를 때 쓰는 표본 설정과 속성 우선순위를 담는 값이다.</summary>
    internal readonly struct ElementFieldSampleSettings
    {
        public readonly BoundsSampleMode SampleMode;
        public readonly float LargeTargetCellSpan;
        public readonly bool IncludeTriggerColliders;
        public readonly ElementType[] ElementPriority;

        public ElementFieldSampleSettings(
            BoundsSampleMode sampleMode,
            float largeTargetCellSpan,
            bool includeTriggerColliders,
            ElementType[] elementPriority)
        {
            SampleMode = sampleMode;
            LargeTargetCellSpan = largeTargetCellSpan;
            IncludeTriggerColliders = includeTriggerColliders;
            ElementPriority = elementPriority;
        }
    }

    /// <summary>대상에게 적용할 효과가 있는 칸을 Collider 범위의 표본 지점으로 찾는다.</summary>
    internal sealed class ElementFieldTargetSampler
    {
        private readonly Dictionary<int, Collider[]> _collidersByTarget = new();
        private readonly Vector3[] _samplePoints = new Vector3[9];

        /// <summary>대상과 자식의 Collider를 찾아 기억하고 돌려준다.</summary>
        public Collider[] CacheColliders(StatusEffectController target)
        {
            Collider[] colliders = target.GetComponentsInChildren<Collider>();
            _collidersByTarget[target.GetInstanceID()] = colliders;
            return colliders;
        }

        /// <summary>대상 하나의 Collider 기록을 지운다.</summary>
        public void Forget(int targetId)
        {
            _collidersByTarget.Remove(targetId);
        }

        /// <summary>대상이 걸친 칸 가운데 걸 상태 이상이 있고 우선순위가 높은 활성 칸을, 없으면 얼음 지형 칸을 찾는다.</summary>
        public bool TryFindCell(
            ElementFieldGrid grid,
            StatusEffectController target,
            in ElementFieldSampleSettings settings,
            out ElementFieldCellData cellData)
        {
            int sampleCount = BuildSamplePoints(grid, target, settings);
            if (TryFindBestActiveCell(grid, sampleCount, settings.ElementPriority, out cellData))
            {
                return true;
            }

            return TryFindFrozenTerrainCell(grid, sampleCount, out cellData);
        }

        private bool TryFindBestActiveCell(
            ElementFieldGrid grid,
            int sampleCount,
            ElementType[] elementPriority,
            out ElementFieldCellData bestCellData)
        {
            int bestPriority = int.MaxValue;
            bestCellData = default;

            for (int i = 0; i < sampleCount; i++)
            {
                if (!grid.TryGetCellData(_samplePoints[i], out ElementFieldCellData cellData) ||
                    !cellData.IsActive ||
                    !ElementFieldStatusRule.HasStatusEffect(cellData.CurrentElement))
                {
                    continue;
                }

                int priority = GetElementPriority(elementPriority, cellData.CurrentElement);

                if (priority >= bestPriority)
                {
                    continue;
                }

                bestPriority = priority;
                bestCellData = cellData;

                if (bestPriority == 0)
                {
                    return true;
                }
            }

            return bestPriority < int.MaxValue;
        }

        private bool TryFindFrozenTerrainCell(
            ElementFieldGrid grid,
            int sampleCount,
            out ElementFieldCellData bestCellData)
        {
            for (int i = 0; i < sampleCount; i++)
            {
                if (!grid.TryGetCellData(_samplePoints[i], out ElementFieldCellData cellData))
                {
                    continue;
                }

                ElementType terrainEffectElement =
                    ElementFieldStatusRule.TerrainEffectElement(cellData.TerrainElement);

                if (terrainEffectElement == ElementType.None)
                {
                    continue;
                }

                bestCellData = cellData;
                bestCellData.CurrentElement = terrainEffectElement;
                bestCellData.LastReactionType = ElementReactionType.None;
                return true;
            }

            bestCellData = default;
            return false;
        }

        private int BuildSamplePoints(
            ElementFieldGrid grid,
            StatusEffectController target,
            in ElementFieldSampleSettings settings)
        {
            if (!TryGetTargetBounds(target, settings.IncludeTriggerColliders, out Bounds bounds))
            {
                _samplePoints[0] = target.transform.position;
                return 1;
            }

            BoundsSampleMode sampleMode = ResolveSampleMode(grid, bounds, settings);
            Vector3 center = bounds.center;
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;

            _samplePoints[0] = center;

            if (sampleMode == BoundsSampleMode.Center)
            {
                return 1;
            }

            _samplePoints[1] = new Vector3(min.x, center.y, center.z);
            _samplePoints[2] = new Vector3(max.x, center.y, center.z);
            _samplePoints[3] = new Vector3(center.x, center.y, min.z);
            _samplePoints[4] = new Vector3(center.x, center.y, max.z);

            if (sampleMode == BoundsSampleMode.FivePoints)
            {
                return 5;
            }

            _samplePoints[5] = new Vector3(min.x, center.y, min.z);
            _samplePoints[6] = new Vector3(min.x, center.y, max.z);
            _samplePoints[7] = new Vector3(max.x, center.y, min.z);
            _samplePoints[8] = new Vector3(max.x, center.y, max.z);

            return 9;
        }

        private static BoundsSampleMode ResolveSampleMode(
            ElementFieldGrid grid,
            Bounds bounds,
            in ElementFieldSampleSettings settings)
        {
            if (settings.SampleMode != BoundsSampleMode.Auto)
            {
                return settings.SampleMode;
            }

            Vector2 cellSize = grid.CellWorldSize;
            float targetWidthInCells = bounds.size.x / Mathf.Max(0.001f, cellSize.x);
            float targetDepthInCells = bounds.size.z / Mathf.Max(0.001f, cellSize.y);
            float maxCellSpan = Mathf.Max(targetWidthInCells, targetDepthInCells);

            return maxCellSpan >= settings.LargeTargetCellSpan
                ? BoundsSampleMode.NinePoints
                : BoundsSampleMode.FivePoints;
        }

        private bool TryGetTargetBounds(
            StatusEffectController target,
            bool includeTriggerColliders,
            out Bounds bounds)
        {
            int targetId = target.GetInstanceID();

            if (!_collidersByTarget.TryGetValue(targetId, out Collider[] colliders) ||
                colliders == null ||
                colliders.Length == 0)
            {
                colliders = CacheColliders(target);
            }

            BoundsUnion union = default;

            for (int i = 0; i < colliders.Length; i++)
            {
                Collider targetCollider = colliders[i];

                if (targetCollider == null ||
                    !targetCollider.enabled ||
                    (!includeTriggerColliders && targetCollider.isTrigger))
                {
                    continue;
                }

                union.Add(targetCollider.bounds);
            }

            bounds = union.Value;
            return union.HasValue;
        }

        private static int GetElementPriority(ElementType[] elementPriority, ElementType element)
        {
            if (elementPriority == null)
            {
                return int.MaxValue;
            }

            for (int i = 0; i < elementPriority.Length; i++)
            {
                if (elementPriority[i] == element)
                {
                    return i;
                }
            }

            return int.MaxValue - 1;
        }
    }
}
