using Shield_Shot.InputSystemV2.Application;
using UnityEngine.InputSystem.LowLevel;

namespace Shield_Shot.InputSystemV2.Infrastructure
{
    /// <summary>Unity Input System의 현재 시각을 입력용 시계로 제공한다.</summary>
    public sealed class UnityInputClock
        : IInputClock
    {
        public double Now =>
            InputState.currentTime;
    }
}
