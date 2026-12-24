using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Shield_Shot.Performance.InputComparison
{
    /// <summary>같은 드래그 입력을 V1과 V2에 재생해 성능을 측정하는 단일 실행과 배치 비교를 진행한다.</summary>
    public sealed class InputComparisonSmokeTestBehaviour : MonoBehaviour
    {
        [Header("Control")]
        [SerializeField] private BenchmarkInputModeController modeController;
        [SerializeField] private BenchmarkPointerSequencePlayer sequencePlayer;

        [Header("Input Targets")]
        [SerializeField] private V1BenchmarkInputAdapter v1Adapter;
        [SerializeField] private V2BenchmarkInputAdapter v2Adapter;

        [Header("Viewport")]
        [SerializeField] private Vector2 viewportSize =
            new Vector2(1080f, 1920f);

        [Header("Linear Drag Scenario")]
        [SerializeField] private Vector2 startPosition =
            new Vector2(0.75f, 0.25f);
        [SerializeField] private Vector2 endPosition =
            new Vector2(0.75f, 0.75f);
        [SerializeField, Min(0.01f)] private double durationSeconds = 1d;
        [SerializeField, Min(1)] private int samplesPerSecond = 120;

        [Header("Completion")]
        [SerializeField] private bool resumeLiveInputAfterTest = true;

        [Header("Profiler Recorder")]
        [SerializeField] private bool recordProfilerMetrics = true;
        [SerializeField, Min(1)] private int recorderCapacity = 2048;

        [Header("Batch Comparison")]
        [SerializeField, Min(0)] private int batchWarmupRuns = 1;
        [SerializeField, Min(1)] private int batchMeasuredRuns = 10;
        [SerializeField, Min(0)] private int batchDelayFrames = 1;

        private readonly InputProfilerRecorderSession recorderSession = new();
        private Coroutine finalizeMeasurementCoroutine;
        private Coroutine batchComparisonCoroutine;
        private BenchmarkInputVersion activeMeasuredVersion;
        private bool batchIsRunning;
        private bool emitActiveBatchLogs;
        private bool batchAborted;

        public bool IsBatchRunning => batchIsRunning;
        public double DurationSeconds => durationSeconds;
        public int SamplesPerSecond => samplesPerSecond;
        public Vector2 ViewportSize => ResolveViewportSize();
        public int RecorderCapacity => recorderCapacity;
        public int BatchWarmupRuns => batchWarmupRuns;
        public int BatchMeasuredRuns => batchMeasuredRuns;

        public event Action<InputComparisonBatchResult>
            BatchComparisonCompleted;
        public event Action BatchComparisonAborted;

        private void OnEnable()
        {
            if (sequencePlayer != null)
            {
                sequencePlayer.SequenceCompleted += HandleSequenceCompleted;
            }
        }

        private void OnDisable()
        {
            if (sequencePlayer != null)
            {
                sequencePlayer.SequenceCompleted -= HandleSequenceCompleted;
            }

            if (finalizeMeasurementCoroutine != null)
            {
                StopCoroutine(finalizeMeasurementCoroutine);
                finalizeMeasurementCoroutine = null;
            }

            if (batchComparisonCoroutine != null)
            {
                StopCoroutine(batchComparisonCoroutine);
                batchComparisonCoroutine = null;
            }

            batchIsRunning = false;
            sequencePlayer?.Stop();
            recorderSession.Dispose();
        }

        /// <summary>플레이 중 선택한 버전만 한 번 재생해 측정 결과를 로그로 남기며, 실행 중이면 무시한다.</summary>
        [ContextMenu("Run Selected Input Smoke Test")]
        public void RunSelectedInputSmokeTest()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning(
                    "Smoke Test can only run in Play Mode.",
                    this);
                return;
            }

            if (!ValidateReferences())
            {
                return;
            }

            if (sequencePlayer.IsPlaying ||
                finalizeMeasurementCoroutine != null ||
                batchIsRunning)
            {
                Debug.LogWarning(
                    "A benchmark sequence is already playing.",
                    this);
                return;
            }

            modeController.ApplySelectedVersion();

            BenchmarkInputVersion version =
                modeController.SelectedVersion;
            IBenchmarkPointerInputTarget target =
                ResolveTarget(version);
            BenchmarkPointerSequence sequence =
                LinearDragBenchmarkSequenceFactory.Create(
                    "INPUT_LINEAR_DRAG_SMOKE",
                    0,
                    startPosition,
                    endPosition,
                    durationSeconds,
                    samplesPerSecond);

            Debug.Log(
                $"[Input Smoke Test] Started | Version: {version} | " +
                $"Samples: {sequence.Count} | " +
                $"Duration: {sequence.Duration:F3}s",
                this);

            activeMeasuredVersion = version;

            try
            {
                sequencePlayer.Play(
                    sequence,
                    target,
                    ResolveViewportSize());

                if (recordProfilerMetrics)
                {
                    recorderSession.Start(version, recorderCapacity);
                }
            }
            catch (Exception exception)
            {
                sequencePlayer.Stop();
                recorderSession.Dispose();
                Debug.LogException(exception, this);
            }
        }

        /// <summary>진행 로그를 켠 채 V1과 V2 배치 비교를 시작한다.</summary>
        [ContextMenu("Run V1 V2 Batch Comparison")]
        public void RunBatchComparison()
        {
            TryRunBatchComparison(emitProgressLogs: true);
        }

        /// <summary>조건이 맞으면 배치 비교 코루틴을 시작해 true를, 시작할 수 없으면 false를 돌려준다.</summary>
        public bool TryRunBatchComparison(bool emitProgressLogs)
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning(
                    "Batch Comparison can only run in Play Mode.",
                    this);
                return false;
            }

            if (!ValidateReferences())
            {
                return false;
            }

            if (sequencePlayer.IsPlaying ||
                finalizeMeasurementCoroutine != null ||
                batchIsRunning)
            {
                Debug.LogWarning(
                    "An input benchmark is already running.",
                    this);
                return false;
            }

            if (!recordProfilerMetrics)
            {
                Debug.LogError(
                    "Record Profiler Metrics must be enabled " +
                    "for a batch comparison.",
                    this);
                return false;
            }

            emitActiveBatchLogs = emitProgressLogs;
            batchComparisonCoroutine =
                StartCoroutine(RunBatchComparisonCoroutine());

            return true;
        }

        private IEnumerator RunBatchComparisonCoroutine()
        {
            batchIsRunning = true;
            batchAborted = false;

            BenchmarkInputVersion originalVersion =
                modeController.SelectedVersion;
            var v1Runs = new List<InputComparisonRunResult>(
                batchMeasuredRuns);
            var v2Runs = new List<InputComparisonRunResult>(
                batchMeasuredRuns);

            if (emitActiveBatchLogs)
            {
                Debug.Log(
                    $"[Input Batch Comparison] Started | " +
                    $"Warmups: {batchWarmupRuns} | " +
                    $"Measured Runs Per Version: {batchMeasuredRuns}",
                    this);
            }

            yield return RunVersionBatch(
                BenchmarkInputVersion.V1,
                v1Runs);

            if (!batchAborted)
            {
                yield return RunVersionBatch(
                    BenchmarkInputVersion.V2,
                    v2Runs);
            }

            if (batchAborted)
            {
                FinishBatch(originalVersion);
                BatchComparisonAborted?.Invoke();
                yield break;
            }

            InputComparisonBatchStatistics v1Statistics =
                InputComparisonBatchStatistics.Create(
                    BenchmarkInputVersion.V1,
                    v1Runs);
            InputComparisonBatchStatistics v2Statistics =
                InputComparisonBatchStatistics.Create(
                    BenchmarkInputVersion.V2,
                    v2Runs);

            var result = new InputComparisonBatchResult(
                v1Statistics,
                v2Statistics,
                batchWarmupRuns,
                batchMeasuredRuns);

            if (emitActiveBatchLogs)
            {
                Debug.Log(
                    InputComparisonBatchReportBuilder.Build(
                        v1Statistics,
                        v2Statistics,
                        batchWarmupRuns),
                    this);
            }

            FinishBatch(originalVersion);
            BatchComparisonCompleted?.Invoke(result);
        }

        private void FinishBatch(BenchmarkInputVersion originalVersion)
        {
            modeController.SelectVersion(originalVersion);
            ResumeLiveInput(originalVersion);

            batchIsRunning = false;
            batchComparisonCoroutine = null;
        }

        private void AbortBatch(
            BenchmarkInputVersion version,
            int runIndex,
            string reason)
        {
            batchAborted = true;
            sequencePlayer.Stop();
            recorderSession.Dispose();
            Debug.LogError(
                $"[Input Batch Comparison] Aborted | Version: {version} | " +
                $"Run: {runIndex + 1} | " +
                reason,
                this);
        }

        private static bool TryFindInvalidMarker(
            IReadOnlyList<ProfilerMetricSummary> summaries,
            out string markerName)
        {
            for (int index = 0; index < summaries.Count; index++)
            {
                if (!summaries[index].IsValid)
                {
                    markerName = summaries[index].MarkerName;
                    return true;
                }
            }

            markerName = null;
            return false;
        }

        private IEnumerator RunVersionBatch(
            BenchmarkInputVersion version,
            ICollection<InputComparisonRunResult> measuredResults)
        {
            int totalRuns = batchWarmupRuns + batchMeasuredRuns;

            for (int runIndex = 0; runIndex < totalRuns; runIndex++)
            {
                bool isWarmup = runIndex < batchWarmupRuns;
                int displayIndex =
                    isWarmup
                        ? runIndex + 1
                        : runIndex - batchWarmupRuns + 1;
                int displayTotal =
                    isWarmup
                        ? batchWarmupRuns
                        : batchMeasuredRuns;

                modeController.SelectVersion(version);

                // Allow enable/disable transitions to settle.
                yield return null;

                BenchmarkPointerSequence sequence =
                    CreateBenchmarkSequence();
                IBenchmarkPointerInputTarget target =
                    ResolveTarget(version);

                try
                {
                    sequencePlayer.Play(
                        sequence,
                        target,
                        ResolveViewportSize());
                    recorderSession.Start(version, recorderCapacity);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                    AbortBatch(
                        version,
                        runIndex,
                        "The sequence could not be started.");
                    yield break;
                }

                while (sequencePlayer.IsPlaying)
                {
                    yield return null;
                }

                // 끊긴 회차는 측정으로 세지 않고 비교 전체를 멈춘다.
                if (!sequencePlayer.LastPlaybackCompleted)
                {
                    AbortBatch(
                        version,
                        runIndex,
                        "The sequence did not play to the end.");
                    yield break;
                }

                // Commit the final frame into ProfilerRecorder.
                yield return null;

                IReadOnlyList<ProfilerMetricSummary> summaries =
                    recorderSession.StopAndCollect();

                // 마커가 등록되지 않은 측정은 0으로 남기지 않고 비교 전체를 멈춘다.
                // 준비 회차는 마커를 처음 만드는 회차일 수 있어 보지 않는다.
                if (!isWarmup &&
                    TryFindInvalidMarker(
                        summaries,
                        out string invalidMarkerName))
                {
                    AbortBatch(
                        version,
                        runIndex,
                        $"Profiler marker was not found: {invalidMarkerName}");
                    yield break;
                }

                if (!isWarmup)
                {
                    measuredResults.Add(
                        new InputComparisonRunResult(
                            version,
                            summaries));
                }

                if (emitActiveBatchLogs)
                {
                    Debug.Log(
                        $"[Input Batch Comparison] {version} | " +
                        $"{(isWarmup ? "Warmup" : "Measured")} " +
                        $"{displayIndex}/{displayTotal} completed",
                        this);
                }

                for (int delay = 0;
                     delay < batchDelayFrames;
                     delay++)
                {
                    yield return null;
                }
            }
        }

        private BenchmarkPointerSequence CreateBenchmarkSequence()
        {
            return LinearDragBenchmarkSequenceFactory.Create(
                "INPUT_LINEAR_DRAG_SMOKE",
                0,
                startPosition,
                endPosition,
                durationSeconds,
                samplesPerSecond);
        }

        private Vector2 ResolveViewportSize()
        {
            int width = Screen.width;
            int height = Screen.height;

            return width > 0 && height > 0
                ? new Vector2(width, height)
                : viewportSize;
        }

        private IBenchmarkPointerInputTarget ResolveTarget(
            BenchmarkInputVersion version)
        {
            return version switch
            {
                BenchmarkInputVersion.V1 => v1Adapter,
                BenchmarkInputVersion.V2 => v2Adapter,
                _ => throw new ArgumentOutOfRangeException(
                    nameof(version),
                    version,
                    "Unsupported input version.")
            };
        }

        private void HandleSequenceCompleted(
            BenchmarkPointerSequence sequence)
        {
            if (batchIsRunning)
            {
                return;
            }

            if (finalizeMeasurementCoroutine != null)
            {
                return;
            }

            finalizeMeasurementCoroutine =
                StartCoroutine(FinalizeMeasurementNextFrame(sequence));
        }

        private IEnumerator FinalizeMeasurementNextFrame(
            BenchmarkPointerSequence sequence)
        {
            // Let the final frame's profiler samples commit first.
            yield return null;

            IReadOnlyList<ProfilerMetricSummary> summaries =
                recordProfilerMetrics
                    ? recorderSession.StopAndCollect()
                    : Array.Empty<ProfilerMetricSummary>();

            Debug.Log(
                BuildCompletionReport(
                    activeMeasuredVersion,
                    sequence,
                    summaries),
                this);

            ResumeLiveInput(activeMeasuredVersion);
            finalizeMeasurementCoroutine = null;
        }

        private static string BuildCompletionReport(
            BenchmarkInputVersion version,
            BenchmarkPointerSequence sequence,
            IReadOnlyList<ProfilerMetricSummary> summaries)
        {
            var builder = new StringBuilder(512);

            builder.Append("[Input Smoke Test] Completed | Version: ")
                .Append(version)
                .Append(" | Sequence: ")
                .Append(sequence.SequenceId)
                .Append(" | Samples: ")
                .Append(sequence.Count);

            double totalMarkerMilliseconds = 0d;

            for (int index = 0; index < summaries.Count; index++)
            {
                ProfilerMetricSummary summary = summaries[index];

                if (!summary.IsValid)
                {
                    builder.AppendLine()
                        .Append("  - ")
                        .Append(summary.MarkerName)
                        .Append(" | NOT RECORDED: profiler marker was not found");
                    continue;
                }

                totalMarkerMilliseconds += summary.TotalMilliseconds;

                builder.AppendLine()
                    .Append("  - ")
                    .Append(summary.MarkerName)
                    .Append(" | Frames: ")
                    .Append(summary.ActiveFrameCount)
                    .Append(" | Calls: ")
                    .Append(summary.TotalCallCount)
                    .Append(" | Total: ")
                    .Append(summary.TotalMilliseconds.ToString("F4"))
                    .Append(" ms | Avg/ActiveFrame: ")
                    .Append(summary.AverageMilliseconds.ToString("F4"))
                    .Append(" ms | Median: ")
                    .Append(summary.MedianMilliseconds.ToString("F4"))
                    .Append(" ms | Max: ")
                    .Append(summary.MaximumMilliseconds.ToString("F4"))
                    .Append(" ms");
            }

            if (summaries.Count > 0)
            {
                builder.AppendLine()
                    .Append("  = Marker Total: ")
                    .Append(totalMarkerMilliseconds.ToString("F4"))
                    .Append(" ms");
            }

            return builder.ToString();
        }

        private void ResumeLiveInput(BenchmarkInputVersion version)
        {
            if (!resumeLiveInputAfterTest)
            {
                return;
            }

            switch (version)
            {
                case BenchmarkInputVersion.V1:
                    v1Adapter.ResumeLiveInput();
                    break;
                case BenchmarkInputVersion.V2:
                    v2Adapter.ResumeLiveInput();
                    break;
            }
        }

        private bool ValidateReferences()
        {
            if (modeController == null)
            {
                Debug.LogError(
                    "BenchmarkInputModeController is not assigned.",
                    this);
                return false;
            }

            if (sequencePlayer == null)
            {
                Debug.LogError(
                    "BenchmarkPointerSequencePlayer is not assigned.",
                    this);
                return false;
            }

            if (v1Adapter == null)
            {
                Debug.LogError(
                    "V1BenchmarkInputAdapter is not assigned.",
                    this);
                return false;
            }

            if (v2Adapter == null)
            {
                Debug.LogError(
                    "V2BenchmarkInputAdapter is not assigned.",
                    this);
                return false;
            }

            return true;
        }
    }
}
