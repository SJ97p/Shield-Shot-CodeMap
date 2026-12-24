using Shield_Shot.InputSystemV2.Combat.Domain;

namespace Shield_Shot.InputSystemV2.Combat.Application
{
    /// <summary>현재 적용할 공격 차지 설정을 제공하는 약속이다.</summary>
    public interface IAttackChargeSettingsProvider
    {
        AttackChargeSettings CurrentSettings { get; }
    }
}
