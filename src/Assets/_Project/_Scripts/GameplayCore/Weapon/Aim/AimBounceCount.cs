using System.Collections.Generic;
using Shield_Shot.GameplayCore.Weapon.Core;
using Shield_Shot.GameplayCore.Weapon.Projectile;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Weapon.Aim
{
    /// <summary>플레이어의 반사 특성으로 조준선의 벽 반사 횟수를 정한다.</summary>
    internal static class AimBounceCount
    {
        /// <summary>플레이어의 반사 특성 레벨을 더한 벽 반사 횟수를 계산하며, 상태가 없으면 기본값을 돌려준다.</summary>
        public static int Calculate(
            WeaponBase weapon,
            ProjectileBehaviorSO reflectBehavior,
            int defaultCount,
            int countPerLevel,
            bool enableDebugLogging)
        {
            if (!TryGetPlayerStatus(weapon, out PlayerStatus playerStatus))
            {
                if (enableDebugLogging)
                {
                    Debug.Log(
                        "[AimLineDebug] PlayerStatus 못 찾음 → " +
                        "defaultBounceCount 사용");
                }

                return defaultCount;
            }

            int index = FindReflectIndex(playerStatus.CurrentBehaviors, reflectBehavior);
            int level = index >= 0 ? playerStatus.CurrentBehaviors[index].Level : 0;
            int bounceCount = defaultCount + level * countPerLevel;

            if (enableDebugLogging)
            {
                Debug.Log(
                    $"[AimLineDebug] PlayerStatus: {playerStatus.name}, " +
                    $"ReflectFound: {index >= 0}, " +
                    $"Level: {level}, " +
                    $"최종 BounceCount: " +
                    $"{bounceCount}");
            }

            return bounceCount;
        }

        // 조준 중 프레임마다 불리므로 람다 대신 반복문으로 찾아 할당을 만들지 않는다.
        private static int FindReflectIndex(List<ActiveBehavior> behaviors, ProjectileBehaviorSO reflectBehavior)
        {
            for (int i = 0; i < behaviors.Count; i++)
            {
                if (IsReflectBehavior(behaviors[i], reflectBehavior))
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool TryGetPlayerStatus(WeaponBase weapon, out PlayerStatus playerStatus)
        {
            playerStatus = null;

            if (weapon != null && weapon.TryGetComponent(out playerStatus))
            {
                return true;
            }

            return LocalPlayerStatusContext.TryGet(out playerStatus);
        }

        private static bool IsReflectBehavior(ActiveBehavior behavior, ProjectileBehaviorSO reflectBehavior)
        {
            ProjectileBehaviorSO behaviorSO = behavior.BehaviorSO;
            if (behaviorSO == null)
            {
                return false;
            }

            if (reflectBehavior != null &&
                string.Equals(behaviorSO.BehaviorID, reflectBehavior.BehaviorID, System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            string id = string.IsNullOrWhiteSpace(behaviorSO.BehaviorID)
                ? string.Empty
                : behaviorSO.BehaviorID.Trim();
            string typeName = behaviorSO.GetType().Name;

            return id == "1" ||
                   string.Equals(id, "StandardReflect", System.StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(id, "RandomReflect", System.StringComparison.OrdinalIgnoreCase) ||
                   typeName.IndexOf("StandardReflect", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("RandomReflect", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
