using Shield_Shot.GameplayCore.Augment;
using Shield_Shot.GameplayCore.Weapon;
using Shield_Shot.GameplayCore.Weapon.Core;
using Shield_Shot.InputSystem.Data;
using Shield_Shot.InputSystemV2.Combat.Application;
using Shield_Shot.InputSystemV2.Combat.Domain;
using Shield_Shot.InputSystemV2.Domain;
using UnityEngine;

namespace Shield_Shot.InputSystemV2.Integration
{
    /// <summary>공격 입력을 현재 무기의 조준, 충전, 발사 호출로 바꿔 전달한다.</summary>
    public sealed class WeaponAttackInputAdapter
        : MonoBehaviour, IAttackInputSink
    {
        [SerializeField]
        private WeaponManager weaponManager;

        // 공격 영역을 먼저 잡은 포인터 하나만 무기를 움직인다. 주인이 있을 때만 activeInput이 있다.
        private readonly PointerOwnership pointerOwner =
            new PointerOwnership();

        private ActiveWeaponInput activeInput;

        /// <summary>먼저 잡은 포인터 하나의 시작 때 무기를 기억해 조준과 충전을 적용하고, 발사하거나 취소한다.</summary>
        public void Receive(
            in AttackInputSample sample)
        {
            switch (sample.Phase)
            {
                case AttackInputPhase.Began:
                    Begin(in sample);
                    break;

                case AttackInputPhase.AimChanged:
                case AttackInputPhase.ChargeChanged:
                    ApplyState(in sample);
                    break;

                case AttackInputPhase.Released:
                    Release(in sample);
                    break;

                case AttackInputPhase.Canceled:
                    Cancel(sample.Pointer);
                    break;
            }
        }

        /// <summary>진행 중인 입력의 무기를 비활성화하고 기록을 비운다.</summary>
        public void ResetInput()
        {
            activeInput?.Weapon?.Deactivate();
            ClearActiveInput();
        }

        private void Update()
        {
            if (activeInput == null ||
                !CanDriveWeapon())
            {
                return;
            }

            WeaponBase weapon = activeInput.Weapon;

            if (IsSwappedOut(weapon) ||
                !activeInput.UsesStayHandling)
            {
                return;
            }

            activeInput.ElapsedTime += Time.unscaledDeltaTime;
            weapon.HandleInputStay(
                CreateLegacyStayContext(
                    activeInput));
        }

        private void OnDisable()
        {
            ResetInput();
        }

        private void Begin(
            in AttackInputSample sample)
        {
            if (weaponManager == null)
            {
                return;
            }

            if (pointerOwner.HasOwner)
            {
                bool isSamePointer =
                    pointerOwner.IsOwner(sample.Pointer);

                // 먼저 잡은 포인터가 무기를 움직이는 동안 다른 포인터의 시작은 받지 않는다.
                // 그 무기가 교체돼 더는 입력을 받지 않으면 새 포인터에 넘긴다.
                if (!isSamePointer &&
                    !IsSwappedOut(activeInput.Weapon))
                {
                    return;
                }

                if (isSamePointer)
                {
                    activeInput.Weapon?.Deactivate();
                }

                ClearActiveInput();
            }

            WeaponBase weapon =
                weaponManager.CurrentWeapon;

            if (weapon == null)
            {
                return;
            }

            pointerOwner.TryAcquire(sample.Pointer);

            activeInput =
                new ActiveWeaponInput(
                    weapon,
                    sample.Timestamp);
            activeInput.UpdateState(in sample);

            if (activeInput.UsesStayHandling)
            {
                return;
            }

            weapon.ApplyAttackInputState(
                sample.AimVector,
                sample.ChargeRatio);
        }

        private void ApplyState(
            in AttackInputSample sample)
        {
            if (!pointerOwner.IsOwner(sample.Pointer))
            {
                return;
            }

            if (IsSwappedOut(activeInput.Weapon))
            {
                ClearActiveInput();
                return;
            }

            activeInput.UpdateState(in sample);

            if (activeInput.UsesStayHandling ||
                !CanDriveWeapon())
            {
                return;
            }

            activeInput.Weapon.ApplyAttackInputState(
                sample.AimVector,
                sample.ChargeRatio);
        }

        private void Release(
            in AttackInputSample sample)
        {
            if (!pointerOwner.IsOwner(sample.Pointer))
            {
                return;
            }

            ActiveWeaponInput releasedInput =
                activeInput;

            ClearActiveInput();

            WeaponBase weapon =
                releasedInput.Weapon;

            if (IsSwappedOut(weapon))
            {
                return;
            }

            // 막힌 동안 뗀 입력은 발사하지 않지만, 조준과 충전은 풀어야 한다.
            if (!CanDriveWeapon())
            {
                weapon.Deactivate();
                return;
            }

            weapon.ApplyAttackInputState(
                sample.AimVector,
                sample.ChargeRatio);

            if (weapon.Type == WeaponType.Bow &&
                !sample.IsAimEligible)
            {
                weapon.Deactivate();
                return;
            }

            InputContext legacyContext =
                CreateLegacyReleaseContext(
                    in sample,
                    releasedInput.StartTimestamp);

            weapon.HandleInputUp(
                legacyContext);
        }

        private void Cancel(
            PointerKey pointer)
        {
            if (!pointerOwner.IsOwner(pointer))
            {
                return;
            }

            ActiveWeaponInput canceledInput =
                activeInput;

            ClearActiveInput();
            canceledInput.Weapon?.Deactivate();
        }

        private void ClearActiveInput()
        {
            activeInput = null;
            pointerOwner.Release();
        }

        // 증강 창이 열려 있거나 시간이 멈춘 동안에는 누르는 동안의 처리, 조준·충전 적용, 발사를 모두 막는다.
        private static bool CanDriveWeapon()
        {
            return !AugmentPopupUI.IsOpen &&
                   Time.timeScale > 0f;
        }

        // 누르는 사이 교체된 무기는 교체할 때 이미 해제됐으므로 남은 입력을 받지 않는다.
        private static bool IsSwappedOut(
            WeaponBase weapon)
        {
            return weapon == null ||
                   !weapon.isActiveAndEnabled;
        }

        private static InputContext CreateLegacyReleaseContext(
            in AttackInputSample sample,
            double startTimestamp)
        {
            return new InputContext
            {
                state =
                    ConvertChargeState(
                        sample.ChargeState),

                holdTime =
                    Mathf.Max(
                        0f,
                        (float)(
                            sample.Timestamp -
                            startTimestamp)),

                dragVector =
                    sample.AimVector,

                totalDistance =
                    sample.AimVector.magnitude
            };
        }

        private static InputContext CreateLegacyStayContext(
            ActiveWeaponInput heldInput)
        {
            return new InputContext
            {
                state = ConvertChargeState(
                    heldInput.ChargeState),
                holdTime = heldInput.ElapsedTime,
                dragVector = heldInput.AimVector,
                totalDistance =
                    heldInput.AimVector.magnitude
            };
        }

        private static GestureState ConvertChargeState(
            AttackChargeState chargeState)
        {
            switch (chargeState)
            {
                case AttackChargeState.Charging:
                    return GestureState.Charging;

                case AttackChargeState.FullyCharged:
                    return GestureState.ChargedComplete;

                default:
                    return GestureState.Released;
            }
        }

        private sealed class ActiveWeaponInput
        {
            public WeaponBase Weapon { get; }

            // 누르는 동안의 발사·충전을 무기가 HandleInputStay에서 직접 정하는 종류다.
            // V2 충전값까지 함께 적용하면 조준선과 충전값을 두 곳이 번갈아 덮는다.
            public bool UsesStayHandling =>
                Weapon.Type is WeaponType.Rifle
                    or WeaponType.Sniper
                    or WeaponType.Laser;

            public double StartTimestamp { get; }
            public Vector2 AimVector { get; private set; }
            public float ChargeRatio { get; private set; }
            public AttackChargeState ChargeState { get; private set; }
            public float ElapsedTime { get; set; }

            public ActiveWeaponInput(
                WeaponBase weapon,
                double startTimestamp)
            {
                Weapon = weapon;
                StartTimestamp = startTimestamp;
                AimVector = Vector2.zero;
                ChargeRatio = 0f;
                ChargeState = AttackChargeState.Aiming;
                ElapsedTime = 0f;
            }

            public void UpdateState(
                in AttackInputSample sample)
            {
                AimVector = sample.AimVector;
                ChargeRatio = sample.ChargeRatio;
                ChargeState = sample.ChargeState;
            }
        }
    }
}
