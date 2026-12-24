using Shield_Shot.InputSystem.Data;

namespace Shield_Shot.GameplayCore.Weapon.Projectile
{
    /// <summary>활을 최대 충전으로 쏜 발사에 더할 관통 횟수를 정한다.</summary>
    public static class BowFullChargePierce
    {
        /// <summary>최대 충전으로 보는 충전 비율의 기본 기준이다.</summary>
        public const float DefaultThreshold = 0.99f;

        /// <summary>최대 충전일 때 더하는 관통 횟수의 기본값이다.</summary>
        public const int DefaultBonus = 1;

        /// <summary>활이고 충전 비율이 threshold 이상이면 bonus를, 아니면 0을 준다. 음수 bonus는 0으로 본다.</summary>
        public static int GetBonus(WeaponType weaponType, float chargeRatio, float threshold, int bonus)
        {
            bool isFullChargeBow = weaponType == WeaponType.Bow && chargeRatio >= threshold;
            return isFullChargeBow && bonus > 0 ? bonus : 0;
        }
    }
}
