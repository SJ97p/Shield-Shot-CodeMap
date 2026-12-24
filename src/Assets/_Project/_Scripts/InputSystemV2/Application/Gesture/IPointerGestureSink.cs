using Shield_Shot.InputSystemV2.Gestures.Domain;

namespace Shield_Shot.InputSystemV2.Gestures.Application
{
    /// <summary>포인터 제스처를 받는 쪽의 약속이다.</summary>
    public interface IPointerGestureSink
    {
        /// <summary>포인터 제스처 하나를 받아 처리한다.</summary>
        void Receive(
            in PointerGestureSample gesture);
    }
}
