using System;
using Shield_Shot.InputSystemV2.Gestures.Domain;

namespace Shield_Shot.InputSystemV2.Gestures.Application
{
    /// <summary>제스처를 관찰자에게 먼저 보여 준 뒤 다음 수신자에게 넘긴다.</summary>
    public sealed class ObservedPointerGestureSink
        : IPointerGestureSink
    {
        private readonly IPointerGestureSink observer;
        private readonly IPointerGestureSink next;

        public ObservedPointerGestureSink(
            IPointerGestureSink observer,
            IPointerGestureSink next)
        {
            this.observer = observer
                ?? throw new ArgumentNullException(
                    nameof(observer));

            this.next = next
                ?? throw new ArgumentNullException(
                    nameof(next));
        }

        /// <summary>제스처를 관찰자, 다음 수신자 순서로 전달한다.</summary>
        public void Receive(
            in PointerGestureSample gesture)
        {
            observer.Receive(in gesture);
            next.Receive(in gesture);
        }
    }
}
