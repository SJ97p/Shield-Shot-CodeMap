using UnityEngine;

namespace Shield_Shot.InputSystemV2.Application
{
    /// <summary>입력 좌표의 기준이 되는 현재 화면 영역을 제공하는 약속을 정한다.</summary>
    public interface IPointerViewportProvider
    {
        Rect CurrentViewport { get; }
    }
}