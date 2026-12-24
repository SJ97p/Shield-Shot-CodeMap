using System;

namespace Shield_Shot.InputSystemV2.Domain
{
    /// <summary>장치 종류와 번호로 포인터를 식별하는 값을 제공한다.</summary>
    public readonly struct PointerKey : IEquatable<PointerKey>
    {
        public PointerDeviceKind DeviceKind { get; }
        public int PointerId { get; }

        public PointerKey(
            PointerDeviceKind deviceKind,
            int pointerId)
        {
            if (deviceKind == PointerDeviceKind.Unknown)
            {
                throw new ArgumentException(
                    "Pointer device kind cannot be Unknown.",
                    nameof(deviceKind));
            }

            if (pointerId < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(pointerId),
                    pointerId,
                    "Pointer ID cannot be negative.");
            }

            DeviceKind = deviceKind;
            PointerId = pointerId;
        }

        /// <summary>샘플의 장치 종류와 포인터 번호로 식별 키를 만든다.</summary>
        public static PointerKey From(in PointerSample sample)
        {
            return new PointerKey(
                sample.DeviceKind,
                sample.PointerId);
        }

        /// <summary>장치 종류와 포인터 번호가 모두 같으면 true를 준다.</summary>
        public bool Equals(PointerKey other)
        {
            return DeviceKind == other.DeviceKind &&
                   PointerId == other.PointerId;
        }

        public override bool Equals(object obj)
        {
            return obj is PointerKey other &&
                   Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return ((int)DeviceKind * 397) ^ PointerId;
            }
        }

        public static bool operator ==(
            PointerKey left,
            PointerKey right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(
            PointerKey left,
            PointerKey right)
        {
            return !left.Equals(right);
        }
    }
}
