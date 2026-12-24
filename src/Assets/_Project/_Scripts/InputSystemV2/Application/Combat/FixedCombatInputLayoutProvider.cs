using Shield_Shot.InputSystemV2.Combat.Domain;

namespace Shield_Shot.InputSystemV2.Combat.Application
{
    /// <summary>생성할 때 받은 전투 입력 화면 분할 설정을 고정해서 제공한다.</summary>
    public sealed class FixedCombatInputLayoutProvider
        : ICombatInputLayoutProvider
    {
        public CombatInputLayout CurrentLayout { get; }

        public FixedCombatInputLayoutProvider(
            in CombatInputLayout layout)
        {
            CurrentLayout = layout;
        }
    }
}
