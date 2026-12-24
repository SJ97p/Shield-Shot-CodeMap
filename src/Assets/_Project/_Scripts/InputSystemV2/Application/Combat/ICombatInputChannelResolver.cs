using Shield_Shot.InputSystemV2.Combat.Domain;
using Shield_Shot.InputSystemV2.Domain;

namespace Shield_Shot.InputSystemV2.Combat.Application
{
    /// <summary>누르기 시작한 샘플이 공격인지 방어인지 정하는 약속이다.</summary>
    public interface ICombatInputChannelResolver
    {
        /// <summary>누르기 시작한 샘플이 공격과 방어 중 어느 쪽인지 돌려준다.</summary>
        CombatInputChannel Resolve(
            in PointerSample beganSample);
    }
}
