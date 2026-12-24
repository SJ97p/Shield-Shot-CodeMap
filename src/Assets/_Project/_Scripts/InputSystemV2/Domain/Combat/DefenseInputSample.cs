using System;
using Shield_Shot.InputSystemV2.Domain;
using UnityEngine;

namespace Shield_Shot.InputSystemV2.Combat.Domain
{
    /// <summary>한 시점의 방어 입력 단계와 시작 위치에서 움직인 양을 담는다.</summary>
    public readonly struct DefenseInputSample
    {
        public PointerKey Pointer { get; }
        public DefenseInputPhase Phase { get; }

        public Vector2 Displacement { get; }

        public DefenseInputSample(
            PointerKey pointer,
            DefenseInputPhase phase,
            Vector2 displacement)
        {
            if (pointer.DeviceKind == PointerDeviceKind.Unknown)
            {
                throw new ArgumentException(
                    "Pointer key must be initialized.",
                    nameof(pointer));
            }

            if (phase == DefenseInputPhase.Unknown)
            {
                throw new ArgumentException(
                    "Defense phase cannot be Unknown.",
                    nameof(phase));
            }

            if (!float.IsFinite(displacement.x) ||
                !float.IsFinite(displacement.y))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(displacement));
            }

            Pointer = pointer;
            Phase = phase;
            Displacement = displacement;
        }
    }
}
