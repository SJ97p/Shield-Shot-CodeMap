using Shield_Shot.InputSystemV2.Combat.Domain;

namespace Shield_Shot.InputSystemV2.Combat.Application
{
    /// <summary>실행 중에 바꿀 수 있는 전투 입력 화면 분할 설정을 보관한다.</summary>
    public sealed class RuntimeCombatInputLayoutProvider
        : ICombatInputLayoutProvider
    {
        private CombatInputLayout currentLayout;

        public CombatInputLayout CurrentLayout =>
            currentLayout;

        public RuntimeCombatInputLayoutProvider(
            in CombatInputLayout initialLayout)
        {
            currentLayout =
                CopyValidated(in initialLayout);
        }

        /// <summary>분할 설정의 유효성을 다시 검사해 현재 설정을 교체하고, 잘못된 값이면 예외를 던진다.</summary>
        public void Apply(
            in CombatInputLayout layout)
        {
            currentLayout =
                CopyValidated(in layout);
        }

        private static CombatInputLayout CopyValidated(
            in CombatInputLayout source)
        {
            /*
             * default(CombatInputLayout)처럼 유효하지 않은 값이
             * 들어오는 것을 막기 위해 생성자를 다시 통과시킨다.
             */
            return new CombatInputLayout(
                source.SplitDirection,
                source.SplitRatio,
                source.IsInverted);
        }
    }
}
