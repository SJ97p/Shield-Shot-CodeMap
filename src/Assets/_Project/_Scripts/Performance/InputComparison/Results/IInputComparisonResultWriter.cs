namespace Shield_Shot.Performance.InputComparison
{
    /// <summary>입력 비교 결과 문서를 저장하는 규약을 정한다.</summary>
    public interface IInputComparisonResultWriter
    {
        /// <summary>결과 문서를 저장하고 저장 위치 문자열을 돌려준다.</summary>
        string Write(InputComparisonResultDocument document);
    }
}
