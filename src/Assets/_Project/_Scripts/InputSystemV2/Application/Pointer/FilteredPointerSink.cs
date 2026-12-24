using System;
using Shield_Shot.InputSystemV2.Domain;

namespace Shield_Shot.InputSystemV2.Application
{
    /// <summary>필터를 통과한 샘플만 다음 수신자에게 넘긴다.</summary>
    public sealed class FilteredPointerSink : IPointerSampleSink
    {
        private readonly IPointerFilter filter;
        private readonly IPointerSampleSink next;

        public FilteredPointerSink(
            IPointerFilter filter,
            IPointerSampleSink next)
        {
            this.filter = filter
                ?? throw new ArgumentNullException(nameof(filter));

            this.next = next
                ?? throw new ArgumentNullException(nameof(next));
        }

        /// <summary>필터가 허용한 샘플만 다음 수신자에게 전달한다.</summary>
        public void Receive(in PointerSample sample)
        {
            if (!filter.Accept(in sample))
            {
                return;
            }

            next.Receive(in sample);
        }
    }
}
