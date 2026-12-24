using System;
using Shield_Shot.Core.Geometry;
using Shield_Shot.InputSystem;
using Shield_Shot.InputSystem.Data;
using Shield_Shot.InputSystemV2.Application;
using Shield_Shot.InputSystemV2.Combat.Domain;
using Shield_Shot.InputSystemV2.Domain;
using UnityEngine;

namespace Shield_Shot.InputSystemV2.Combat.Application
{
    /// <summary>화면 분할 설정과 시작 위치로 공격과 방어 입력을 나눈다.</summary>
    public sealed class SplitCombatInputChannelResolver
        : ICombatInputChannelResolver
    {
        private readonly ICombatInputLayoutProvider
            layoutProvider;

        private readonly IPointerViewportProvider
            viewportProvider;

        public SplitCombatInputChannelResolver(
            ICombatInputLayoutProvider layoutProvider,
            IPointerViewportProvider viewportProvider)
        {
            this.layoutProvider = layoutProvider
                ?? throw new ArgumentNullException(
                    nameof(layoutProvider));

            this.viewportProvider = viewportProvider
                ?? throw new ArgumentNullException(
                    nameof(viewportProvider));
        }

        /// <summary>분할선 왼쪽이나 아래는 방어, 반대쪽은 공격을 돌려주며 반전 설정이면 서로 바꾼다.</summary>
        public CombatInputChannel Resolve(
            in PointerSample beganSample)
        {
            if (beganSample.Phase != PointerPhase.Began)
            {
                throw new ArgumentException(
                    "Combat channel can only be resolved from a Began sample.",
                    nameof(beganSample));
            }

            CombatInputLayout layout =
                layoutProvider.CurrentLayout;

            Rect viewport =
                viewportProvider.CurrentViewport;

            InputZone zone =
                CombatInputRegions.ZoneAt(
                    viewport,
                    ToAxis(layout.SplitDirection),
                    layout.SplitRatio,
                    layout.IsInverted,
                    beganSample.ScreenPosition);

            return zone == InputZone.Defend
                ? CombatInputChannel.Defense
                : CombatInputChannel.Attack;
        }

        private static RectSplitAxis ToAxis(
            CombatSplitDirection splitDirection)
        {
            switch (splitDirection)
            {
                case CombatSplitDirection.LeftRight:
                    return RectSplitAxis.X;

                case CombatSplitDirection.BottomTop:
                    return RectSplitAxis.Y;

                default:
                    throw new InvalidOperationException(
                        "Unsupported combat split direction.");
            }
        }
    }
}
