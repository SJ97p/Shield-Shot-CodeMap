namespace Shield_Shot.InputSystemV2.Application
{
    /// <summary>샘플을 받고 프레임 끝을 통보받는 수신처의 약속을 정한다.</summary>
    public interface IPointerFrameSink : IPointerSampleSink
    {
        /// <summary>이번 프레임의 샘플 전달이 끝났음을 알려 보류분을 처리하게 한다.</summary>
        void CompleteFrame();
    }
}
