using UnityEngine;

namespace Shield_Shot.InputSystemV2.Combat.Domain
{
    /// <summary>조준이 인정된 시각과 현재 시각, 충전 수치로 충전 상태와 비율을 계산한다.</summary>
    public static class AttackChargeCalculator
    {
        /// <summary>조준이 인정되지 않았거나 시작 지연이 지나지 않았으면 조준 상태와 0을, 그 뒤에는 경과 시간에 비례한 비율과 충전 상태를 준다.</summary>
        public static AttackChargeState Evaluate(
            bool isAimEligible,
            double aimEligibleTimestamp,
            double timestamp,
            double chargeStartDelay,
            double fullChargeDuration,
            out float chargeRatio)
        {
            chargeRatio = 0f;

            if (!isAimEligible)
            {
                return AttackChargeState.Aiming;
            }

            double chargeStartTimestamp =
                aimEligibleTimestamp +
                chargeStartDelay;

            if (timestamp < chargeStartTimestamp)
            {
                return AttackChargeState.Aiming;
            }

            double chargeElapsed =
                timestamp -
                chargeStartTimestamp;

            chargeRatio =
                Mathf.Clamp01(
                    (float)(
                        chargeElapsed /
                        fullChargeDuration));

            return chargeRatio >= 1f
                ? AttackChargeState.FullyCharged
                : AttackChargeState.Charging;
        }
    }
}
