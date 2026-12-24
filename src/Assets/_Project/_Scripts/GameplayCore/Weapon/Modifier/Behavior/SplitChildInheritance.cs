using UnityEngine;

namespace Shield_Shot.GameplayCore.Weapon.Projectile
{
    /// <summary>분열로 생긴 자식 투사체가 부모에게서 물려받는 값을 한곳에서 정한다.</summary>
    public static class SplitChildInheritance
    {
        private const float MinSpeed = 0.0001f;

        /// <summary>부모의 속도 기준, 충전, 피해, 치명타, 무기 종류, 발사자 능력치와 분열을 뺀 행동을 자식에게 옮기고, 자식을 부모의 속력으로 지정한 방향에 보낸다.</summary>
        public static void Apply(ProjectileBase parent, ProjectileBase child, Vector3 childDirection)
        {
            float parentSpeed = parent.Velocity.magnitude;
            float speed = parentSpeed > MinSpeed ? parentSpeed : parent.BaseSpeed;

            child.BaseSpeed = parent.BaseSpeed;
            child.ChargeRatio = parent.ChargeRatio;
            child.Velocity = childDirection * speed;
            child.ProjectileDamage = parent.ProjectileDamage;
            child.IsCritical = parent.IsCritical;
            child.SourceWeaponType = parent.SourceWeaponType;
            child.ShooterStats = parent.ShooterStats;

            // 분열은 한 번만 쓰이고, 나머지 행동만 자식에게 복사한다.
            parent.CopyBehaviorsTo(child, typeof(SplitCollisionBehavior));
        }
    }
}
