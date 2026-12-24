using UnityEngine;

namespace Shield_Shot.GameplayCore.Weapon.Projectile
{
    /// <summary>남은 횟수만큼 투사체를 벽에서 정반사시킨다.</summary>
    public class StandardReflectCollisionBehavior : ICollisionBehavior, ICopyableCollisionBehavior
    {
        private int _remainingReflectCount;

        public StandardReflectCollisionBehavior(int reflectCount)
        {
            _remainingReflectCount = Mathf.Max(0, reflectCount);
        }

        /// <summary>남은 반사 횟수가 같은 별도 복사본을 만든다.</summary>
        public ICollisionBehavior CreateCopy()
        {
            return new StandardReflectCollisionBehavior(_remainingReflectCount);
        }

        /// <summary>횟수가 남으면 벽에서 수평 정반사시키고, 없으면 투사체를 반환하거나 없앤다.</summary>
        public void OnCollide(ProjectileBase projectile, RaycastHit hitInfo)
        {
            if (projectile == null) return;

            if (_remainingReflectCount <= 0)
            {
                projectile.ReleaseOrDestroy();
                return;
            }

            Vector3 incomingDirection = projectile.Velocity.sqrMagnitude > 0.0001f
                ? projectile.Velocity.normalized
                : projectile.transform.forward;

            Vector3 surfaceNormal = ProjectileWallBounce.SurfaceNormal(hitInfo.normal);
            Vector3 reflectedDir = ProjectileWallBounce.MirrorDirection(incomingDirection, hitInfo.normal);

            float speed = projectile.Velocity.magnitude > 0.0001f
                ? projectile.Velocity.magnitude
                : projectile.BaseSpeed;

            projectile.transform.position = ProjectileWallBounce.ExitPosition(hitInfo.point, surfaceNormal, projectile.ProjectileRadius);
            projectile.Velocity = reflectedDir * speed;
            _remainingReflectCount--;
        }
    }
}
