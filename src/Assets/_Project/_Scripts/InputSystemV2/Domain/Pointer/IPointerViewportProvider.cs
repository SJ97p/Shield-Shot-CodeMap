using UnityEngine;

namespace Shield_Shot.InputSystemV2.Application
{
    /// <summary>입력 좌표의 기준이 되는 현재 화면 영역을 제공하는 약속을 정한다.</summary>
    public interface IPointerViewportProvider
    {
        /// <summary>좌표가 유한하고 크기가 양수인 현재 화면 영역이다. 이 보장은 제공자가 지고, 쓰는 쪽은 다시 검사하지 않는다.</summary>
        Rect CurrentViewport { get; }
    }
}
