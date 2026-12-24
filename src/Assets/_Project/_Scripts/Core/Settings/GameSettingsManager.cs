using Shield_Shot.Settings.Data;
using Shield_Shot.InputSystem.Data;
using UnityEngine;
using System;

namespace Shield_Shot.Settings
{
    /// <summary>입력과 소리 설정을 보관하고 저장된 값을 불러오거나 저장한다.</summary>
    public class GameSettingsManager : PersistentSingleton<GameSettingsManager>
    {
        [SerializeField] private InputSettings inputSettings = new InputSettings();
        [SerializeField] private SoundSettings soundSettings = new SoundSettings();

        private const string InputSplitModeKey = "Input_SplitMode";

        private const string InputSplitRatioKey = "Input_SplitRatio";

        private const string InputIsInvertedKey = "Input_IsInverted";

        // 외부에서 각 시스템이 자기 세팅만 쏙 빼갈 수 있도록 프로퍼티 제공
        public InputSettings Input => inputSettings;
        public SoundSettings Sound => soundSettings;

        public event Action<InputSettings> InputSettingsChanged;

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this)
            {
                return;
            }

            LoadSoundSettings();
            LoadInputSettings();
        }

        private void LoadSoundSettings()
        {
            soundSettings.bgmVolume = PlayerPrefs.GetFloat(AudioChannelKeys.Volume(AudioChannel.BGM), soundSettings.bgmVolume);
            soundSettings.sfxVolume = PlayerPrefs.GetFloat(AudioChannelKeys.Volume(AudioChannel.SFX), soundSettings.sfxVolume);
            soundSettings.uiVolume = PlayerPrefs.GetFloat(AudioChannelKeys.Volume(AudioChannel.UI), soundSettings.uiVolume);
        }

        /// <summary>분할 방식과 비율, 반전 여부가 바뀌었을 때만 PlayerPrefs에 쓰고 변경 이벤트를 알린다.</summary>
        public void SetInputLayout(
    SplitMode splitMode,
    float splitRatio,
    bool isInverted)
        {
            float safeSplitRatio =
                InputSettings.SanitizeSplitRatio(splitRatio);

            bool hasChanged =
                inputSettings.splitMode != splitMode ||
                !Mathf.Approximately(
                    inputSettings.splitRatio,
                    safeSplitRatio) ||
                inputSettings.isInverted != isInverted;

            if (!hasChanged)
            {
                return;
            }

            inputSettings.splitMode =
                splitMode;

            inputSettings.splitRatio =
                safeSplitRatio;

            inputSettings.isInverted =
                isInverted;

            PlayerPrefs.SetInt(
                InputSplitModeKey,
                (int)inputSettings.splitMode);

            PlayerPrefs.SetFloat(
                InputSplitRatioKey,
                inputSettings.splitRatio);

            PlayerPrefs.SetInt(
                InputIsInvertedKey,
                inputSettings.isInverted ? 1 : 0);


            InputSettingsChanged?.Invoke(
                inputSettings);
        }

        private void LoadInputSettings()
        {
            int savedSplitMode =
                PlayerPrefs.GetInt(
                    InputSplitModeKey,
                    (int)inputSettings.splitMode);

            inputSettings.splitMode =
                ConvertSplitModeOrDefault(
                    savedSplitMode,
                    inputSettings.splitMode);

            float savedSplitRatio =
                PlayerPrefs.GetFloat(
                    InputSplitRatioKey,
                    inputSettings.splitRatio);

            inputSettings.splitRatio =
                InputSettings.SanitizeSplitRatio(
                    savedSplitRatio);

            inputSettings.isInverted =
                PlayerPrefs.GetInt(
                    InputIsInvertedKey,
                    inputSettings.isInverted ? 1 : 0) != 0;
        }

        private static SplitMode ConvertSplitModeOrDefault(
            int value,
            SplitMode fallback)
        {
            switch ((SplitMode)value)
            {
                case SplitMode.LeftRight:
                    return SplitMode.LeftRight;

                case SplitMode.TopBottom:
                    return SplitMode.TopBottom;

                default:
                    return fallback;
            }
        }
        /// <summary>PlayerPrefs에 써 둔 설정을 디스크에 즉시 저장한다.</summary>
        public void SaveInputSettings()
        {
            PlayerPrefs.Save();
        }

        private void OnApplicationPause(
    bool isPaused)
        {
            if (isPaused)
            {
                PlayerPrefs.Save();
            }
        }

        private void OnApplicationQuit()
        {
            PlayerPrefs.Save();
        }
    }
}
