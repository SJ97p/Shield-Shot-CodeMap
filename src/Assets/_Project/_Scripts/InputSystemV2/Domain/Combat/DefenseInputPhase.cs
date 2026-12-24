namespace Shield_Shot.InputSystemV2.Combat.Domain
{
    /// <summary>방어 입력의 시작, 방향 변화, 해제, 취소 단계를 구분한다.</summary>
    public enum DefenseInputPhase
    {
        Unknown = 0,
        Began = 1,
        DirectionChanged = 2,
        Released = 3,
        Canceled = 4
    }
}
