using Shield_Shot.Core.Geometry;
using Shield_Shot.InputSystem.Data;
using UnityEngine;

namespace Shield_Shot.InputSystem
{
    /// <summary>화면 분할 값으로 방어 영역과 공격 영역을 정한다. 첫 쪽(왼쪽·아래)이 방어이고 반전이면 반대다.</summary>
    public static class CombatInputRegions
    {
        /// <summary>분할 방식이 나누는 축을 준다. 좌우는 X이고 그 밖에는 상하인 Y다.</summary>
        public static RectSplitAxis AxisOf(
            SplitMode splitMode)
        {
            return splitMode == SplitMode.LeftRight
                ? RectSplitAxis.X
                : RectSplitAxis.Y;
        }

        /// <summary>화면 사각형을 축과 비율로 나눴을 때 점이 속한 영역을 준다.</summary>
        public static InputZone ZoneAt(
            Rect screenRect,
            RectSplitAxis axis,
            float splitRatio,
            bool isInverted,
            Vector2 point)
        {
            bool isFirstPart =
                RectSplit.IsInFirst(
                    screenRect,
                    axis,
                    splitRatio,
                    point);

            return isFirstPart != isInverted
                ? InputZone.Defend
                : InputZone.Attack;
        }

        /// <summary>화면 사각형을 축과 비율로 나눈 방어 영역과 공격 영역 사각형을 준다.</summary>
        public static void GetRects(
            Rect screenRect,
            RectSplitAxis axis,
            float splitRatio,
            bool isInverted,
            out Rect defendRect,
            out Rect attackRect)
        {
            RectSplit.Split(
                screenRect,
                axis,
                splitRatio,
                out Rect first,
                out Rect second);

            defendRect = isInverted ? second : first;
            attackRect = isInverted ? first : second;
        }

        /// <summary>분할 비율(첫 쪽의 몫)을 방어 영역이 차지하는 비율로 바꾼다. 반전이면 방어가 둘째 쪽이라 나머지 몫이다.</summary>
        public static float DefendRatioFromSplit(
            float splitRatio,
            bool isInverted)
        {
            return isInverted
                ? 1f - splitRatio
                : splitRatio;
        }

        /// <summary>방어 영역이 차지하는 비율을 저장하고 나누는 데 쓰는 분할 비율(첫 쪽의 몫)로 바꾼다.</summary>
        public static float SplitRatioFromDefend(
            float defendRatio,
            bool isInverted)
        {
            // 나머지 몫으로 바꾸는 식은 두 번 하면 제자리라 양쪽 방향이 같다.
            return DefendRatioFromSplit(
                defendRatio,
                isInverted);
        }
    }
}
