using UnityEngine;

namespace Shield_Shot.InputSystem.Data
{
    /// <summary>화면 분할 방향, 비율, 반전 여부의 입력 설정값을 담는다.</summary>
    [System.Serializable]
    public class InputSettings
    {
        public SplitMode splitMode =
            SplitMode.TopBottom;

        [Range(0.01f, 0.99f)]
        public float splitRatio = 0.5f;

        public bool isInverted = false;
    }
}