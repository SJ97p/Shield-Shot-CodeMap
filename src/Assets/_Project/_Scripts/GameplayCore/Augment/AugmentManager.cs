using System.Collections.Generic;
using Shield_Shot.Core.Sampling;
using Shield_Shot.GameplayCore.Weapon.Core;
using Shield_Shot.GameplayCore.Weapon.Projectile;
using Shield_Shot.InputSystem.Data;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Augment
{
    /// <summary>증강 후보를 뽑고 로컬 플레이어의 증강 레벨을 올리고 조회한다.</summary>
    public class AugmentManager : Singleton<AugmentManager>
    {
        [Header("Augment Database")]
        [SerializeField] private AugmentDatabaseSO database;

        [Header("Popup Settings")]
        [SerializeField] private int selectCardCount = 2;

        // 뽑기에 넘기는 난수원이다. 한 번 만들어 두고 다시 쓴다.
        private static readonly System.Func<int, int> NextRandomIndex = upperBound => Random.Range(0, upperBound);

        /// <summary>최대 레벨이 아니고 지금 쓸 수 있는 무기에 효과가 있는 증강을 겹치지 않게 뽑고 모자란 칸은 null로 채우며, 후보가 없으면 null을 준다.</summary>
        public List<ProjectileBehaviorSO> RollAugments()
        {
            if (database == null || database.AllBehaviors == null)
            {
                Debug.LogError("[AugmentManager] Database or behavior list is empty.");
                return null;
            }

            bool hasPlayerStatus = LocalPlayerStatusContext.TryGet(out PlayerStatus playerStatus);
            if (!hasPlayerStatus)
            {
                Debug.LogWarning("[AugmentManager] Local PlayerStatus를 아직 찾지 못했습니다. 모든 특성을 0레벨로 간주하고 카드를 뽑습니다.");
            }

            List<ProjectileBehaviorSO> availablePool = new List<ProjectileBehaviorSO>();

            foreach (var behavior in database.AllBehaviors)
            {
                if (behavior == null || string.IsNullOrEmpty(behavior.BehaviorID)) continue;

                int currentLevel = hasPlayerStatus ? playerStatus.GetBehaviorLevel(behavior) : 0;
                if (currentLevel < behavior.MaxLevel)
                {
                    availablePool.Add(behavior);
                }
            }

            // 로컬 플레이어를 못 찾으면 쓸 수 있는 무기를 알 수 없으므로 무기로 거르지 않는다.
            if (hasPlayerStatus)
            {
                availablePool = AugmentWeaponFilter.KeepEffective(availablePool, CollectUsableWeaponTypes(playerStatus));
            }

            if (availablePool.Count == 0)
            {
                Debug.Log("[AugmentManager] 뽑을 수 있는 특성이 없습니다 (전부 마스터 레벨이거나 지금 쓸 수 있는 무기에 효과가 없음).");
                return null;
            }

            List<ProjectileBehaviorSO> result = new List<ProjectileBehaviorSO>();
            RandomPick.PickDistinct(availablePool, selectCardCount, NextRandomIndex, result);

            // 후보가 카드 수보다 적으면 남는 칸은 빈 카드로 채운다.
            while (result.Count < selectCardCount)
            {
                result.Add(null);
            }

            return result;
        }

        // 싱글과 대전 모두 교체할 무기까지 플레이어 아래에 미리 만들고 들지 않은 무기는 꺼 둔다.
        // 그래서 꺼진 것까지 찾으면 지금 쓸 수 있는 무기 전부이고, 아직 만들기 전이면 비어 있다.
        private static List<WeaponType> CollectUsableWeaponTypes(PlayerStatus playerStatus)
        {
            List<WeaponType> weaponTypes = new List<WeaponType>();

            foreach (WeaponBase weapon in playerStatus.GetComponentsInChildren<WeaponBase>(true))
            {
                weaponTypes.Add(weapon.Type);
            }

            return weaponTypes;
        }

        /// <summary>ID에 해당하는 증강을 로컬 플레이어에게 추가하거나 한 단계 올리며, 최대 레벨이면 무시한다.</summary>
        public void UpgradeAugment(string behaviorID)
        {
            if (string.IsNullOrEmpty(behaviorID)) return;

            ProjectileBehaviorSO targetSO = FindBehaviorSOInDatabase(behaviorID);
            if (targetSO == null)
            {
                Debug.LogError($"[AugmentManager] Could not find behavior SO for ID [{behaviorID}].");
                return;
            }

            if (!LocalPlayerStatusContext.TryGet(out PlayerStatus playerStatus))
            {
                Debug.LogError("[AugmentManager] Local PlayerStatus is missing.");
                return;
            }

            int currentLevel = playerStatus.GetBehaviorLevel(targetSO);
            if (currentLevel >= targetSO.MaxLevel)
            {
                Debug.LogWarning($"[AugmentManager] {behaviorID} is already at max level ({targetSO.MaxLevel}).");
                return;
            }

            playerStatus.AddOrUpgradeBehavior(targetSO);

            Debug.Log($"[AugmentManager] {behaviorID} upgraded. New level: {playerStatus.GetBehaviorLevel(targetSO)}");
        }

        private ProjectileBehaviorSO FindBehaviorSOInDatabase(string behaviorID)
        {
            if (database == null || database.AllBehaviors == null) return null;

            foreach (var behavior in database.AllBehaviors)
            {
                if (behavior != null && behavior.BehaviorID == behaviorID)
                {
                    return behavior;
                }
            }

            return null;
        }

        /// <summary>로컬 플레이어의 해당 증강 레벨을 주며, 찾을 수 없으면 0을 준다.</summary>
        public int GetCurrentLevel(string behaviorID)
        {
            ProjectileBehaviorSO so = FindBehaviorSOInDatabase(behaviorID);
            if (so == null) return 0;

            if (!LocalPlayerStatusContext.TryGet(out PlayerStatus playerStatus)) return 0;
            return playerStatus.GetBehaviorLevel(so);
        }
    }
}
