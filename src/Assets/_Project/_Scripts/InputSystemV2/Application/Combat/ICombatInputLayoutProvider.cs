using Shield_Shot.InputSystemV2.Combat.Domain;

namespace Shield_Shot.InputSystemV2.Combat.Application
{
    /// <summary>현재 전투 입력 화면 분할 설정을 제공하는 약속이다.</summary>
    public interface ICombatInputLayoutProvider
    {
        CombatInputLayout CurrentLayout { get; }
    }
}
