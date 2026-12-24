using UnityEngine;

namespace Shield_Shot.Performance.InputComparison
{
    /// <summary>재생되는 포인터 샘플을 받는 입력 시스템 쪽의 공통 규약을 정한다.</summary>
    public interface IBenchmarkPointerInputTarget
    {
        /// <summary>화면 크기와 시작 시각을 받아 시퀀스 입력을 받을 준비를 한다.</summary>
        void BeginSequence(
            Vector2 viewportSize,
            double startTimestamp);

        /// <summary>재생 시각이 된 포인터 샘플 한 건을 전달받는다.</summary>
        void Receive(
            in BenchmarkPointerSample sample);

        /// <summary>이번 프레임의 샘플 전달이 끝났음을 알려 모아 둔 입력을 처리하게 한다.</summary>
        void CompleteFrame();

        /// <summary>재생이 끝나거나 중단될 때 시퀀스 입력 상태를 정리한다.</summary>
        void EndSequence();
    }
}
