using System;
using System.Collections.Generic;
using Shield_Shot.InputSystemV2.Application;
using Shield_Shot.InputSystemV2.Combat.Domain;
using Shield_Shot.InputSystemV2.Domain;

namespace Shield_Shot.InputSystemV2.Combat.Application
{
    /// <summary>누르기 시작한 위치로 정한 공격 또는 방어 쪽에 포인터 샘플을 끝까지 전달한다.</summary>
    public sealed class CombatPointerRouter
        : IPointerSampleSink
    {
        private readonly ICombatInputChannelResolver
            channelResolver;

        private readonly IPointerSampleSink attackSink;
        private readonly IPointerSampleSink defenseSink;

        private readonly Dictionary<PointerKey, CombatInputChannel>
            activeChannels;

        public CombatPointerRouter(
            ICombatInputChannelResolver channelResolver,
            IPointerSampleSink attackSink,
            IPointerSampleSink defenseSink,
            int initialPointerCapacity = 4)
        {
            this.channelResolver = channelResolver
                ?? throw new ArgumentNullException(
                    nameof(channelResolver));

            this.attackSink = attackSink
                ?? throw new ArgumentNullException(
                    nameof(attackSink));

            this.defenseSink = defenseSink
                ?? throw new ArgumentNullException(
                    nameof(defenseSink));

            if (initialPointerCapacity <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(initialPointerCapacity));
            }

            activeChannels =
                new Dictionary<PointerKey, CombatInputChannel>(
                    initialPointerCapacity);
        }

        /// <summary>시작 때 공격과 방어를 정해 기억하고, 이후 샘플도 같은 쪽에 보내며 시작을 못 본 포인터는 무시한다.</summary>
        public void Receive(in PointerSample sample)
        {
            PointerKey key =
                PointerKey.From(in sample);

            if (sample.Phase == PointerPhase.Began)
            {
                CombatInputChannel channel =
                    channelResolver.Resolve(in sample);

                if (channel == CombatInputChannel.Unknown)
                {
                    return;
                }

                activeChannels[key] = channel;
                Route(channel, in sample);
                return;
            }

            if (!activeChannels.TryGetValue(
                    key,
                    out CombatInputChannel activeChannel))
            {
                return;
            }

            Route(activeChannel, in sample);

            if (sample.Phase == PointerPhase.Ended ||
                sample.Phase == PointerPhase.Canceled)
            {
                activeChannels.Remove(key);
            }
        }

        /// <summary>포인터별로 기억한 공격과 방어 배정을 모두 지운다.</summary>
        public void Reset()
        {
            activeChannels.Clear();
        }

        private void Route(
            CombatInputChannel channel,
            in PointerSample sample)
        {
            switch (channel)
            {
                case CombatInputChannel.Attack:
                    attackSink.Receive(in sample);
                    break;

                case CombatInputChannel.Defense:
                    defenseSink.Receive(in sample);
                    break;
            }
        }
    }
}
