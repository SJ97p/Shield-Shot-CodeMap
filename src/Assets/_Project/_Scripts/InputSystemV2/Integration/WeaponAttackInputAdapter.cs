using System.Collections.Generic;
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

        private readonly Dictionary<PointerKey, ActiveWeaponInput>
            activeInputs =
                new Dictionary<PointerKey, ActiveWeaponInput>(2);

        /// <summary>포인터별로 시작 때의 무기를 기억해 조준과 충전을 적용하고, 발사하거나 취소한다.</summary>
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

        /// <summary>진행 중인 모든 입력의 무기를 비활성화하고 기록을 비운다.</summary>
        public void ResetInput()
        {
            foreach (KeyValuePair<PointerKey, ActiveWeaponInput> entry
                     in activeInputs)
            {
                entry.Value.Weapon?.Deactivate();
            }

            activeInputs.Clear();
        }

        private void Update()
        {
            if (AugmentPopupUI.IsOpen ||
                Time.timeScale <= 0f)
            {
                return;
            }

            foreach (KeyValuePair<PointerKey, ActiveWeaponInput> entry
                     in activeInputs)
            {
                ActiveWeaponInput activeInput = entry.Value;
                WeaponBase weapon = activeInput.Weapon;

                if (IsSwappedOut(weapon) ||
                    !activeInput.UsesStayHandling)
                {
                    continue;
                }

                activeInput.ElapsedTime += Time.unscaledDeltaTime;
                weapon.HandleInputStay(
                    CreateLegacyStayContext(
                        entry.Key,
                        activeInput));
            }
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

            if (activeInputs.TryGetValue(
                    sample.Pointer,
                    out ActiveWeaponInput previousInput))
            {
                previousInput.Weapon?.Deactivate();
                activeInputs.Remove(sample.Pointer);
            }

            WeaponBase weapon =
                weaponManager.CurrentWeapon;

            if (weapon == null)
            {
                return;
            }

            ActiveWeaponInput activeInput =
                new ActiveWeaponInput(
                    weapon,
                    sample.Timestamp);
            activeInput.UpdateState(in sample);

            activeInputs.Add(
                sample.Pointer,
                activeInput);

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
            if (!activeInputs.TryGetValue(
                    sample.Pointer,
                    out ActiveWeaponInput activeInput))
            {
                return;
            }

            if (IsSwappedOut(activeInput.Weapon))
            {
                activeInputs.Remove(sample.Pointer);
                return;
            }

            activeInput.UpdateState(in sample);

            if (activeInput.UsesStayHandling)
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
            if (!activeInputs.TryGetValue(
                    sample.Pointer,
                    out ActiveWeaponInput activeInput))
            {
                return;
            }

            activeInputs.Remove(
                sample.Pointer);

            WeaponBase weapon =
                activeInput.Weapon;

            if (IsSwappedOut(weapon))
            {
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
                    activeInput.StartTimestamp);

            weapon.HandleInputUp(
                legacyContext);
        }

        private void Cancel(
            PointerKey pointer)
        {
            if (!activeInputs.TryGetValue(
                    pointer,
                    out ActiveWeaponInput activeInput))
            {
                return;
            }

            activeInputs.Remove(pointer);
            activeInput.Weapon?.Deactivate();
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
                fingerId =
                    sample.Pointer.PointerId,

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
            PointerKey pointer,
            ActiveWeaponInput activeInput)
        {
            return new InputContext
            {
                fingerId = pointer.PointerId,
                state = ConvertChargeState(
                    activeInput.ChargeState),
                holdTime = activeInput.ElapsedTime,
                dragVector = activeInput.AimVector,
                totalDistance =
                    activeInput.AimVector.magnitude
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
