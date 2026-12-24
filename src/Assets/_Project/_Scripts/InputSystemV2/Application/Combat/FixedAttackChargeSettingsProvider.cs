using Shield_Shot.InputSystemV2.Combat.Domain;

namespace Shield_Shot.InputSystemV2.Combat.Application
{
    /// <summary>생성할 때 받은 공격 차지 설정을 바꾸지 않고 제공한다.</summary>
    public sealed class FixedAttackChargeSettingsProvider
        : IAttackChargeSettingsProvider
    {
        public AttackChargeSettings CurrentSettings
        {
            get;
        }

        public FixedAttackChargeSettingsProvider(
            in AttackChargeSettings settings)
        {
            CurrentSettings = settings;
        }
    }
}
