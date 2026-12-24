namespace Shield_Shot.InputSystemV2.Application
{
    /// <summary>모인 포인터 샘플을 수신처에 넘기는 입력원의 약속을 정한다.</summary>
    public interface IPointerSource
    {
        /// <summary>현재 입력원의 포인터 샘플을 수신처에 넘긴다.</summary>
        void Collect(IPointerSampleSink sink);
    }
}
