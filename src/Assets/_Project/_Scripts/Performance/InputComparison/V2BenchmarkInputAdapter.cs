using System;
using Shield_Shot.InputSystemV2.Domain;
using Shield_Shot.InputSystemV2.Integration;
using UnityEngine;
using Unity.Profiling;

namespace Shield_Shot.Performance.InputComparison
{
    /// <summary>재생되는 포인터 샘플을 V2 입력 런타임의 외부 입력 경로에 전달한다.</summary>
    public sealed class V2BenchmarkInputAdapter
        : MonoBehaviour,
          IBenchmarkPointerInputTarget
    {
        [SerializeField]
        private InputSystemV2RuntimeBehaviour runtime;

        private Vector2 viewportSize;
        private double startTimestamp;
        private bool sequenceActive;

        private static readonly ProfilerMarker
    ProcessSamplesMarker =
        new ProfilerMarker(
            "Input.V2.ProcessSamples");

        private static readonly ProfilerMarker
            CompleteFrameMarker =
                new ProfilerMarker(
                    "Input.V2.CompleteFrame");

        /// <summary>V2를 외부 입력 모드로 바꾸며, 이미 시퀀스가 진행 중이면 예외를 던진다.</summary>
        public void BeginSequence(
            Vector2 viewportSize,
            double startTimestamp)
        {
            if (runtime == null)
            {
                throw new InvalidOperationException(
                    "Input System V2 Runtime is not assigned.");
            }

            ValidateViewportSize(
                viewportSize);

            if (double.IsNaN(startTimestamp) ||
                double.IsInfinity(startTimestamp) ||
                startTimestamp < 0d)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(startTimestamp),
                    startTimestamp,
                    "Start timestamp must be finite " +
                    "and non-negative.");
            }

            if (sequenceActive)
            {
                throw new InvalidOperationException(
                    "A benchmark sequence is already active.");
            }

            this.viewportSize =
                viewportSize;

            this.startTimestamp =
                startTimestamp;

            runtime.BeginExternalInput();
            sequenceActive = true;
        }

        /// <summary>샘플을 화면 좌표와 절대 시각으로 바꿔 V2에 넘기며, 시작 전이면 예외를 던진다.</summary>
        public void Receive(
    in BenchmarkPointerSample sample)
        {
            if (!sequenceActive)
            {
                throw new InvalidOperationException(
                    "BeginSequence must be called " +
                    "before receiving samples.");
            }

            ProcessSamplesMarker.Begin();

            try
            {
                Vector2 screenPosition =
                    sample.ToScreenPosition(
                        viewportSize);

                PointerSample pointerSample =
                    new PointerSample(
                        pointerId:
                            sample.PointerId,

                        deviceKind:
                            PointerDeviceKind.Touch,

                        phase:
                            ConvertPhase(
                                sample.Phase),

                        screenPosition:
                            screenPosition,

                        timestamp:
                            startTimestamp +
                            sample.TimestampOffset);

                runtime.SubmitExternalSample(
                    in pointerSample);
            }
            finally
            {
                ProcessSamplesMarker.End();
            }
        }

        /// <summary>시퀀스 진행 중이면 V2에 프레임 종료를 알려 모인 입력을 처리하게 한다.</summary>
        public void CompleteFrame()
        {
            if (!sequenceActive)
            {
                return;
            }

            CompleteFrameMarker.Begin();

            try
            {
                runtime.CompleteExternalFrame();
            }
            finally
            {
                CompleteFrameMarker.End();
            }
        }

        /// <summary>V2 외부 입력을 끝내고 상태를 초기화하며, 실입력은 다시 켜지 않는다.</summary>
        public void EndSequence()
        {
            if (!sequenceActive)
            {
                return;
            }

            runtime.EndExternalInput();

            sequenceActive = false;
            viewportSize = Vector2.zero;
            startTimestamp = 0d;
        }

        /// <summary>진행 중인 시퀀스를 끝내고 V2의 실제 입력 수집을 다시 켠다.</summary>
        public void ResumeLiveInput()
        {
            if (sequenceActive)
            {
                EndSequence();
            }

            runtime?.ResumeLiveInput();
        }

        private static PointerPhase ConvertPhase(
            BenchmarkPointerPhase phase)
        {
            switch (phase)
            {
                case BenchmarkPointerPhase.Began:
                    return PointerPhase.Began;

                case BenchmarkPointerPhase.Moved:
                    return PointerPhase.Moved;

                case BenchmarkPointerPhase.Stationary:
                    return PointerPhase.Stationary;

                case BenchmarkPointerPhase.Ended:
                    return PointerPhase.Ended;

                case BenchmarkPointerPhase.Canceled:
                    return PointerPhase.Canceled;

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(phase),
                        phase,
                        "Unsupported benchmark phase.");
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
