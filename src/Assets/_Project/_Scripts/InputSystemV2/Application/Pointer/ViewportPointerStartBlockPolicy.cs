using System;
using Shield_Shot.InputSystemV2.Domain;
using UnityEngine;

namespace Shield_Shot.InputSystemV2.Application
{
    /// <summary>입력 화면 영역 밖에서 시작한 포인터를 차단 대상으로 판정한다.</summary>
    public sealed class ViewportPointerStartBlockPolicy
        : IPointerStartBlockPolicy
    {
        private readonly IPointerViewportProvider
            viewportProvider;

        public ViewportPointerStartBlockPolicy(
            IPointerViewportProvider viewportProvider)
        {
            this.viewportProvider = viewportProvider
                ?? throw new ArgumentNullException(
                    nameof(viewportProvider));
        }

        /// <summary>시작 위치가 화면 영역 밖이거나 영역 크기가 잘못되면 true를 돌려준다.</summary>
        public bool ShouldBlock(
            in PointerSample beganSample)
        {
            Rect viewport =
                viewportProvider.CurrentViewport;

            if (viewport.width <= 0f ||
                viewport.height <= 0f)
            {
                return true;
            }

            return !viewport.Contains(
                beganSample.ScreenPosition);
        }
    }
}