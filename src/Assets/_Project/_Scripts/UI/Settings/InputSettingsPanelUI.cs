using Shield_Shot.Core.Geometry;
using Shield_Shot.InputSystem;
using Shield_Shot.InputSystem.Data;
using Shield_Shot.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shield_Shot.UI
{
    /// <summary>입력 영역 설정을 미리보기로 편집하고 적용을 누르면 저장한다.</summary>
    public sealed class InputSettingsPanelUI : MonoBehaviour
    {
        private const float DefaultShieldRatio = InputSettings.DefaultSplitRatio;

        // 미리보기는 화면 전체를 나눈 사각형에서 테두리 여백 안쪽만 그린다. 값은 부모 기준 앵커 좌표다.
        private static readonly Rect PreviewScreenRect = new Rect(0f, 0f, 1f, 1f);
        private static readonly Vector2 PreviewFrameMin = new Vector2(0.02f, 0.03f);
        private static readonly Vector2 PreviewFrameMax = new Vector2(0.98f, 0.97f);
        private const float BoundaryHalfThicknessX = 0.005f;
        private const float BoundaryHalfThicknessY = 0.008f;

        [Header("Direction")]
        [SerializeField] private Button leftRightButton;
        [SerializeField] private Button topBottomButton;

        [Header("Shield Position")]
        [SerializeField] private Button firstRegionButton;
        [SerializeField] private Button secondRegionButton;
        [SerializeField] private TMP_Text firstRegionButtonText;
        [SerializeField] private TMP_Text secondRegionButtonText;

        [Header("Shield Ratio")]
        [SerializeField] private Slider ratioSlider;
        [SerializeField] private TMP_Text ratioValueText;

        [Header("Preview")]
        [SerializeField] private RectTransform firstRegion;
        [SerializeField] private RectTransform secondRegion;
        [SerializeField] private RectTransform boundaryLine;
        [SerializeField] private TMP_Text firstRegionText;
        [SerializeField] private TMP_Text secondRegionText;

        [Header("Actions")]
        [SerializeField] private Button resetButton;
        [SerializeField] private Button applyButton;

        private SplitMode draftSplitMode;
        private float draftShieldRatio = DefaultShieldRatio;
        private bool draftIsInverted;
        private bool listenersRegistered;

        private void Awake()
        {
            RegisterListeners();
        }

        private void OnEnable()
        {
            LoadSavedSettings();
        }

        private void OnDestroy()
        {
            UnregisterListeners();
        }

        /// <summary>에디터 도구가 만든 버튼, 슬라이더, 미리보기 참조를 패널에 연결한다.</summary>
        public void Configure(
            Button leftRight,
            Button topBottom,
            Button firstPosition,
            Button secondPosition,
            Slider shieldRatioSlider,
            TMP_Text ratioText,
            RectTransform previewFirst,
            RectTransform previewSecond,
            RectTransform previewBoundary,
            TMP_Text previewFirstText,
            TMP_Text previewSecondText,
            Button reset,
            Button apply)
        {
            leftRightButton = leftRight;
            topBottomButton = topBottom;
            firstRegionButton = firstPosition;
            secondRegionButton = secondPosition;
            firstRegionButtonText = firstPosition != null
                ? firstPosition.GetComponentInChildren<TMP_Text>(true)
                : null;
            secondRegionButtonText = secondPosition != null
                ? secondPosition.GetComponentInChildren<TMP_Text>(true)
                : null;
            ratioSlider = shieldRatioSlider;
            ratioValueText = ratioText;
            firstRegion = previewFirst;
            secondRegion = previewSecond;
            boundaryLine = previewBoundary;
            firstRegionText = previewFirstText;
            secondRegionText = previewSecondText;
            resetButton = reset;
            applyButton = apply;
        }

        private void RegisterListeners()
        {
            if (listenersRegistered)
            {
                return;
            }

            leftRightButton?.onClick.AddListener(SelectLeftRight);
            topBottomButton?.onClick.AddListener(SelectTopBottom);
            firstRegionButton?.onClick.AddListener(SelectFirstRegion);
            secondRegionButton?.onClick.AddListener(SelectSecondRegion);
            ratioSlider?.onValueChanged.AddListener(SetShieldRatio);
            resetButton?.onClick.AddListener(ResetDraft);
            applyButton?.onClick.AddListener(ApplyDraft);
            listenersRegistered = true;
        }

        private void UnregisterListeners()
        {
            if (!listenersRegistered)
            {
                return;
            }

            leftRightButton?.onClick.RemoveListener(SelectLeftRight);
            topBottomButton?.onClick.RemoveListener(SelectTopBottom);
            firstRegionButton?.onClick.RemoveListener(SelectFirstRegion);
            secondRegionButton?.onClick.RemoveListener(SelectSecondRegion);
            ratioSlider?.onValueChanged.RemoveListener(SetShieldRatio);
            resetButton?.onClick.RemoveListener(ResetDraft);
            applyButton?.onClick.RemoveListener(ApplyDraft);
            listenersRegistered = false;
        }

        private void LoadSavedSettings()
        {
            if (!GameSettingsManager.TryGetInstance(out GameSettingsManager settingsManager))
            {
                return;
            }

            InputSettings settings = settingsManager.Input;
            draftSplitMode = settings.splitMode;
            draftIsInverted = settings.isInverted;
            draftShieldRatio = InputSettings.ClampSelectableSplitRatio(
                CombatInputRegions.DefendRatioFromSplit(settings.splitRatio, draftIsInverted));
            RefreshView();
        }

        private void SelectLeftRight()
        {
            draftSplitMode = SplitMode.LeftRight;
            RefreshView();
        }

        private void SelectTopBottom()
        {
            draftSplitMode = SplitMode.TopBottom;
            RefreshView();
        }

        private void SelectFirstRegion()
        {
            draftIsInverted = false;
            RefreshView();
        }

        private void SelectSecondRegion()
        {
            draftIsInverted = true;
            RefreshView();
        }

        private void SetShieldRatio(float value)
        {
            draftShieldRatio = InputSettings.ClampSelectableSplitRatio(value);
            RefreshView(updateSlider: false);
        }

        private void ResetDraft()
        {
            draftSplitMode = SplitMode.LeftRight;
            draftShieldRatio = DefaultShieldRatio;
            draftIsInverted = false;
            RefreshView();
        }

        private void ApplyDraft()
        {
            if (!GameSettingsManager.TryGetInstance(out GameSettingsManager settingsManager))
            {
                Debug.LogWarning("[Input Settings UI] GameSettingsManager를 찾지 못해 적용하지 못했습니다.");
                return;
            }

            settingsManager.SetInputLayout(
                draftSplitMode,
                CombatInputRegions.SplitRatioFromDefend(draftShieldRatio, draftIsInverted),
                draftIsInverted);
            settingsManager.SaveInputSettings();
        }

        private void RefreshView(bool updateSlider = true)
        {
            if (updateSlider && ratioSlider != null)
            {
                ratioSlider.SetValueWithoutNotify(draftShieldRatio);
            }

            if (ratioValueText != null)
            {
                ratioValueText.text = $"{Mathf.RoundToInt(draftShieldRatio * 100f)}%";
            }

            bool isLeftRight = draftSplitMode == SplitMode.LeftRight;
            if (firstRegionButtonText != null)
            {
                firstRegionButtonText.text = isLeftRight ? "왼쪽" : "아래";
            }

            if (secondRegionButtonText != null)
            {
                secondRegionButtonText.text = isLeftRight ? "오른쪽" : "위";
            }

            SetButtonSelected(leftRightButton, isLeftRight);
            SetButtonSelected(topBottomButton, !isLeftRight);
            SetButtonSelected(firstRegionButton, !draftIsInverted);
            SetButtonSelected(secondRegionButton, draftIsInverted);
            RefreshPreview();
        }

        private void RefreshPreview()
        {
            if (firstRegion == null || secondRegion == null || boundaryLine == null)
            {
                return;
            }

            RectSplitAxis axis = CombatInputRegions.AxisOf(draftSplitMode);
            float splitRatio = InputSettings.SanitizeSplitRatio(
                CombatInputRegions.SplitRatioFromDefend(draftShieldRatio, draftIsInverted));

            CombatInputRegions.GetRects(
                PreviewScreenRect,
                axis,
                splitRatio,
                draftIsInverted,
                out Rect shieldRect,
                out Rect attackRect);

            // 미리보기 오브젝트는 첫 쪽과 둘째 쪽 자리에 고정이고, 방패가 어느 쪽인지에 따라 맡는 영역과 글자가 바뀐다.
            SetRegionInFrame(draftIsInverted ? secondRegion : firstRegion, shieldRect);
            SetRegionInFrame(draftIsInverted ? firstRegion : secondRegion, attackRect);
            SetBoundaryLine(axis, RectSplit.Boundary(PreviewScreenRect, axis, splitRatio));

            TMP_Text shieldText = draftIsInverted ? secondRegionText : firstRegionText;
            TMP_Text attackText = draftIsInverted ? firstRegionText : secondRegionText;

            if (shieldText != null)
            {
                shieldText.text = "방패";
            }

            if (attackText != null)
            {
                attackText.text = "공격";
            }
        }

        private void SetBoundaryLine(RectSplitAxis axis, float boundary)
        {
            Vector2 lineMin = PreviewFrameMin;
            Vector2 lineMax = PreviewFrameMax;

            if (axis == RectSplitAxis.X)
            {
                lineMin.x = boundary - BoundaryHalfThicknessX;
                lineMax.x = boundary + BoundaryHalfThicknessX;
            }
            else
            {
                lineMin.y = boundary - BoundaryHalfThicknessY;
                lineMax.y = boundary + BoundaryHalfThicknessY;
            }

            SetAnchors(boundaryLine, lineMin, lineMax);
        }

        private static void SetRegionInFrame(RectTransform rect, Rect region)
        {
            SetAnchors(
                rect,
                Vector2.Max(region.min, PreviewFrameMin),
                Vector2.Min(region.max, PreviewFrameMax));
        }

        private static void SetAnchors(
            RectTransform rect,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }

        private static void SetButtonSelected(Button button, bool selected)
        {
            if (button == null || button.targetGraphic == null)
            {
                return;
            }

            button.targetGraphic.color = selected
                ? new Color(0.72f, 1f, 0.64f, 1f)
                : Color.white;
        }
    }
}
