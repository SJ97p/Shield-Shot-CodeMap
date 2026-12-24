using UnityEngine;

namespace Shield_Shot.Core.Sweep
{
    /// <summary>구나 선을 쓸어 맞은 결과를 공유 버퍼에 담아 가까운 순으로 정리한다.</summary>
    public static class SweepHits
    {
        private const int InitialCapacity = 32;
        private const int MaxCapacity = 1024;
        private const float MinSqrMagnitude = 0.0001f;

        private static RaycastHit[] _buffer = new RaycastHit[InitialCapacity];

        /// <summary>반경이 0보다 크면 구를, 아니면 선을 쓸어 맞은 결과를 가까운 순으로 hits 앞쪽에 담고 개수를 준다. 시작부터 겹친 결과는 점과 법선을 다시 구해 둔다. hits는 다음 호출이 덮어쓰므로 결과를 다 쓰기 전에 다시 부르지 않는다.</summary>
        public static int CastSorted(
            Vector3 origin,
            float radius,
            Vector3 direction,
            float distance,
            int layerMask,
            QueryTriggerInteraction triggerInteraction,
            out RaycastHit[] hits)
        {
            int count = Cast(origin, radius, direction, distance, layerMask, triggerInteraction);

            // 버퍼가 가득 찼으면 잘린 결과일 수 있어 늘려서 다시 쓴다.
            while (count >= _buffer.Length && _buffer.Length < MaxCapacity)
            {
                _buffer = new RaycastHit[_buffer.Length * 2];
                count = Cast(origin, radius, direction, distance, layerMask, triggerInteraction);
            }

            SortByDistance(_buffer, count);

            for (int i = 0; i < count; i++)
            {
                if (IsRawStartOverlap(_buffer[i]))
                {
                    ResolveStartOverlap(ref _buffer[i], origin, radius, direction);
                }
            }

            hits = _buffer;
            return count;
        }

        /// <summary>시작부터 겹쳐 있어 거리 0으로 돌아온 결과이면서 그 면에서 멀어지는 방향으로 쓸고 있는지 알려 준다. 참이면 막힌 것이 아니다.</summary>
        public static bool IsLeavingStartOverlap(in RaycastHit hit, Vector3 direction)
        {
            return hit.distance <= 0f && Vector3.Dot(direction, hit.normal) >= 0f;
        }

        private static int Cast(
            Vector3 origin,
            float radius,
            Vector3 direction,
            float distance,
            int layerMask,
            QueryTriggerInteraction triggerInteraction)
        {
            return radius > 0f
                ? Physics.SphereCastNonAlloc(origin, radius, direction, _buffer, distance, layerMask, triggerInteraction)
                : Physics.RaycastNonAlloc(origin, direction, _buffer, distance, layerMask, triggerInteraction);
        }

        // 결과 수가 적어 삽입 정렬로 충분하고, 거리가 같은 결과의 순서가 바뀌지 않는다.
        private static void SortByDistance(RaycastHit[] hits, int count)
        {
            for (int i = 1; i < count; i++)
            {
                RaycastHit current = hits[i];
                int j = i - 1;

                while (j >= 0 && hits[j].distance > current.distance)
                {
                    hits[j + 1] = hits[j];
                    j--;
                }

                hits[j + 1] = current;
            }
        }

        // 물리 엔진은 시작부터 겹친 콜라이더를 거리 0, 점 (0,0,0)으로 돌려준다.
        private static bool IsRawStartOverlap(in RaycastHit hit)
        {
            return hit.distance <= 0f && hit.point == Vector3.zero;
        }

        // 콜라이더에서 시작점에 가장 가까운 점을 닿은 점으로 삼는다.
        // 구하지 못하면(중심이 콜라이더 안이거나 지원하지 않는 모양) 진행 방향 바로 앞에 면이 있는 것으로 본다.
        private static void ResolveStartOverlap(ref RaycastHit hit, Vector3 origin, float radius, Vector3 direction)
        {
            Collider collider = hit.collider;

            if (collider != null && SupportsClosestPoint(collider))
            {
                Vector3 closestPoint = collider.ClosestPoint(origin);
                Vector3 toOrigin = origin - closestPoint;

                if (toOrigin.sqrMagnitude > MinSqrMagnitude)
                {
                    hit.point = closestPoint;
                    hit.normal = toOrigin.normalized;
                    return;
                }
            }

            Vector3 forward = direction.sqrMagnitude > MinSqrMagnitude
                ? direction.normalized
                : Vector3.forward;

            hit.point = origin + forward * Mathf.Max(0f, radius);
            hit.normal = -forward;
        }

        private static bool SupportsClosestPoint(Collider collider)
        {
            return collider is BoxCollider ||
                   collider is SphereCollider ||
                   collider is CapsuleCollider ||
                   (collider is MeshCollider meshCollider && meshCollider.convex);
        }
    }
}
