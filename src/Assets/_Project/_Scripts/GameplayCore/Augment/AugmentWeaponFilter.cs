using System.Collections.Generic;
using Shield_Shot.GameplayCore.Weapon.Projectile;
using Shield_Shot.InputSystem.Data;

namespace Shield_Shot.GameplayCore.Augment
{
    /// <summary>증강 후보에서 지금 쓸 수 있는 무기에 효과가 없는 증강을 뺀다.</summary>
    internal static class AugmentWeaponFilter
    {
        /// <summary>쓸 수 있는 무기 종류 중 하나에라도 효과가 있는 후보만 새 목록에 담아 준다. 무기 종류가 비었으면 모르는 것으로 보고 모두 담는다.</summary>
        public static List<ProjectileBehaviorSO> KeepEffective(
            IReadOnlyList<ProjectileBehaviorSO> candidates,
            IReadOnlyList<WeaponType> usableWeaponTypes)
        {
            List<ProjectileBehaviorSO> effective = new List<ProjectileBehaviorSO>(candidates.Count);

            for (int i = 0; i < candidates.Count; i++)
            {
                if (usableWeaponTypes.Count == 0 || HasEffectWithAny(candidates[i], usableWeaponTypes))
                {
                    effective.Add(candidates[i]);
                }
            }

            return effective;
        }

        private static bool HasEffectWithAny(ProjectileBehaviorSO behavior, IReadOnlyList<WeaponType> weaponTypes)
        {
            for (int i = 0; i < weaponTypes.Count; i++)
            {
                if (behavior.HasEffectWith(weaponTypes[i]))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
