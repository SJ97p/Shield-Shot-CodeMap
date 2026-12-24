using System.Collections.Generic;
using Shield_Shot.InputSystemV2.Application;
using Shield_Shot.InputSystemV2.Domain;
using UnityEngine.EventSystems;

namespace Shield_Shot.InputSystemV2.Infrastructure
{
    /// <summary>UI 등 EventSystem에 잡히는 위치에서 시작한 입력을 막을지 판단한다.</summary>
    public sealed class EventSystemPointerStartBlockPolicy
        : IPointerStartBlockPolicy
    {
        private readonly List<RaycastResult> raycastResults;

        private EventSystem cachedEventSystem;
        private PointerEventData pointerEventData;

        public EventSystemPointerStartBlockPolicy(
            int initialRaycastCapacity = 16)
        {
            raycastResults =
                new List<RaycastResult>(
                    initialRaycastCapacity);
        }

        /// <summary>시작 위치의 레이캐스트에 무언가 잡히면 true를, EventSystem이 없으면 false를 준다.</summary>
        public bool ShouldBlock(
            in PointerSample beganSample)
        {
            EventSystem currentEventSystem =
                EventSystem.current;

            if (currentEventSystem == null)
            {
                return false;
            }

            PreparePointerEventData(
                currentEventSystem,
                in beganSample);

            raycastResults.Clear();

            currentEventSystem.RaycastAll(
                pointerEventData,
                raycastResults);

            bool isBlocked =
                raycastResults.Count > 0;

            raycastResults.Clear();

            return isBlocked;
        }

        private void PreparePointerEventData(
            EventSystem currentEventSystem,
            in PointerSample sample)
        {
            if (cachedEventSystem != currentEventSystem ||
                pointerEventData == null)
            {
                cachedEventSystem =
                    currentEventSystem;

                pointerEventData =
                    new PointerEventData(
                        currentEventSystem);
            }
            else
            {
                pointerEventData.Reset();
            }

            pointerEventData.pointerId =
                sample.PointerId;

            pointerEventData.position =
                sample.ScreenPosition;
        }
    }
}
