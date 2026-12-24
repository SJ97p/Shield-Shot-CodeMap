using System;
using System.Collections.Generic;
using Shield_Shot.InputSystemV2.Domain;

namespace Shield_Shot.InputSystemV2.Application
{
    /// <summary>한 프레임의 이동 샘플을 포인터별 마지막 하나로 합쳐 전달한다.</summary>
    public sealed class PointerMoveCoalescingSink
        : IPointerFrameSink
    {
        private readonly IPointerSampleSink next;

        private readonly Dictionary<PointerKey, PointerSample>
            pendingMovements;

        public PointerMoveCoalescingSink(
            IPointerSampleSink next,
            int initialPointerCapacity = 4)
        {
            this.next = next
                ?? throw new ArgumentNullException(nameof(next));

            if (initialPointerCapacity <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(initialPointerCapacity));
            }

            pendingMovements =
                new Dictionary<PointerKey, PointerSample>(
                    initialPointerCapacity);
        }

        /// <summary>이동 샘플은 보류하고, 그 밖의 샘플은 같은 포인터의 보류분을 먼저 보낸 뒤 전달한다.</summary>
        public void Receive(in PointerSample sample)
        {
            PointerKey key =
                PointerKey.From(in sample);

            if (sample.Phase == PointerPhase.Moved)
            {
                pendingMovements[key] = sample;
                return;
            }

            FlushMovement(key);
            next.Receive(in sample);
        }

        /// <summary>보류한 포인터별 마지막 이동 샘플을 모두 보내고 비운다.</summary>
        public void CompleteFrame()
        {
            foreach (KeyValuePair<PointerKey, PointerSample> entry
                     in pendingMovements)
            {
                PointerSample sample = entry.Value;
                next.Receive(in sample);
            }

            pendingMovements.Clear();
        }

        /// <summary>보류한 이동 샘플을 전달하지 않고 버린다.</summary>
        public void Reset()
        {
            pendingMovements.Clear();
        }

        private void FlushMovement(PointerKey key)
        {
            if (!pendingMovements.TryGetValue(
                    key,
                    out PointerSample pendingSample))
            {
                return;
            }

            pendingMovements.Remove(key);
            next.Receive(in pendingSample);
        }
    }
}
