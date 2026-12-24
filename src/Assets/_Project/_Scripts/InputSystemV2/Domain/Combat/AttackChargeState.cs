namespace Shield_Shot.InputSystemV2.Combat.Domain
{
    /// <summary>공격이 조준, 충전 중, 완충 중 어느 상태인지 나타낸다.</summary>
    public enum AttackChargeState
    {
        Unknown = 0,
        Aiming = 1,
        Charging = 2,
        FullyCharged = 3
    }
}
