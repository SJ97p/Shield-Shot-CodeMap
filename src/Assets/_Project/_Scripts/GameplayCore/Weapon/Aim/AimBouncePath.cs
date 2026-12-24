using System.Collections.Generic;
using Shield_Shot.Core.Sweep;
using Shield_Shot.GameplayCore.Weapon.Projectile;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Weapon.Aim
{
    /// <summary>벽 반사를 예측해 조준선이 지나는 점 목록을 만든다.</summary>
    internal sealed class AimBouncePath
    {
        private readonly List<Vector3> _points = new List<Vector3>();

        /// <summary>실제 투사체와 같은 벽 판정과 반사 규칙으로 조준선 점 목록을 계산하며, 돌려준 목록은 다음 호출 때 다시 쓴다.</summary>
        public List<Vector3> Calculate(
            Vector3 origin,
            Vector3 direction,
            float distance,
            int bounceCount,
            float castRadius,
            LayerMask wallLayerMask,
            float cornerInset)
        {
            _points.Clear();
            _points.Add(origin);
            float remainingDistance = distance;

            var curOrigin = origin;
            var curDir = direction;
            int remainingBounceCount = Mathf.Max(0, bounceCount);

            while (remainingDistance > 0f)
            {
                if (!TryFindWall(curOrigin, curDir, remainingDistance, castRadius, wallLayerMask, out RaycastHit hit))
                {
                    _points.Add(curOrigin + curDir * remainingDistance);
                    return _points;
                }

                Vector3 incomingDir = curDir;
                remainingDistance -= Mathf.Max(hit.distance, 0.001f);

                // 튕긴 뒤 위치와 방향은 실제 투사체의 반사 행동과 같은 부품으로 구한다.
                Vector3 surfaceNormal = ProjectileWallBounce.SurfaceNormal(hit.normal);
                Vector3 bouncePoint = ProjectileWallBounce.ExitPosition(hit.point, surfaceNormal, castRadius);

                if (remainingBounceCount <= 0)
                {
                    _points.Add(bouncePoint);
                    break;
                }

                remainingBounceCount--;
                curDir = ProjectileWallBounce.MirrorDirection(incomingDir, hit.normal);
                AddBounceCornerPoints(_points, bouncePoint, incomingDir, curDir, cornerInset);
                curOrigin = bouncePoint;
            }

            return _points;
        }

        // 실제 투사체처럼 가까운 결과부터 보고, 시작부터 닿아 있던 벽에서 멀어지는 중이면 넘긴다.
        private static bool TryFindWall(
            Vector3 origin,
            Vector3 direction,
            float distance,
            float castRadius,
            LayerMask wallLayerMask,
            out RaycastHit hit)
        {
            int hitCount = SweepHits.CastSorted(
                origin,
                castRadius,
                direction,
                distance,
                wallLayerMask.value,
                QueryTriggerInteraction.Collide,
                out RaycastHit[] hits);

            for (int i = 0; i < hitCount; i++)
            {
                if (SweepHits.IsLeavingStartOverlap(hits[i], direction))
                {
                    continue;
                }

                hit = hits[i];
                return true;
            }

            hit = default;
            return false;
        }

        private static void AddBounceCornerPoints(
            List<Vector3> points,
            Vector3 hitPoint,
            Vector3 incomingDir,
            Vector3 reflectedDir,
            float cornerInset)
        {
            float inset = Mathf.Max(0f, cornerInset);

            if (inset <= 0f)
            {
                points.Add(hitPoint);
                return;
            }

            Vector3 beforeCorner = hitPoint - incomingDir.normalized * inset;
            Vector3 afterCorner = hitPoint + reflectedDir.normalized * inset;

            if (points.Count > 0 && Vector3.Distance(points[^1], beforeCorner) > 0.001f)
            {
                points.Add(beforeCorner);
            }

            points.Add(hitPoint);

            if (Vector3.Distance(hitPoint, afterCorner) > 0.001f)
            {
                points.Add(afterCorner);
            }
        }
    }
}
