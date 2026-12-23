using UnityEngine;

namespace Shield_Shot.Performance.InputComparison
{
    /// <summary>측정 결과에 남길 기기와 실행 환경 정보를 수집한다.</summary>
    public sealed class InputComparisonDeviceInfoProvider
    {
        /// <summary>호출 시점의 기기 사양, 화면, 프레임 설정, 앱 버전을 모아 돌려준다.</summary>
        public InputComparisonDeviceInfo Capture()
        {
            return new InputComparisonDeviceInfo
            {
                deviceModel = SystemInfo.deviceModel,
                deviceName = SystemInfo.deviceName,
                operatingSystem = SystemInfo.operatingSystem,
                processorType = SystemInfo.processorType,
                processorCount = SystemInfo.processorCount,
                processorFrequencyMHz = SystemInfo.processorFrequency,
                systemMemoryMB = SystemInfo.systemMemorySize,
                graphicsDeviceName = SystemInfo.graphicsDeviceName,
                graphicsMemoryMB = SystemInfo.graphicsMemorySize,
                screenWidth = Screen.width,
                screenHeight = Screen.height,
                targetFrameRate = Application.targetFrameRate,
                vSyncCount = QualitySettings.vSyncCount,
                platform = Application.platform.ToString(),
                unityVersion = Application.unityVersion,
                applicationVersion = Application.version
            };
        }
    }
}
