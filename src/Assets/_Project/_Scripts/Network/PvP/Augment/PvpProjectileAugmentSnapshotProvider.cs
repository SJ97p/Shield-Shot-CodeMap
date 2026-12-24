using Shield_Shot.GameplayCore.Weapon.Projectile;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>PlayerStatus가 가진 투사체 행동을 네트워크 전송용 증강 묶음으로 옮긴다.</summary>
    [RequireComponent(typeof(PlayerStatus))]
    public sealed class PvpProjectileAugmentSnapshotProvider : MonoBehaviour
    {
        /// <summary>지정한 PlayerStatus에서 네트워크 코드가 있는 행동만 최대 8개 담는다.</summary>
        public static PvpProjectileAugmentPayload CreatePayloadFrom(PlayerStatus playerStatus)
        {
            PvpProjectileAugmentPayload payload = PvpProjectileAugmentPayload.Empty;

            if (playerStatus == null)
            {
                Debug.LogWarning("[PvpProjectileAugmentSnapshotProvider] PlayerStatus is missing.");
                return payload;
            }

            for (int i = 0; i < playerStatus.CurrentBehaviors.Count; i++)
            {
                ActiveBehavior activeBehavior = playerStatus.CurrentBehaviors[i];
                ProjectileBehaviorSO behaviorSO = activeBehavior.BehaviorSO;

                if (behaviorSO == null)
                {
                    continue;
                }

                int networkCode = behaviorSO.NetworkCode;
                int level = activeBehavior.Level;

                if (level <= 0)
                {
                    continue;
                }

                if (networkCode == 0)
                {
                    continue;
                }

                bool added = payload.TryAdd(new PvpProjectileAugmentEntry(networkCode, level));
                if (!added)
                {
                    Debug.LogWarning($"[PvpProjectileAugmentSnapshotProvider] Payload is full. Skipped behavior: {behaviorSO.BehaviorName}");
                    break;
                }
            }

            return payload;
        }
    }
}
