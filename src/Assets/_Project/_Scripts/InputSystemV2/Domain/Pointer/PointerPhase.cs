namespace Shield_Shot.InputSystemV2.Domain
{
    /// <summary>포인터의 눌림, 이동, 정지, 뗌, 취소 단계를 구분한다.</summary>
    public enum PointerPhase
    {
        Began,
        Moved,
        Stationary,
        Ended,
        Canceled
    }
}
