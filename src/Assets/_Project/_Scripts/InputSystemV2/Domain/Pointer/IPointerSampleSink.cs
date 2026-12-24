using Shield_Shot.InputSystemV2.Domain;

namespace Shield_Shot.InputSystemV2.Application
{
    /// <summary>포인터 샘플을 받는 수신처의 약속을 정한다.</summary>
    public interface IPointerSampleSink
    {
        /// <summary>포인터 샘플 하나를 받아 처리한다.</summary>
        void Receive(in PointerSample sample);
    }
}
