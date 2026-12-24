using System;
using System.Collections.Generic;
using Unity.Profiling;

namespace Shield_Shot.Performance.InputComparison
{
    /// <summary>선택한 입력 버전의 프로파일러 마커 기록기를 만들고 수집하고 해제한다.</summary>
    public sealed class InputProfilerRecorderSession : IDisposable
    {
        private readonly List<MetricRecorder> recorders = new();

        /// <summary>기존 기록기를 해제한 뒤 지정한 버전의 마커 기록을 새로 시작한다.</summary>
        public void Start(BenchmarkInputVersion version, int capacity)
        {
            Dispose();
            int safeCapacity = Math.Max(1, capacity);

            switch (version)
            {
                case BenchmarkInputVersion.V1:
                    AddRecorder("Input.V1.ProcessSamples", safeCapacity);
                    AddRecorder("Input.V1.GestureUpdate", safeCapacity);
                    break;
                case BenchmarkInputVersion.V2:
                    AddRecorder("Input.V2.ProcessSamples", safeCapacity);
                    AddRecorder("Input.V2.CompleteFrame", safeCapacity);
                    AddRecorder("Input.V2.AttackTick", safeCapacity);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(version),
                        version,
                        "Unsupported input version.");
            }
        }

        /// <summary>기록을 멈추고 마커별 요약을 돌려준 뒤 기록기를 해제하며, 마커를 찾지 못한 기록기는 유효하지 않은 요약으로 남긴다.</summary>
        public IReadOnlyList<ProfilerMetricSummary> StopAndCollect()
        {
            var summaries =
                new List<ProfilerMetricSummary>(recorders.Count);

            foreach (MetricRecorder metricRecorder in recorders)
            {
                if (metricRecorder.Recorder.Valid)
                {
                    metricRecorder.Recorder.Stop();
                }

                summaries.Add(
                    ProfilerMetricSummary.Create(
                        metricRecorder.MarkerName,
                        metricRecorder.Recorder));
            }

            Dispose();
            return summaries;
        }

        /// <summary>열려 있는 기록기를 모두 해제하며, 이후 다시 시작할 수 있다.</summary>
        public void Dispose()
        {
            foreach (MetricRecorder metricRecorder in recorders)
            {
                metricRecorder.Recorder.Dispose();
            }

            recorders.Clear();
        }

        private void AddRecorder(string markerName, int capacity)
        {
            const ProfilerRecorderOptions options =
                ProfilerRecorderOptions.StartImmediately |
                ProfilerRecorderOptions.SumAllSamplesInFrame |
                ProfilerRecorderOptions.WrapAroundWhenCapacityReached;

            ProfilerRecorder recorder =
                ProfilerRecorder.StartNew(
                    ProfilerCategory.Scripts,
                    markerName,
                    capacity,
                    options);

            recorders.Add(new MetricRecorder(markerName, recorder));
        }

        private readonly struct MetricRecorder
        {
            public string MarkerName { get; }
            public ProfilerRecorder Recorder { get; }

            public MetricRecorder(
                string markerName,
                ProfilerRecorder recorder)
            {
                MarkerName = markerName;
                Recorder = recorder;
            }
        }
    }
}
