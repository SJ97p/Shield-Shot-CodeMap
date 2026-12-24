using Shield_Shot.InputSystemV2.Combat.Domain;

namespace Shield_Shot.InputSystemV2.Combat.Application
{
    /// <summary>해석된 공격 입력을 받는 쪽의 약속이다.</summary>
    public interface IAttackInputSink
    {
        /// <summary>해석된 공격 입력 하나를 받아 처리한다.</summary>
        void Receive(
            in AttackInputSample sample);
    }
}
