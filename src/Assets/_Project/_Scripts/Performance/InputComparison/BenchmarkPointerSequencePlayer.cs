using System;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

namespace Shield_Shot.Performance.InputComparison
{
    /// <summary>포인터 시퀀스를 기록된 시각에 맞춰 여러 프레임에 걸쳐 입력 대상에게 재생한다.</summary>
    public sealed class BenchmarkPointerSequencePlayer
        : MonoBehaviour
    {
        private BenchmarkPointerSequence sequence;
        private IBenchmarkPointerInputTarget target;

        private Vector2 viewportSize;

        private double startTimestamp;
        private int nextSampleIndex;

        public bool IsPlaying
        {
            get;
            private set;
        }

        // 마지막 재생이 끝까지 갔으면 true, 예외나 Stop으로 끊겼으면 false다.
        public bool LastPlaybackCompleted
        {
            get;
            private set;
        }

        public int ProcessedSampleCount =>
            nextSampleIndex;

        public int TotalSampleCount =>
            sequence != null
                ? sequence.Count
                : 0;

        public float Progress
        {
            get
            {
                if (sequence == null ||
                    sequence.Count == 0)
                {
                    return 0f;
                }

                return Mathf.Clamp01(
                    (float)nextSampleIndex /
                    sequence.Count);
            }
        }

        public event Action<BenchmarkPointerSequence>
            SequenceCompleted;

        /// <summary>대상의 시퀀스를 시작하고 다음 프레임부터 재생하며, 이미 재생 중이면 예외를 던진다.</summary>
        public void Play(
            BenchmarkPointerSequence sequence,
            IBenchmarkPointerInputTarget target,
            Vector2 viewportSize)
        {
            if (IsPlaying)
            {
                throw new InvalidOperationException(
                    "A benchmark sequence is already playing.");
            }

            this.sequence =
                sequence
                ?? throw new ArgumentNullException(
                    nameof(sequence));

            this.target =
                target
                ?? throw new ArgumentNullException(
                    nameof(target));

            ValidateViewportSize(
                viewportSize);

            this.viewportSize =
                viewportSize;

            startTimestamp =
                InputState.currentTime;

            nextSampleIndex = 0;
            LastPlaybackCompleted = false;

            this.target.BeginSequence(
                viewportSize,
                startTimestamp);

            IsPlaying = true;
        }

        /// <summary>재생 중이면 대상의 시퀀스를 끝내고 멈추며, 완료 이벤트는 내지 않는다.</summary>
        public void Stop()
        {
            if (!IsPlaying)
            {
                return;
            }

            EndPlayback(
                notifyCompletion: false);
        }

        private void Update()
        {
            if (!IsPlaying)
            {
                return;
            }

            try
            {
                ProcessCurrentFrame();
            }
            catch
            {
                EndPlayback(
                    notifyCompletion: false);

                throw;
            }
        }

        private void OnDisable()
        {
            Stop();
        }

        private void ProcessCurrentFrame()
        {
            double currentTimestamp =
                InputState.currentTime;

            double elapsed =
                Math.Max(
                    0d,
                    currentTimestamp -
                    startTimestamp);

            while (nextSampleIndex <
                   sequence.Count)
            {
                BenchmarkPointerSample sample =
                    sequence[nextSampleIndex];

                if (sample.TimestampOffset >
                    elapsed)
                {
                    break;
                }

                target.Receive(
                    in sample);

                nextSampleIndex++;
            }

            /*
             * 이번 Unity Frame에 들어온 모든 Sample을
             * 전달한 후 프레임 종료를 알린다.
             *
             * V1: 수행 작업 없음
             * V2: 같은 프레임의 Moved Sample 병합 후 전달
             */
            target.CompleteFrame();

            if (nextSampleIndex >=
                sequence.Count)
            {
                EndPlayback(
                    notifyCompletion: true);
            }
        }

        private void EndPlayback(
            bool notifyCompletion)
        {
            BenchmarkPointerSequence
                completedSequence =
                    sequence;

            try
            {
                target?.EndSequence();
            }
            finally
            {
                IsPlaying = false;
                LastPlaybackCompleted = notifyCompletion;

                sequence = null;
                target = null;

                viewportSize = Vector2.zero;
                startTimestamp = 0d;
                nextSampleIndex = 0;
            }

            if (notifyCompletion &&
                completedSequence != null)
            {
                SequenceCompleted?.Invoke(
                    completedSequence);
            }
        }

        private static void ValidateViewportSize(
            Vector2 size)
        {
            if (!IsFinite(size.x) ||
                !IsFinite(size.y) ||
                size.x <= 0f ||
                size.y <= 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(size),
                    size,
                    "Viewport size must be finite " +
                    "and positive.");
            }
        }

        private static bool IsFinite(float value)
        {
            return
                !float.IsNaN(value) &&
                !float.IsInfinity(value);
        }
    }
}
