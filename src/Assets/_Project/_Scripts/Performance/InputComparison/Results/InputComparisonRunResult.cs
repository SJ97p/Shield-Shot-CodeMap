using System.Collections.Generic;

namespace Shield_Shot.Performance.InputComparison
{
    /// <summary>측정 실행 한 번의 마커별 결과와 시간 합계를 보관한다.</summary>
    public sealed class InputComparisonRunResult
    {
        public BenchmarkInputVersion Version { get; }
        public IReadOnlyList<ProfilerMetricSummary> Metrics { get; }
        public double MarkerTotalMilliseconds { get; }

        public InputComparisonRunResult(
            BenchmarkInputVersion version,
            IReadOnlyList<ProfilerMetricSummary> metrics)
        {
            Version = version;
            Metrics = metrics;

            double markerTotalMilliseconds = 0d;

            for (int index = 0; index < metrics.Count; index++)
            {
                markerTotalMilliseconds +=
                    metrics[index].TotalMilliseconds;
            }

            MarkerTotalMilliseconds = markerTotalMilliseconds;
        }
    }
}
