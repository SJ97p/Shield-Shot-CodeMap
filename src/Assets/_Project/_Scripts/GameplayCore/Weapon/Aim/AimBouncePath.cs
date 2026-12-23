using System.Collections.Generic;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Weapon.Aim
{
    /// <summary>벽 반사를 예측해 조준선이 지나는 점 목록을 만든다.</summary>
    internal sealed class AimBouncePath
    {
        private readonly List<Vector3> _points = new List<Vector3>();

        /// <summary>벽에서 반사되는 조준선 점 목록을 계산하며, 돌려준 목록은 다음 호출 때 다시 쓴다.</summary>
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
                if (TryCastPrediction(curOrigin, curDir, remainingDistance, castRadius, wallLayerMask, out RaycastHit hit))
                {
                    Vector3 incomingDir = curDir;
                    remainingDistance -= Mathf.Max(hit.distance, 0.001f);
                    Vector3 bouncePoint = GetBouncePoint(hit, castRadius);

                    if (remainingBounceCount <= 0)
                    {
                        _points.Add(bouncePoint);
                        break;
                    }

                    remainingBounceCount--;
                    curDir = Vector3.Reflect(incomingDir, hit.normal);

                    curDir.y = 0f;
                    curDir = curDir.normalized;
                    AddBounceCornerPoints(_points, bouncePoint, incomingDir, curDir, cornerInset);
                    curOrigin = bouncePoint + curDir * 0.01f;
                }
                else
                {
                    _points.Add(curOrigin + curDir * remainingDistance);
                    return _points;
                }
            }

            return _points;
        }

        private static bool TryCastPrediction(
            Vector3 origin,
            Vector3 direction,
            float distance,
            float castRadius,
            LayerMask wallLayerMask,
            out RaycastHit hit)
        {
            if (castRadius > 0f)
            {
                return Physics.SphereCast(origin, castRadius, direction, out hit, distance, wallLayerMask);
            }

            return Physics.Raycast(origin, direction, out hit, distance, wallLayerMask);
        }

        private static Vector3 GetBouncePoint(RaycastHit hit, float castRadius)
        {
            if (castRadius <= 0f || hit.normal.sqrMagnitude <= 0.0001f)
            {
                return hit.point;
            }

            return hit.point + hit.normal.normalized * castRadius;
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
