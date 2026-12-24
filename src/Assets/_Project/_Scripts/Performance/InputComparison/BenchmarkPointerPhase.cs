namespace Shield_Shot.Performance.InputComparison
{
    /// <summary>벤치마크용 포인터 샘플의 터치 단계를 구분한다.</summary>
    public enum BenchmarkPointerPhase
    {
        Began = 0,
        Moved = 1,
        Stationary = 2,
        Ended = 3,
        Canceled = 4
    }
}
