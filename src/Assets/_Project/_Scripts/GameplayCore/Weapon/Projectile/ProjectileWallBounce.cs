using Shield_Shot.Core.Geometry;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Weapon.Projectile
{
    /// <summary>투사체가 벽에서 튕길 때의 면 법선, 튕긴 뒤 위치, 정반사와 난반사 방향 규칙을 한곳에 둔다.</summary>
    public static class ProjectileWallBounce
    {
        /// <summary>튕긴 뒤 투사체 표면과 벽 사이에 두는 여유 거리다.</summary>
        public const float WallSkin = 0.03f;

        private const float DiffuseBaseAngle = 45f;
        private const float DiffuseAnglePerLevel = 15f;
        private const float DiffuseMaxAngle = 90f;

        /// <summary>맞은 면의 법선을 XZ 평면에 눕혀 준다.</summary>
        public static Vector3 SurfaceNormal(Vector3 hitNormal)
        {
            return PlanarReflection.FlattenToXZ(hitNormal, Vector3.forward);
        }

        /// <summary>벽에 닿은 점에서 투사체 반경과 여유 거리만큼 벽 밖으로 나온 중심 위치를 준다. surfaceNormal은 SurfaceNormal로 눕힌 법선이다.</summary>
        public static Vector3 ExitPosition(Vector3 hitPoint, Vector3 surfaceNormal, float projectileRadius)
        {
            return PlanarReflection.PushOut(hitPoint, surfaceNormal, Mathf.Max(0f, projectileRadius), WallSkin);
        }

        /// <summary>맞은 면에 정반사해 튕겨 나가는 XZ 평면 위 단위 방향을 준다.</summary>
        public static Vector3 MirrorDirection(Vector3 incomingDirection, Vector3 hitNormal)
        {
            return PlanarReflection.Reflect(incomingDirection, hitNormal, Vector3.forward);
        }

        /// <summary>난반사 레벨에서 면 법선 좌우로 벌어질 수 있는 최대 각도(도)를 준다.</summary>
        public static float DiffuseSpreadAngle(int level)
        {
            return Mathf.Min(DiffuseMaxAngle, BehaviorLevelFormula.Linear(DiffuseBaseAngle, DiffuseAnglePerLevel, level));
        }

        /// <summary>눕힌 면 법선을 각도(도)만큼 돌린 난반사 방향을 준다.</summary>
        public static Vector3 DiffuseDirection(Vector3 surfaceNormal, float degrees)
        {
            return PlanarReflection.FlattenToXZ(PlanarReflection.RotateAroundY(surfaceNormal, degrees), surfaceNormal);
        }
    }
}
