namespace Shield_Shot.InputSystemV2.Combat.Domain
{
    /// <summary>공격 입력의 시작, 조준 변화, 충전 변화, 발사, 취소 단계를 구분한다.</summary>
    public enum AttackInputPhase
    {
        Unknown = 0,
        Began = 1,
        AimChanged = 2,
        ChargeChanged = 3,
        Released = 4,
        Canceled = 5
    }
}
