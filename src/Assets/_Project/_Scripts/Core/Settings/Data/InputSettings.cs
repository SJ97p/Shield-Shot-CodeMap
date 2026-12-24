using UnityEngine;

namespace Shield_Shot.InputSystem.Data
{
    /// <summary>화면 분할 방향, 비율, 반전 여부의 입력 설정값을 담는다.</summary>
    [System.Serializable]
    public class InputSettings
    {
        /// <summary>저장하고 쓸 수 있는 분할 비율의 최솟값이다.</summary>
        public const float MinSplitRatio = 0.01f;

        /// <summary>저장하고 쓸 수 있는 분할 비율의 최댓값이다.</summary>
        public const float MaxSplitRatio = 0.99f;

        /// <summary>값이 없거나 잘못됐을 때 쓰는 분할 비율이다.</summary>
        public const float DefaultSplitRatio = 0.5f;

        /// <summary>설정 화면에서 고를 수 있는 비율의 최솟값이다.</summary>
        public const float MinSelectableSplitRatio = 0.3f;

        /// <summary>설정 화면에서 고를 수 있는 비율의 최댓값이다.</summary>
        public const float MaxSelectableSplitRatio = 0.7f;

        public SplitMode splitMode =
            SplitMode.TopBottom;

        [Range(MinSplitRatio, MaxSplitRatio)]
        public float splitRatio = DefaultSplitRatio;

        public bool isInverted = false;

        /// <summary>분할 비율을 쓸 수 있는 범위로 맞추며, 숫자가 아니면 기본 비율을 준다.</summary>
        public static float SanitizeSplitRatio(float ratio)
        {
            if (float.IsNaN(ratio) || float.IsInfinity(ratio))
            {
                return DefaultSplitRatio;
            }

            return Mathf.Clamp(ratio, MinSplitRatio, MaxSplitRatio);
        }

        /// <summary>비율을 설정 화면에서 고를 수 있는 범위로 맞춘다.</summary>
        public static float ClampSelectableSplitRatio(float ratio)
        {
            return Mathf.Clamp(ratio, MinSelectableSplitRatio, MaxSelectableSplitRatio);
        }
    }
}
