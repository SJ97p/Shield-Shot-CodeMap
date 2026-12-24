using System.Collections.Generic; // 💡 HashSet 사용을 위해 추가
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.EventSystems;

using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Shield_Shot.InputSystem
{
    /// <summary>터치와 마우스 입력을 읽어 UI에서 시작한 것을 거르고 라우터에 전달한다.</summary>
    public class InputProvider : MonoBehaviour
    {
        [Header("Router 참조")]
        [SerializeField] private TouchRouter touchRouter;

        // 💡 [핵심] UI에서 시작된 손가락 ID(또는 마우스 -1)를 기억하는 블랙리스트 저장소
        private HashSet<int> uiIgnoredFingers = new HashSet<int>();

        // 마우스는 손가락 번호 대신 -1로 구분한다.
        private const int MouseFingerId = -1;

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
        }

        private void OnDisable()
        {
            touchRouter?.ResetRouting(
                notifyCancellation: true);

            uiIgnoredFingers.Clear();
            EnhancedTouchSupport.Disable();
        }

        private void Update()
        {
            if (touchRouter == null) return;

            // 1. 실제 모바일/태블릿 터치 처리 (EnhancedTouch)
            var activeTouches = UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches;
            if (activeTouches.Count > 0)
            {
                foreach (var touch in activeTouches)
                {
                    int id = touch.finger.index;

                    // [처리 1] 새로운 터치가 시작될 때 UI 위였다면 블랙리스트에 등록
                    if (touch.phase == TouchPhase.Began)
                    {
                        // UI 모듈은 터치를 손가락 순번이 아닌 touchId로 구분한다.
                        if (IsUIBlocked(touch.touchId))
                        {
                            uiIgnoredFingers.Add(id);
                            continue; // 인게임 라우터로 안 보냄
                        }
                    }

                    // [처리 2] 이미 UI에서 시작된 손가락이라면 움직이거나 멈춰도 무조건 패스
                    if (uiIgnoredFingers.Contains(id))
                    {
                        // 터치가 끝나면 블랙리스트에서 해제해줍니다.
                        if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                        {
                            uiIgnoredFingers.Remove(id);
                        }
                        continue;
                    }

                    // [처리 3] UI가 아닌 순수 인게임 터치만 라우터로 배송
                    touchRouter.ProcessTouch(id, touch.screenPosition, touch.phase);
                }
            }
            // 2. 터치가 없을 경우 PC 에디터용 마우스 시뮬레이션
            else if (Pointer.current != null)
            {
                SimulateMouseAsTouch();
            }
        }

        private void SimulateMouseAsTouch()
        {
            var pointer = Pointer.current;
            Vector2 mousePos = pointer.position.ReadValue();
            bool isPressed = pointer.press.isPressed;
            bool wasPressedThisFrame = pointer.press.wasPressedThisFrame;
            bool wasReleasedThisFrame = pointer.press.wasReleasedThisFrame;

            // 한 프레임에 누름과 뗌이 함께 있으면 지금 눌려 있는지로 순서를 가린다.
            // 눌려 있으면 앞선 누름을 떼고 새로 누른 것이고, 아니면 이번 프레임에 눌렀다 뗀 것이다.
            bool endedEarlierPress = wasReleasedThisFrame && (!wasPressedThisFrame || isPressed);
            bool endedThisPress = wasPressedThisFrame && wasReleasedThisFrame && !isPressed;

            if (endedEarlierPress)
            {
                EndMousePress(mousePos);
            }

            if (wasPressedThisFrame)
            {
                BeginMousePress(mousePos);

                if (endedThisPress)
                {
                    EndMousePress(mousePos);
                }

                return;
            }

            // 블랙리스트에 있으면 마우스 드래그 이벤트는 인게임 스킵
            if (isPressed && !uiIgnoredFingers.Contains(MouseFingerId))
            {
                Vector2 delta = pointer.delta.ReadValue();
                TouchPhase phase = (delta.sqrMagnitude > 0.01f) ? TouchPhase.Moved : TouchPhase.Stationary;
                touchRouter.ProcessTouch(MouseFingerId, mousePos, phase);
            }
        }

        // 마우스 클릭 시작 시 UI 위라면 블랙리스트에 등록하고, 아니면 인게임 터치 시작으로 보낸다.
        private void BeginMousePress(Vector2 mousePos)
        {
            if (IsUIBlocked(MouseFingerId))
            {
                uiIgnoredFingers.Add(MouseFingerId);
                return;
            }

            touchRouter.ProcessTouch(MouseFingerId, mousePos, TouchPhase.Began);
        }

        // UI에서 시작한 누름은 블랙리스트에서만 풀고, 인게임 누름은 터치 종료로 보낸다.
        private void EndMousePress(Vector2 mousePos)
        {
            if (uiIgnoredFingers.Remove(MouseFingerId))
            {
                return;
            }

            touchRouter.ProcessTouch(MouseFingerId, mousePos, TouchPhase.Ended);
        }

        private bool IsUIBlocked(int pointerId)
        {
            if (EventSystem.current == null) return false;
            return EventSystem.current.IsPointerOverGameObject(pointerId);
        }
    }
}
