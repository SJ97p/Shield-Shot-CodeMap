using System.Collections.Generic;
using Unity.Profiling;

namespace Shield_Shot.Performance.InputComparison
{
    /// <summary>프로파일러 마커 하나의 호출 수와 프레임별 시간 통계를 보관한다.</summary>
    public sealed class ProfilerMetricSummary
    {
        private const double NanosecondsToMilliseconds = 0.000001d;

        public string MarkerName { get; }
        /// <summary>이 이름의 마커가 프로파일러에 등록되어 기록기가 붙었는지 알려 준다. false면 나머지 값은 측정이 아니다.</summary>
        public bool IsValid { get; }
        public int ActiveFrameCount { get; }
        public long TotalCallCount { get; }
        public double TotalMilliseconds { get; }
        public double AverageMilliseconds { get; }
        public double MedianMilliseconds { get; }
        public double MaximumMilliseconds { get; }

        private ProfilerMetricSummary(
            string markerName,
            bool isValid,
            int activeFrameCount,
            long totalCallCount,
            double totalMilliseconds,
            double averageMilliseconds,
            double medianMilliseconds,
            double maximumMilliseconds)
        {
            MarkerName = markerName;
            IsValid = isValid;
            ActiveFrameCount = activeFrameCount;
            TotalCallCount = totalCallCount;
            TotalMilliseconds = totalMilliseconds;
            AverageMilliseconds = averageMilliseconds;
            MedianMilliseconds = medianMilliseconds;
            MaximumMilliseconds = maximumMilliseconds;
        }

        /// <summary>호출이 있었던 프레임만 골라 마커의 합계, 평균, 중앙값, 최댓값을 구하며, 기록기가 마커에 붙지 못했으면 유효하지 않은 요약을 준다.</summary>
        public static ProfilerMetricSummary Create(
            string markerName,
            ProfilerRecorder recorder)
        {
            if (!recorder.Valid)
            {
                return new ProfilerMetricSummary(
                    markerName,
                    false,
                    0,
                    0,
                    0d,
                    0d,
                    0d,
                    0d);
            }

            var samples =
                new List<ProfilerRecorderSample>(recorder.Capacity);
            recorder.CopyTo(samples);

            var frameMilliseconds =
                new List<double>(samples.Count);
            long totalCallCount = 0;
            double totalMilliseconds = 0d;
            double maximumMilliseconds = 0d;

            foreach (ProfilerRecorderSample sample in samples)
            {
                if (sample.Count <= 0)
                {
                    continue;
                }

                double milliseconds =
                    sample.Value * NanosecondsToMilliseconds;

                frameMilliseconds.Add(milliseconds);
                totalCallCount += sample.Count;
                totalMilliseconds += milliseconds;
                maximumMilliseconds =
                    System.Math.Max(maximumMilliseconds, milliseconds);
            }

            frameMilliseconds.Sort();
            int activeFrameCount = frameMilliseconds.Count;
            double averageMilliseconds =
                activeFrameCount == 0
                    ? 0d
                    : totalMilliseconds / activeFrameCount;

            return new ProfilerMetricSummary(
                markerName,
                true,
                activeFrameCount,
                totalCallCount,
                totalMilliseconds,
                averageMilliseconds,
                CalculateMedian(frameMilliseconds),
                maximumMilliseconds);
        }

        private static double CalculateMedian(
            IReadOnlyList<double> sortedValues)
        {
            int count = sortedValues.Count;

            if (count == 0)
            {
                return 0d;
            }

            int middle = count / 2;

            return (count & 1) == 1
                ? sortedValues[middle]
                : (sortedValues[middle - 1] + sortedValues[middle])
                    * 0.5d;
        }
    }
}
