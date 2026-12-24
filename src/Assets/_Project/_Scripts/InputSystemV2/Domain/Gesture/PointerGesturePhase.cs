namespace Shield_Shot.InputSystemV2.Gestures.Domain
{
    /// <summary>제스처의 시작, 변화, 완료, 취소 단계를 구분한다.</summary>
    public enum PointerGesturePhase
    {
        Unknown = 0,
        Began = 1,
        Changed = 2,
        Completed = 3,
        Canceled = 4
    }
}
