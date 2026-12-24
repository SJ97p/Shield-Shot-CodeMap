using System;
using Shield_Shot.InputSystemV2.Combat.Domain;

namespace Shield_Shot.InputSystemV2.Combat.Application
{
    /// <summary>공격 입력을 관찰자에게 먼저 보여 준 뒤 다음 수신자에게 넘긴다.</summary>
    public sealed class ObservedAttackInputSink
        : IAttackInputSink
    {
        private readonly IAttackInputSink observer;
        private readonly IAttackInputSink next;

        public ObservedAttackInputSink(
            IAttackInputSink observer,
            IAttackInputSink next)
        {
            this.observer = observer
                ?? throw new ArgumentNullException(
                    nameof(observer));

            this.next = next
                ?? throw new ArgumentNullException(
                    nameof(next));
        }

        /// <summary>공격 입력을 관찰자, 다음 수신자 순서로 전달한다.</summary>
        public void Receive(
            in AttackInputSample sample)
        {
            observer.Receive(in sample);
            next.Receive(in sample);
        }
    }
}
