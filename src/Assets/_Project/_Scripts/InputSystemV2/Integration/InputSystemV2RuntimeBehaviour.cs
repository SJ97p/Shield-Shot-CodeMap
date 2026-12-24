using Shield_Shot.InputSystemV2.Application;
using Shield_Shot.InputSystemV2.Combat.Application;
using Shield_Shot.InputSystemV2.Combat.Domain;
using Shield_Shot.InputSystemV2.Domain;
using Shield_Shot.InputSystemV2.Gestures.Application;
using Shield_Shot.InputSystemV2.Infrastructure;
using UnityEngine;
using Unity.Profiling;

namespace Shield_Shot.InputSystemV2.Integration
{
    /// <summary>V2 입력 처리 흐름을 조립해 무기와 방패에 연결하고 그 수명을 관리한다.</summary>
    [RequireComponent(typeof(UnityPointerInputDriver))]
    public sealed class InputSystemV2RuntimeBehaviour
        : MonoBehaviour
    {
        [Header("Filter")]
        [SerializeField, Min(0f)]
        private float minimumMovementDistance = 5f;

        [Header("Combat Routing")]
        [SerializeField]
        private CombatSplitDirection splitDirection =
            CombatSplitDirection.LeftRight;

        [SerializeField, Range(0.01f, 0.99f)]
        private float splitRatio = 0.5f;

        [SerializeField]
        private bool isInverted;

        [SerializeField]
        private Vector2 referenceResolution =
            new Vector2(1080f, 1920f);

        [Header("Attack Charge")]
        [SerializeField, Range(0f, 1f)]
        private float minimumAimDistanceRatio = 0.05f;

        [SerializeField, Min(0f)]
        private double chargeStartDelay = 0.15d;

        [SerializeField, Min(0.01f)]
        private double fullChargeDuration = 1d;

        [SerializeField, Min(0.001f)]
        private double chargeSignalInterval = 1d / 30d;

        [Header("Gameplay Output")]
        [SerializeField]
        private WeaponAttackInputAdapter weaponAttackInputAdapter;
        [SerializeField]
        private ShieldDefenseInputAdapter shieldDefenseInputAdapter;


        private IPointerFrameSink runtimePipeline;

        private bool externalInputActive;

        private UnityPointerInputDriver driver;

        private PointerStartBlockFilter viewportBlockFilter;
        private PointerStartBlockFilter uiBlockFilter;
        private PointerMovementThresholdFilter movementFilter;
        private PointerMoveCoalescingSink movementCoalescer;

        private CombatPointerRouter combatRouter;
        private RuntimeCombatInputLayoutProvider runtimeLayoutProvider;

        private PointerGestureTracker attackGestureTracker;
        private PointerGestureTracker defenseGestureTracker;

        private AttackGestureInterpreter attackInterpreter;
        private DefenseGestureInterpreter defenseInterpreter;

        private static readonly ProfilerMarker
    AttackTickMarker =
        new ProfilerMarker(
            "Input.V2.AttackTick");

        private void Awake()
        {
            driver =
                GetComponent<UnityPointerInputDriver>();
            driver.enabled = false;
            BuildPipeline();
        }

        private void OnEnable()
        {
            externalInputActive = false;


            if (driver != null)
            {
                driver.enabled = true;
            }
        }

        private void LateUpdate()
        {
            if (attackInterpreter == null)
            {
                return;
            }

            AttackTickMarker.Begin();

            try
            {
                attackInterpreter.Tick();
            }
            finally
            {
                AttackTickMarker.End();
            }
        }

        private void OnDisable()
        {
            /*
             * Driver를 먼저 끄면 활성 입력이 Canceled로 전달된다.
             * 그 이후 각 모듈의 내부 상태를 초기화한다.
             */
            if (driver != null &&
                driver.enabled)
            {
                driver.enabled = false;
            }

            ResetRuntime();
            externalInputActive = false;
        }

        /// <summary>필터, 라우터, 제스처 상태를 비우고 무기와 방패에 걸린 입력을 해제한다.</summary>
        [ContextMenu("Reset Input System V2 Runtime")]
        private void ResetRuntime()
        {
            viewportBlockFilter?.Reset();
            uiBlockFilter?.Reset();
            movementFilter?.Reset();
            movementCoalescer?.Reset();

            combatRouter?.Reset();

            attackGestureTracker?.Reset();
            defenseGestureTracker?.Reset();

            attackInterpreter?.Reset();
            weaponAttackInputAdapter?.ResetInput();
            shieldDefenseInputAdapter?.ResetInput();
        }

        private void BuildPipeline()
        {
            Rect fallbackViewport =
                new Rect(
                    0f,
                    0f,
                    referenceResolution.x,
                    referenceResolution.y);

            IPointerViewportProvider viewportProvider =
                new ScreenPointerViewportProvider(
                    in fallbackViewport);

            /*
             * 조립 전에 ApplyCombatLayout으로 받은 배치가 있으면 그대로 쓰고,
             * 없을 때만 인스펙터 값으로 시작한다.
             */
            if (runtimeLayoutProvider == null)
            {
                CombatInputLayout initialCombatLayout =
                    new CombatInputLayout(
                        splitDirection,
                        splitRatio,
                        isInverted);

                runtimeLayoutProvider =
                    new RuntimeCombatInputLayoutProvider(
                        in initialCombatLayout);
            }

            ICombatInputLayoutProvider layoutProvider =
                runtimeLayoutProvider;

            ICombatInputChannelResolver channelResolver =
                new SplitCombatInputChannelResolver(
                    layoutProvider,
                    viewportProvider);

            AttackChargeSettings chargeSettings =
                new AttackChargeSettings(
                    minimumAimDistanceRatio,
                    chargeStartDelay,
                    fullChargeDuration,
                    chargeSignalInterval);

            IAttackChargeSettingsProvider
                chargeSettingsProvider =
                    new FixedAttackChargeSettingsProvider(
                        in chargeSettings);

            IInputClock inputClock =
                new UnityInputClock();

            IAttackInputSink attackOutput =
                weaponAttackInputAdapter;

            if (attackOutput == null)
            {
                Debug.LogError(
                    "WeaponAttackInputAdapter is not assigned.",
                    this);

                enabled = false;
                return;
            }

            IDefenseInputSink defenseOutput =
                shieldDefenseInputAdapter;

            if (defenseOutput == null)
            {
                Debug.LogError(
                    "ShieldDefenseInputAdapter is not assigned.",
                    this);

                enabled = false;
                return;
            }

            attackInterpreter =
                new AttackGestureInterpreter(
                    chargeSettingsProvider,
                    viewportProvider,
                    inputClock,
                    attackOutput);

            attackGestureTracker =
                new PointerGestureTracker(
                    attackInterpreter);

            defenseInterpreter =
                new DefenseGestureInterpreter(
                    defenseOutput);

            defenseGestureTracker =
                new PointerGestureTracker(
                    defenseInterpreter);

            combatRouter =
                new CombatPointerRouter(
                    channelResolver,
                    attackGestureTracker,
                    defenseGestureTracker);

            movementFilter =
                new PointerMovementThresholdFilter(
                    minimumMovementDistance);

            IPointerSampleSink movementFilteredPipeline =
                new FilteredPointerSink(
                    movementFilter,
                    combatRouter);

            movementCoalescer =
                new PointerMoveCoalescingSink(
                    movementFilteredPipeline);

            IPointerStartBlockPolicy uiBlockPolicy =
                new EventSystemPointerStartBlockPolicy();

            uiBlockFilter =
                new PointerStartBlockFilter(
                    uiBlockPolicy);

            IPointerFrameSink uiFilteredPipeline =
                new FilteredPointerFrameSink(
                    uiBlockFilter,
                    movementCoalescer);

            IPointerStartBlockPolicy viewportBlockPolicy =
                new ViewportPointerStartBlockPolicy(
                    viewportProvider);

            viewportBlockFilter =
                new PointerStartBlockFilter(
                    viewportBlockPolicy);

            runtimePipeline =
                new FilteredPointerFrameSink(
                    viewportBlockFilter,
                    uiFilteredPipeline);

            driver.SetPipeline(
                runtimePipeline);
        }
        /// <summary>실제 입력 수집을 멈추고 초기화한 뒤 외부 샘플을 받는 상태로 바꾼다.</summary>
        public void BeginExternalInput()
        {
            // 조립이 끝까지 가지 못했으면 처리 흐름이 없다.
            if (runtimePipeline == null)
            {
                throw new System.InvalidOperationException(
                    "Input System V2 Runtime is not configured.");
            }

            /*
             * 실제 Unity 입력 수집만 중단한다.
             * Runtime Behaviour는 활성 상태로 남아
             * AttackGestureInterpreter.Tick()을 계속 수행한다.
             */
            if (driver != null &&
                driver.enabled)
            {
                driver.enabled = false;
            }

            ResetRuntime();
            externalInputActive = true;
        }

        /// <summary>외부 샘플 하나를 처리 흐름에 넣으며, 외부 입력 상태가 아니면 예외를 던진다.</summary>
        public void SubmitExternalSample(
            in PointerSample sample)
        {
            if (!externalInputActive)
            {
                throw new System.InvalidOperationException(
                    "BeginExternalInput must be called first.");
            }

            runtimePipeline.Receive(
                in sample);
        }

        /// <summary>외부 입력의 프레임을 마감해 보류된 이동을 내보내며, 외부 상태가 아니면 예외를 던진다.</summary>
        public void CompleteExternalFrame()
        {
            if (!externalInputActive)
            {
                throw new System.InvalidOperationException(
                    "BeginExternalInput must be called first.");
            }

            runtimePipeline.CompleteFrame();
        }

        /// <summary>보류분을 처리하고 초기화해 외부 입력을 끝내며, 실제 입력은 다시 켜지 않는다.</summary>
        public void EndExternalInput()
        {
            if (!externalInputActive)
            {
                return;
            }

            runtimePipeline.CompleteFrame();
            ResetRuntime();

            externalInputActive = false;
        }

        /// <summary>외부 입력 상태를 끝내고 실제 입력 수집을 다시 켠다.</summary>
        public void ResumeLiveInput()
        {
            EndExternalInput();

            if (driver != null)
            {
                driver.enabled = true;
            }
        }

        /// <summary>분할 배치를 이후 입력 판정에 반영하며, 조립 전에 받은 배치는 조립할 때 처음 값이 된다.</summary>
        public void ApplyCombatLayout(
    in CombatInputLayout layout)
        {
            /*
             * 적용된 배치의 원본은 Provider 하나다.
             * Awake 이전에 호출됐다면 Provider를 먼저 만들어 두고,
             * 이후 BuildPipeline이 그것을 그대로 쓴다.
             */
            if (runtimeLayoutProvider == null)
            {
                runtimeLayoutProvider =
                    new RuntimeCombatInputLayoutProvider(
                        in layout);

                return;
            }

            runtimeLayoutProvider.Apply(
                in layout);
        }

        [ContextMenu("Apply Inspector Combat Layout")]
        private void ApplyInspectorCombatLayout()
        {
            var layout =
                new CombatInputLayout(
                    splitDirection,
                    splitRatio,
                    isInverted);

            ApplyCombatLayout(
                in layout);
        }
    }
}
