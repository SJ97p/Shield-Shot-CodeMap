namespace Shield_Shot.InputSystemV2.Application
{
    /// <summary>눌려 있는 포인터를 취소할 수 있는 입력원의 약속을 정한다.</summary>
    public interface ICancelablePointerSource
        : IPointerSource
    {
        /// <summary>눌려 있는 포인터들의 취소 샘플을 지정한 시각으로 수신처에 보낸다.</summary>
        void CancelActivePointers(
            IPointerSampleSink sink,
            double timestamp);
    }
}
