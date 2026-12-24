using System.Collections.Generic;
using Shield_Shot.GameplayCore.Weapon.Core;
using Shield_Shot.GameplayCore.Weapon.Projectile;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Weapon.Aim
{
    /// <summary>플레이어의 반사 특성으로 조준선이 끝나기 전에 그릴 정반사 횟수를 정한다.</summary>
    internal static class AimBounceCount
    {
        /// <summary>플레이어의 정반사 레벨과 난반사 보유 여부로 조준선에 그릴 정반사 횟수를 주며, 플레이어 상태가 없으면 기본값을 돌려준다.</summary>
        public static int Calculate(
            WeaponBase weapon,
            int defaultCount,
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

            ReadReflectBehaviors(playerStatus.CurrentBehaviors, out int standardLevel, out bool hasDiffuse);
            int bounceCount = StandardBouncesBeforeDiffuse(defaultCount, standardLevel, hasDiffuse);

            if (enableDebugLogging)
            {
                Debug.Log(
                    $"[AimLineDebug] PlayerStatus: {playerStatus.name}, " +
                    $"StandardLevel: {standardLevel}, " +
                    $"HasDiffuse: {hasDiffuse}, " +
                    $"최종 BounceCount: " +
                    $"{bounceCount}");
            }

            return bounceCount;
        }

        /// <summary>첫 난반사 전까지 일어나는 정반사 횟수를 준다. 난반사가 있으면 0이고, 없으면 기본값에 정반사 레벨의 횟수를 더한 값이다.</summary>
        public static int StandardBouncesBeforeDiffuse(int defaultCount, int standardLevel, bool hasDiffuse)
        {
            // 투사체는 벽에 닿을 때마다 충돌 행동을 우선순위 순서로 모두 실행한다.
            // 정반사가 먼저 실행돼도 같은 벽에서 난반사가 방향을 덮어쓰므로, 난반사가 있으면 조준선은 첫 벽에서 끝난다.
            if (hasDiffuse)
            {
                return 0;
            }

            return defaultCount + StandardReflectBehaviorSO.ReflectCountForLevel(standardLevel);
        }

        // 조준 중 프레임마다 불리므로 람다 대신 반복문으로 찾아 할당을 만들지 않는다.
        private static void ReadReflectBehaviors(
            List<ActiveBehavior> behaviors,
            out int standardLevel,
            out bool hasDiffuse)
        {
            standardLevel = 0;
            hasDiffuse = false;

            for (int i = 0; i < behaviors.Count; i++)
            {
                ProjectileBehaviorSO behaviorSO = behaviors[i].BehaviorSO;

                if (behaviorSO is StandardReflectBehaviorSO)
                {
                    standardLevel = behaviors[i].Level;
                }
                else if (behaviorSO is RandomReflectBehaviorSO)
                {
                    hasDiffuse = true;
                }
            }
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
    }
}
