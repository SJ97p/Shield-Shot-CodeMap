using System;
using System.Collections.Generic;
using Shield_Shot.InputSystemV2.Domain;

namespace Shield_Shot.InputSystemV2.Application
{
    /// <summary>시작이 차단된 포인터의 입력을 손을 뗄 때까지 막는다.</summary>
    public sealed class PointerStartBlockFilter
        : IPointerFilter
    {
        private readonly IPointerStartBlockPolicy blockPolicy;

        private readonly Dictionary<PointerKey, bool>
            blockedStates;

        public PointerStartBlockFilter(
            IPointerStartBlockPolicy blockPolicy,
            int initialPointerCapacity = 4)
        {
            this.blockPolicy = blockPolicy
                ?? throw new ArgumentNullException(
                    nameof(blockPolicy));

            if (initialPointerCapacity <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(initialPointerCapacity));
            }

            blockedStates =
                new Dictionary<PointerKey, bool>(
                    initialPointerCapacity);
        }

        /// <summary>시작 때 차단 여부를 정해 뗄 때까지 적용하며, 시작을 못 본 포인터는 거부한다.</summary>
        public bool Accept(in PointerSample sample)
        {
            PointerKey key =
                PointerKey.From(in sample);

            if (sample.Phase == PointerPhase.Began)
            {
                bool isBlocked =
                    blockPolicy.ShouldBlock(in sample);

                blockedStates[key] = isBlocked;

                return !isBlocked;
            }

            if (!blockedStates.TryGetValue(
                    key,
                    out bool isPointerBlocked))
            {
                // Began을 받지 못한 포인터는 안전하게 거부한다.
                return false;
            }

            if (sample.Phase == PointerPhase.Ended ||
                sample.Phase == PointerPhase.Canceled)
            {
                blockedStates.Remove(key);
            }

            return !isPointerBlocked;
        }

        /// <summary>포인터별 차단 상태를 지워, 누르고 있던 입력은 이후 거부되게 한다.</summary>
        public void Reset()
        {
            blockedStates.Clear();
        }
    }
}
