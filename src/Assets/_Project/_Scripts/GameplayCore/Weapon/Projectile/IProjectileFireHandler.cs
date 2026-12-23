using Shield_Shot.InputSystem.Data;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Weapon.Projectile
{
    /// <summary>투사체 발사와 조준 예측에 필요한 값을 제공하는 약속을 정의한다.</summary>
    public interface IProjectileFireHandler
    {
        /// <summary>발사 위치, 조준 방향, 차징 비율, 치명타 여부로 투사체를 쏜다.</summary>
        void Fire(Transform firePoint, Vector3 aimDirection, float chargeRatio, bool isCritical);
    }

    public interface IProjectileAimPredictionProvider
    {
        /// <summary>조준선 예측에 쓸 투사체 시작 위치를 돌려준다.</summary>
        Vector3 GetPredictedProjectileOrigin(Vector3 firePointPosition, Vector3 worldDirection);
        /// <summary>무기 종류의 투사체 충돌 반경을 주고, 구하지 못하면 false를 준다.</summary>
        bool TryGetProjectileCollisionRadius(WeaponType weaponType, out float radius);
    }
}
