using Shield_Shot.GameplayCore.Augment;
using Shield_Shot.GameplayCore.Weapon;
using Shield_Shot.GameplayCore.Weapon.Shield;
using Shield_Shot.InputSystemV2.Combat.Application;
using Shield_Shot.InputSystemV2.Combat.Domain;
using Shield_Shot.InputSystemV2.Domain;
using UnityEngine;

namespace Shield_Shot.InputSystemV2.Integration
{
    /// <summary>방어 입력을 현재 장착한 방패의 회전 조작으로 전달한다.</summary>
    public sealed class ShieldDefenseInputAdapter
        : MonoBehaviour,
          IDefenseInputSink
    {
        [SerializeField]
        private WeaponManager weaponManager;

        private bool hasActivePointer;
        private PointerKey activePointer;

        private ShieldOrbitController activeOrbitController;
        private Vector2 currentDisplacement;

        /// <summary>먼저 잡은 포인터 하나의 이동량을 회전 속도로 삼고, 해제나 취소 때 놓는다.</summary>
        public void Receive(
            in DefenseInputSample sample)
        {
            switch (sample.Phase)
            {
                case DefenseInputPhase.Began:
                    Begin(in sample);
                    break;

                case DefenseInputPhase.DirectionChanged:
                    ApplyDirection(in sample);
                    break;

                case DefenseInputPhase.Released:
                case DefenseInputPhase.Canceled:
                    End(sample.Pointer);
                    break;
            }
        }

        /// <summary>잡고 있던 포인터와 방패 회전 대상을 잊는다.</summary>
        public void ResetInput()
        {
            hasActivePointer = false;
            activePointer = default;
            activeOrbitController = null;
            currentDisplacement = Vector2.zero;
        }

        // 당긴 거리가 회전 속도이므로, 손가락이 멈춰 있어도 잡고 있는 동안 매 프레임 돌린다.
        private void Update()
        {
            if (!hasActivePointer ||
                activeOrbitController == null ||
                AugmentPopupUI.IsOpen)
            {
                return;
            }

            activeOrbitController.UpdateOrbitFromDrag(
                currentDisplacement);
        }

        private void OnDisable()
        {
            ResetInput();
        }

        private void Begin(
            in DefenseInputSample sample)
        {
            if (hasActivePointer ||
                weaponManager == null)
            {
                return;
            }

            SkillShield currentShield =
                weaponManager.CurrentShield;

            ShieldOrbitController orbitController =
                currentShield != null
                    ? currentShield.OrbitController
                    : null;

            if (orbitController == null)
            {
                return;
            }

            activePointer = sample.Pointer;
            activeOrbitController = orbitController;
            hasActivePointer = true;
            currentDisplacement = sample.Displacement;

            activeOrbitController.ResetDragOrigin();
        }

        private void ApplyDirection(
            in DefenseInputSample sample)
        {
            if (!IsActivePointer(sample.Pointer))
            {
                return;
            }

            currentDisplacement = sample.Displacement;
        }

        private void End(
            PointerKey pointer)
        {
            if (!IsActivePointer(pointer))
            {
                return;
            }

            ResetInput();
        }

        private bool IsActivePointer(
            PointerKey pointer)
        {
            return
                hasActivePointer &&
                activePointer == pointer;
        }
    }
}