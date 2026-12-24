using System;
using Shield_Shot.InputSystem.Data;
using Shield_Shot.InputSystemV2.Combat.Domain;
using Shield_Shot.Settings;
using UnityEngine;

namespace Shield_Shot.InputSystemV2.Integration
{
    /// <summary>게임 설정의 입력 분할 값을 V2 입력 런타임에 반영한다.</summary>
    public sealed class CombatInputSettingsBridge
        : MonoBehaviour
    {
        [SerializeField]
        private InputSystemV2RuntimeBehaviour runtime;

        [SerializeField]
        private bool applyOnStart = true;

        private GameSettingsManager subscribedSettingsManager;
        private bool hasStarted;

        private void Start()
        {
            hasStarted = true;

            TrySubscribe();

            if (applyOnStart)
            {
                ApplyCurrentSettings();
            }
        }
        private void OnEnable()
        {
            TrySubscribe();

            /*
             * 꺼져 있던 동안 바뀐 설정은 이벤트로 받지 못했으므로
             * 다시 켜질 때 현재 값을 적용한다. 첫 적용은 Start가 맡는다.
             */
            if (hasStarted &&
                subscribedSettingsManager != null)
            {
                ApplyCurrentSettings();
            }
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void TrySubscribe()
        {
            if (!GameSettingsManager.TryGetInstance(
                    out GameSettingsManager currentManager))
            {
                return;
            }

            if (subscribedSettingsManager ==
                currentManager)
            {
                return;
            }

            Unsubscribe();

            subscribedSettingsManager =
                currentManager;

            subscribedSettingsManager
                .InputSettingsChanged +=
                    HandleInputSettingsChanged;
        }

        private void HandleInputSettingsChanged(
    InputSettings settings)
        {
            Apply(settings);
        }

        private void Unsubscribe()
        {
            if (subscribedSettingsManager == null)
            {
                return;
            }

            subscribedSettingsManager
                .InputSettingsChanged -=
                    HandleInputSettingsChanged;

            subscribedSettingsManager = null;
        }

        /// <summary>설정 관리자의 현재 분할 설정을 적용하고, 필요한 대상이 없으면 오류만 기록한다.</summary>
        [ContextMenu("Apply Current Input Settings")]
        public void ApplyCurrentSettings()
        {
            if (runtime == null)
            {
                Debug.LogError(
                    "InputSystemV2RuntimeBehaviour is not assigned.",
                    this);

                return;
            }

            if (!GameSettingsManager.TryGetInstance(
                    out GameSettingsManager settingsManager))
            {
                Debug.LogError(
                    "GameSettingsManager instance is not available.",
                    this);

                return;
            }

            InputSettings settings =
                settingsManager.Input;

            if (settings == null)
            {
                Debug.LogError(
                    "InputSettings is not available.",
                    this);

                return;
            }

            CombatInputLayout layout =
                CreateLayout(settings);

            runtime.ApplyCombatLayout(
                in layout);
        }

        /// <summary>전달받은 설정의 분할 배치를 적용하며, 설정이나 런타임이 없으면 예외를 던진다.</summary>
        public void Apply(
            InputSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(
                    nameof(settings));
            }

            if (runtime == null)
            {
                throw new InvalidOperationException(
                    "InputSystemV2RuntimeBehaviour is not assigned.");
            }

            CombatInputLayout layout =
                CreateLayout(settings);

            runtime.ApplyCombatLayout(
                in layout);
        }

        private static CombatInputLayout CreateLayout(
            InputSettings settings)
        {
            CombatSplitDirection splitDirection =
                ConvertSplitDirection(
                    settings.splitMode);

            float splitRatio =
                InputSettings.SanitizeSplitRatio(
                    settings.splitRatio);

            return new CombatInputLayout(
                splitDirection,
                splitRatio,
                settings.isInverted);
        }

        private static CombatSplitDirection
            ConvertSplitDirection(
                SplitMode splitMode)
        {
            switch (splitMode)
            {
                case SplitMode.LeftRight:
                    return
                        CombatSplitDirection.LeftRight;

                case SplitMode.TopBottom:
                    return
                        CombatSplitDirection.BottomTop;

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(splitMode),
                        splitMode,
                        "Unsupported input split mode.");
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Debug/Apply LeftRight 70")]
        private void DebugApplyLeftRight70()
        {
            if (GameSettingsManager.Instance == null)
            {
                Debug.LogError(
                    "GameSettingsManager instance is not available.",
                    this);

                return;
            }

            GameSettingsManager.Instance.SetInputLayout(
                SplitMode.LeftRight,
                0.7f,
                false);
        }

        [ContextMenu("Debug/Apply LeftRight 70 Inverted")]
        private void DebugApplyLeftRight70Inverted()
        {
            if (GameSettingsManager.Instance == null)
            {
                Debug.LogError(
                    "GameSettingsManager instance is not available.",
                    this);

                return;
            }

            GameSettingsManager.Instance.SetInputLayout(
                SplitMode.LeftRight,
                0.7f,
                true);
        }

        [ContextMenu("Debug/Apply TopBottom 60")]
        private void DebugApplyTopBottom60()
        {
            if (GameSettingsManager.Instance == null)
            {
                Debug.LogError(
                    "GameSettingsManager instance is not available.",
                    this);

                return;
            }

            GameSettingsManager.Instance.SetInputLayout(
                SplitMode.TopBottom,
                0.6f,
                false);
        }
#endif
    }
}
