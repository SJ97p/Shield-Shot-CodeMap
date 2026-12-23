using Shield_Shot.InputSystemV2.Gestures.Domain;

namespace Shield_Shot.InputSystemV2.Gestures.Application
{
    /// <summary>받은 제스처를 버리는 빈 수신자를 제공한다.</summary>
    public sealed class DiscardPointerGestureSink
        : IPointerGestureSink
    {
        public static DiscardPointerGestureSink Instance
        {
            get;
        } = new DiscardPointerGestureSink();

        private DiscardPointerGestureSink()
        {
        }

        /// <summary>받은 제스처를 아무 처리 없이 버린다.</summary>
        public void Receive(
            in PointerGestureSample gesture)
        {
        }
    }
}