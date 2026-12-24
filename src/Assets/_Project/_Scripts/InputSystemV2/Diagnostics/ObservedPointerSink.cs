using System;
using Shield_Shot.InputSystemV2.Domain;

namespace Shield_Shot.InputSystemV2.Application
{
    /// <summary>포인터 샘플을 관찰자에게 먼저 보여 준 뒤 다음 수신자에게 넘긴다.</summary>
    public sealed class ObservedPointerSink
        : IPointerSampleSink
    {
        private readonly IPointerSampleSink observer;
        private readonly IPointerSampleSink next;

        public ObservedPointerSink(
            IPointerSampleSink observer,
            IPointerSampleSink next)
        {
            this.observer = observer
                ?? throw new ArgumentNullException(
                    nameof(observer));

            this.next = next
                ?? throw new ArgumentNullException(
                    nameof(next));
        }

        /// <summary>샘플을 관찰자, 다음 수신자 순서로 전달한다.</summary>
        public void Receive(in PointerSample sample)
        {
            observer.Receive(in sample);
            next.Receive(in sample);
        }
    }
}
