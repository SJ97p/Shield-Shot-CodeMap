using System;
using Shield_Shot.InputSystemV2.Domain;

namespace Shield_Shot.InputSystemV2.Application
{
    /// <summary>포인터 샘플을 관찰자에게도 보여 주며 다음 프레임 수신자에게 넘긴다.</summary>
    public sealed class ObservedPointerFrameSink
        : IPointerFrameSink
    {
        private readonly IPointerSampleSink observer;
        private readonly IPointerFrameSink next;

        public ObservedPointerFrameSink(
            IPointerSampleSink observer,
            IPointerFrameSink next)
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

        /// <summary>프레임 종료를 관찰자 없이 다음 수신자에게만 알린다.</summary>
        public void CompleteFrame()
        {
            next.CompleteFrame();
        }
    }
}
