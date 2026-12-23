Object.assign(nodes, {
  inputV2: system({
    title: "입력 시스템 V2 리팩터링",
    summary: "한 손으로 방패를 돌리고 다른 손으로 조준할 때 작은 흔들림과 반복 갱신을 줄입니다.",
    intent: "터치를 시작한 위치로 공격·방어 역할을 고정하고, 작은 움직임이 조준과 방패까지 전파되지 않게 했습니다. V1을 기준선으로 두고 V2의 동작과 비용을 비교했습니다.",
    issue: "V1의 InputProvider → TouchRouter → GestureAnalyzer → PlayerInputReceiver → Weapon 흐름에서 수집·해석·전달 주기가 프레임에 묶였습니다. 작은 이동과 유지 상태도 GestureUpdate를 반복했고 정책 하나를 바꿔도 여러 계층을 확인해야 했습니다.",
    final: "입력 수집·정책, 필터와 프레임 병합, 영역 판정·전달, 제스처 추적·해석, 무기 연결을 나눴습니다. 입력 Marker 비용은 Windows Development Build에서 76.36%, Galaxy S23+에서 65.83% 줄었습니다.",
    next: "데모에서는 양손 입력을 분리했고, 회전 감도 조정과 빠른 드래그 차징 해제, Network Tick 전송 제한은 남았습니다.",
    classes: ["UnityPointerInputDriver", "PointerMovementThresholdFilter", "PointerMoveCoalescingSink", "CombatPointerRouter", "PointerGestureTracker", "AttackGestureInterpreter", "DefenseGestureInterpreter", "WeaponAttackInputAdapter", "ShieldDefenseInputAdapter", "InputSystemV2RuntimeBehaviour"],
    evidence: [],
    code: [
      code("InputSystemV2/Integration/InputSystemV2RuntimeBehaviour.cs", "BuildPipeline", ["Awake", "BuildPipeline", "ApplyCombatLayout", "ResetRuntime"]),
      code("InputSystemV2/Application/Combat/CombatPointerRouter.cs", "Receive", ["Receive", "Reset"]),
    ],
    graph: `flowchart LR
      source["Unity Pointer Source"] --> filters["Start / Threshold Filters"]
      filters --> coalescer["Frame Move Coalescer"]
      coalescer --> router["Combat Pointer Router"]
      router --> attack["Attack Gesture / Interpreter"]
      router --> defense["Defense Gesture / Interpreter"]
      attack --> weapon["Weapon Adapter"]
      defense --> shield["Shield Adapter"]`,
  }),

  inputV1VsV2: system({
    title: "입력 시스템 V1·V2 설계 비교",
    summary: "막고 쏘는 입력에 같은 드래그를 넣어 기존 V1과 별도로 만든 V2를 비교합니다.",
    intent: "같은 양손 조작을 기준으로 기능 회귀, 입력량과 처리 비용을 비교하도록 V1을 남겼습니다.",
    issue: "입력 API, UI 차단, 영역 설정, 제스처, 차징과 무기 호출이 프레임 이벤트에 묶여 독립적으로 교체하거나 시험하기 어려웠습니다.",
    final: "V1은 TouchRouter 앞에서, V2는 PointerSample 경계에서 같은 12,010개 샘플을 받았습니다. V2는 입력 진입에서 더 처리하고 비용이 큰 반복 갱신을 줄였습니다.",
    next: "데모에서는 로컬 입력을 비교했고, 같은 명령의 Network Tick 전송량과 원격 보간 품질 비교는 남았습니다.",
    classes: ["LegacyInputProvider", "LegacyGestureAnalyzer", "V1BenchmarkInputAdapter", "V2BenchmarkInputAdapter", "InputComparisonBuildRunner"],
    evidence: [],
    code: [
      code("InputSystem/InputProvider.cs", "Update", ["Update", "SimulateMouseAsTouch", "IsUIBlocked"]),
      code("InputSystem/GestureAnalyzer.cs", "Update", ["Update", "ReceiveRawTouch", "OnTouchMoved"]),
      code("Performance/InputComparison/V1BenchmarkInputAdapter.cs", "Receive", ["Receive"]),
      code("Performance/InputComparison/V2BenchmarkInputAdapter.cs", "Receive", ["Receive"]),
    ],
    graph: `flowchart TD
      v1["V1: Frame-driven propagation"] --> repeated["Repeated GestureUpdate"]
      repeated --> consumers["Weapon / UI / VFX / Network"]
      decision["Keep V1 as baseline"] --> v2["Build V2 in parallel"]
      v2 --> filtered["Filter + Coalesce + State Change"]
      filtered --> consumers
      v1 --> benchmark["Same deterministic samples"]
      v2 --> benchmark`,
  }),

  inputBenchmark: system({
    title: "결정론적 입력 성능 검증",
    view: "benchmark-report",
    summary: "조준 드래그를 10초 선형 입력으로 맞춰 워밍업과 10회 측정 뒤 평균·중앙값·P95·최댓값을 수집했습니다.",
    intent: "손으로 끌면 속도와 샘플 수가 달라져 같은 입력량과 실행 조건을 자동으로 재현했습니다. Development Build와 실제 Android 기기에서 확인했습니다.",
    issue: "초기에는 Recorder 순환 버퍼와 무제한 FPS 때문에 오래된 샘플이 유실돼 개선율이 과장될 수 있었습니다. Editor 단일 실행은 초기화와 프레임 변동에도 영향을 받았습니다.",
    final: "60 FPS, VSync 0, 워밍업 1회, 버전별 10회, ProcessSamples Calls 12,010을 고정했습니다. 입력 Marker 비용은 Windows 76.36%, Galaxy S23+ 65.83% 줄어 모바일에서 약 0.395 ms/frame을 확보했습니다.",
    next: "데모에서는 입력 Marker를 측정했고, GC Alloc·전체 Frame Time P99·저사양 Android·Network Tick 전송량은 남았습니다.",
    classes: ["BenchmarkPointerSequencePlayer", "V1BenchmarkInputAdapter", "V2BenchmarkInputAdapter", "InputProfilerRecorderSession", "InputComparisonBatchStatistics", "InputComparisonBuildRunner"],
    evidence: [],
    code: [
      code("Performance/InputComparison/LinearDragBenchmarkSequenceFactory.cs", "Create", ["Create"]),
      code("Performance/InputComparison/InputProfilerRecorderSession.cs", "Start", ["Start", "StopAndCollect"]),
      code("Performance/InputComparison/InputComparisonBuildRunner.cs", "OnEnable", ["OnEnable", "StartBenchmarkWhenReady"]),
    ],
    report: {
      headline: "동일한 입력을 처리했을 때 V2는 얼마나 가벼워졌는가?",
      summary: "V1과 V2에 같은 10초 선형 드래그를 반복 주입하고 ProfilerRecorder로 Input Marker의 누적 실행 비용을 측정했습니다. Editor의 체감 비교가 아니라 Windows Development Build와 Galaxy S23+ 실제 기기 결과를 핵심 근거로 사용했습니다.",
      steps: [
        { title: "시나리오 생성", description: "10초 동안 초당 120개의 동일한 선형 드래그 샘플을 생성" },
        { title: "V1 워밍업", description: "초기화와 JIT 영향을 줄이기 위해 결과에서 제외할 1회 실행" },
        { title: "V1 10회", description: "동일 샘플을 V1 Adapter에 주입하고 Marker 통계를 기록" },
        { title: "V2 10회", description: "같은 샘플을 V2 경계에 주입해 같은 조건으로 측정" },
        { title: "JSON 저장", description: "기기 정보와 평균·중앙값·P95·최댓값을 파일로 보존" },
      ],
      conditions: ["60 FPS", "VSync 0", "Warmup 1회", "Measured 10회", "10초 / Run", "120 Samples/s", "ProcessSamples 12,010 Calls", "Development Build"],
      devices: [
        {
          name: "Windows Development Build", context: "Ryzen 9 9950X · Unity 6000.3.6f1",
          change: 76.3569,
          v1: { average: 100.1458, median: 100.2809, p95: 102.2201, max: 102.3660 },
          v2: { average: 23.6776, median: 23.6906, p95: 24.4077, max: 24.7680 },
          markers: [
            { version: "V1", name: "Input.V1.GestureUpdate", calls: 5990, average: 95.5710 },
            { version: "V1", name: "Input.V1.ProcessSamples", calls: 12010, average: 4.5748 },
            { version: "V2", name: "Input.V2.AttackTick", calls: 6011, average: 2.9677 },
            { version: "V2", name: "Input.V2.CompleteFrame", calls: 6001, average: 14.4786 },
            { version: "V2", name: "Input.V2.ProcessSamples", calls: 12010, average: 6.2313 },
          ],
        },
        {
          name: "Galaxy S23+", context: "Android 15 · Adreno 740 · Unity 6000.3.6f1",
          change: 65.8349,
          v1: { average: 360.2023, median: 361.2721, p95: 364.5108, max: 364.8852 },
          v2: { average: 123.0634, median: 122.8111, p95: 125.6213, max: 126.8343 },
          markers: [
            { version: "V1", name: "Input.V1.GestureUpdate", calls: 5990, average: 334.4606 },
            { version: "V1", name: "Input.V1.ProcessSamples", calls: 12010, average: 25.7417 },
            { version: "V2", name: "Input.V2.AttackTick", calls: 6010, average: 15.6662 },
            { version: "V2", name: "Input.V2.CompleteFrame", calls: 6000, average: 72.9281 },
            { version: "V2", name: "Input.V2.ProcessSamples", calls: 12010, average: 34.4691 },
          ],
        },
      ],
      interpretation: "이 결과는 게임 전체 Frame Time이나 FPS가 65~76% 개선되었다는 의미가 아닙니다. 동일 시나리오에서 측정 대상으로 지정한 Input Marker의 누적 실행 비용이 감소했다는 뜻입니다. Galaxy S23+에서 V2 ProcessSamples 자체는 V1보다 약 33.9% 증가했지만, 이후 단계의 반복 갱신 비용을 줄여 전체 Marker 합계는 65.83% 감소했습니다.",
      links: [
        { label: "Windows 원본 JSON", href: "docs/data/input-benchmark/windows-development-build.json" },
        { label: "Galaxy S23+ 원본 JSON", href: "docs/data/input-benchmark/galaxy-s23-plus.json" },
        { label: "상세 측정 문서", href: "docs/systems/input-system-v2-benchmark.md" },
      ],
    },
    graph: `flowchart LR
      scenario["10 sec / 120 samples per sec"] --> v1warm["V1 Warmup"]
      v1warm --> v1runs["V1 x 10"]
      v1runs --> v2warm["V2 Warmup"]
      v2warm --> v2runs["V2 x 10"]
      v2runs --> stats["Avg / Median / P95 / Max"]
      stats --> json["Device + Result JSON"]`,
  }),

  UnityPointerInputDriver: cls({
    title: "UnityPointerInputDriver",
    summary: "손가락과 마우스 입력을 양손 조작 흐름으로 전달합니다.",
    intent: "Unity 수집 주기와 공격·방어 해석을 분리합니다.",
    issue: "아래 단계가 EnhancedTouch와 마우스에 의존하면 합성 입력으로 바꿔 시험하기 어렵습니다.",
    final: "PointerSample을 전달하고 CompleteFrame으로 프레임을 마칩니다.",
    next: "데모에서는 터치·마우스를 썼고, 다른 IPointerSource 구현은 남았습니다.",
    classes: ["PointerMovementThresholdFilter", "InputSystemV2RuntimeBehaviour"], evidence: [],
    code: [code("InputSystemV2/Infrastructure/UnityPointerInputDriver.cs", "SetPipeline", ["SetPipeline", "OnEnable", "OnDisable", "Update"])],
    members: [
      { sig: "-ICancelablePointerSource source", desc: "화면 터치와 마우스 조작을 읽고 필요할 때 진행 중인 입력을 취소하는 입력원입니다." },
      { sig: "-IPointerFrameSink pipeline", desc: "매 프레임 읽은 입력과 프레임 완료 신호를 받을 처리 경로입니다." },
      { sig: "+SetPipeline(pointerPipeline)", desc: "읽어 들인 포인터 입력과 프레임 완료 신호를 전달할 경로를 연결합니다." },
      { sig: "-Update()", desc: "입력원에서 이번 프레임의 포인터 상태를 읽고 처리 경로에 프레임 완료를 알립니다." },
      { sig: "-CancelActiveInput()", desc: "진행 중인 포인터 조작의 취소를 전달하고 처리 경로에 프레임 완료를 알립니다." },
    ],
    links: ["PointerMovementThresholdFilter", "InputSystemV2RuntimeBehaviour"],
  }),

  PointerMovementThresholdFilter: cls({
    title: "PointerMovementThresholdFilter",
    summary: "손떨림만큼 작은 움직임은 조준과 방패에 전달하지 않습니다.",
    intent: "미세 이동이 양손 조작의 후속 처리까지 이어지지 않게 합니다.",
    issue: "모든 이동을 넘기면 의미 있는 변화 없이 호출이 늘어납니다.",
    final: "마지막 허용 위치로 이동을 거르고 시작·종료·취소는 보존합니다.",
    next: "데모에서는 거리로 걸렀고, 기기 DPI별 기준은 남았습니다.",
    classes: ["PointerMoveCoalescingSink", "CombatPointerRouter"], evidence: [],
    code: [code("InputSystemV2/Application/Pointer/PointerMovementThresholdFilter.cs", "Accept", ["Accept", "Reset"])],
    members: [
      { sig: "-float minimumDistanceSquared", desc: "이동량을 제곱 거리로 비교해 작은 포인터 흔들림을 걸러낼 기준입니다." },
      { sig: "+Accept(sample) bool", desc: "포인터 단계에 따라 입력 수락 여부를 정하고 이동은 거리 기준으로 걸러냅니다." },
      { sig: "-AcceptMovement(key, currentPosition) bool", desc: "마지막으로 통과한 위치에서 충분히 이동했을 때 새 위치를 저장하고 입력을 통과시킵니다." },
      { sig: "+Reset()", desc: "포인터마다 저장했던 기준 위치를 모두 비워 다음 입력을 새로 추적합니다." },
    ],
    links: ["PointerMoveCoalescingSink", "CombatPointerRouter"],
  }),

  PointerMoveCoalescingSink: cls({
    title: "PointerMoveCoalescingSink",
    summary: "한 프레임의 조준·방패 이동은 손가락마다 마지막 위치로 묶습니다.",
    intent: "터치 수집 빈도와 양손 조작 갱신 빈도를 분리합니다.",
    issue: "고주사율 장치의 모든 중간 좌표를 조작에 반영할 필요는 없습니다.",
    final: "시작·종료는 즉시 넘기고, 마지막 이동은 그 직전이나 CompleteFrame에 넘깁니다.",
    next: "데모에서는 로컬 이동을 병합했고, 네트워크 상태 병합은 남았습니다.",
    classes: ["CombatPointerRouter"], evidence: [],
    code: [code("InputSystemV2/Application/Pointer/PointerMoveCoalescingSink.cs", "CompleteFrame", ["Receive", "CompleteFrame", "Reset"])],
    members: [
      { sig: "-IPointerSampleSink next", desc: "한 프레임에 모은 포인터 이동과 시작·종료 같은 입력을 전달할 다음 처리 단계입니다." },
      { sig: "+Receive(sample)", desc: "이동은 포인터별 최신 값으로 덮어쓰고 다른 단계는 대기 중인 이동부터 전달합니다." },
      { sig: "+CompleteFrame()", desc: "프레임이 끝나면 포인터별 마지막 이동을 다음 단계에 전달하고 대기 목록을 비웁니다." },
      { sig: "+Reset()", desc: "아직 다음 단계에 전달하지 않은 이동을 모두 지워 이번 입력을 초기화합니다." },
      { sig: "-FlushMovement(key)", desc: "지정한 포인터의 최신 이동이 보류돼 있으면 꺼내 즉시 다음 단계에 전달합니다." },
    ],
    links: ["CombatPointerRouter"],
  }),

  CombatPointerRouter: cls({
    title: "CombatPointerRouter",
    summary: "손가락을 댄 위치로 공격과 방어의 역할을 정합니다.",
    intent: "시작 위치로 역할을 정하고 손을 뗄 때까지 유지합니다.",
    issue: "라우터가 좌우·상하 영역도 계산하면 배치를 바꿀 때 전달 코드도 바뀝니다.",
    final: "ICombatInputChannelResolver에 영역 판정을 맡기고 활성 입력의 역할만 추적합니다.",
    next: "데모에서는 공격·방어를 나눴고, 추가 행동 영역은 남았습니다.",
    classes: ["PointerGestureTracker", "AttackGestureInterpreter", "DefenseGestureInterpreter"], evidence: [],
    code: [code("InputSystemV2/Application/Combat/CombatPointerRouter.cs", "Receive", ["Receive", "Reset"])],
    members: [
      { sig: "-IPointerSampleSink attackSink", desc: "공격 영역에서 시작한 포인터 조작이 전달되는 입력 처리 경로입니다." },
      { sig: "-IPointerSampleSink defenseSink", desc: "방어 영역에서 시작한 포인터 조작이 전달되는 입력 처리 경로입니다." },
      { sig: "+Receive(sample)", desc: "첫 입력에서 공격과 방어를 결정하고 해당 포인터가 끝날 때까지 같은 경로로 보냅니다." },
      { sig: "-Route(channel, sample)", desc: "해당 포인터의 공격 또는 방어 구분에 따라 알맞은 처리 경로에 입력을 전달합니다." },
      { sig: "+Reset()", desc: "포인터마다 지정했던 공격 또는 방어 경로를 모두 비웁니다." },
    ],
    links: ["PointerGestureTracker", "AttackGestureInterpreter", "DefenseGestureInterpreter"],
  }),

  PointerGestureTracker: cls({
    title: "PointerGestureTracker",
    summary: "손을 대고 움직이고 떼는 흐름을 공격과 방어가 함께 씁니다.",
    intent: "차징이나 방패 동작과 입력 상태 추적을 분리합니다.",
    issue: "추적과 차징·방패 해석을 한곳에서 하면 조작 규칙이 얽힙니다.",
    final: "시작·변경·완료·취소를 만들고 조작 의미는 각 해석기에 맡깁니다.",
    next: "데모에서는 손가락별로 추적했고, 여러 손가락을 묶는 제스처는 남았습니다.",
    classes: ["AttackGestureInterpreter", "DefenseGestureInterpreter"], evidence: [],
    code: [code("InputSystemV2/Application/Gesture/PointerGestureTracker.cs", "Receive", ["Receive", "Reset"])],
    members: [
      { sig: "-IPointerGestureSink next", desc: "포인터 입력을 변환한 시작·변경·완료·취소 조작이 전달되는 다음 단계입니다." },
      { sig: "+Receive(sample)", desc: "포인터 입력 단계를 판별해 조작 추적을 시작하거나 변경하고 종료 또는 취소합니다." },
      { sig: "-Begin(key, sample)", desc: "포인터를 누른 위치와 시간을 기록하고 조작 시작을 다음 단계에 알립니다." },
      { sig: "-Change(key, sample)", desc: "추적 중인 포인터의 이전 위치와 새 위치를 전달하고 현재 위치를 갱신합니다." },
      { sig: "-End(key, finalPhase, sample)", desc: "포인터 추적 정보를 지우고 조작이 완료됐거나 취소됐음을 다음 단계에 알립니다." },
      { sig: "+Reset()", desc: "진행 중인 포인터의 조작 추적 기록을 모두 비웁니다." },
    ],
    links: ["AttackGestureInterpreter", "DefenseGestureInterpreter"],
  }),

  AttackGestureInterpreter: cls({
    title: "AttackGestureInterpreter",
    summary: "공격 쪽 손동작을 조준·차징·해제·취소로 바꿉니다.",
    intent: "차징 시간 규칙을 WeaponBase와 분리합니다.",
    issue: "무기가 입력 시간과 임계값을 직접 알면 입력 장치와 무기 규칙이 얽힙니다.",
    final: "IInputClock과 AttackChargeSettings로 AttackInputSample을 출력합니다.",
    next: "데모에서는 시간으로 차징했고, 빠른 드래그의 차징 해제는 남았습니다.",
    classes: ["WeaponAttackInputAdapter"], evidence: [],
    code: [code("InputSystemV2/Application/Combat/AttackGestureInterpreter.cs", "Receive", ["Receive", "Tick", "Reset"])],
    members: [
      { sig: "+Receive(gesture)", desc: "포인터 조작 단계에 따라 공격 조준을 시작하거나 갱신하고 해제 또는 취소를 처리합니다." },
      { sig: "+Tick()", desc: "포인터가 움직이지 않아도 시간을 기준으로 차징을 갱신하고 필요한 상태를 전달합니다." },
      { sig: "-EvaluateCharge(attack, timestamp) bool", desc: "현재 시각과 공격 입력의 거리 조건을 기준으로 차징 상태와 진행도를 다시 계산합니다." },
      { sig: "-End(gesture, finalPhase)", desc: "마지막 조준과 차징 상태를 반영해 공격 해제 또는 취소를 전달하고 추적 기록을 지웁니다." },
      { sig: "+Reset()", desc: "진행 중인 공격 조작 기록을 비워 다음 입력부터 새로 추적합니다." },
    ],
    links: ["WeaponAttackInputAdapter"],
  }),

  DefenseGestureInterpreter: cls({
    title: "DefenseGestureInterpreter",
    summary: "방어 쪽 손동작을 시작·방향 변경·해제·취소로 바꿉니다.",
    intent: "방패 회전과 손가락 상태 해석을 분리합니다.",
    issue: "방패가 원시 터치를 받으면 검사와 감도 조정이 어려워집니다.",
    final: "DefenseInputSample을 보내고 궤도 회전은 연결 단계에 맡깁니다.",
    next: "데모에서는 방어 방향을 해석했고, 감도·급변 제어는 남았습니다.",
    classes: ["ShieldDefenseInputAdapter"], evidence: [],
    code: [code("InputSystemV2/Application/Combat/DefenseGestureInterpreter.cs", "Receive", ["Receive"])],
    members: [
      { sig: "-IDefenseInputSink next", desc: "방어를 시작하고 방향을 적용하거나 종료하도록 방어 명령을 전달할 다음 단계입니다." },
      { sig: "+DefenseGestureInterpreter(next)", desc: "변환한 방어 명령을 받을 다음 처리 단계를 연결합니다." },
      { sig: "+Receive(gesture)", desc: "시작점과 현재 위치 및 변위를 조작 단계와 함께 방어 입력으로 전달합니다." },
      { sig: "-ConvertPhase(phase) DefenseInputPhase", desc: "포인터 시작·변경·완료·취소를 대응하는 방어 입력 단계로 변환합니다." },
    ],
    links: ["ShieldDefenseInputAdapter"],
  }),

  WeaponAttackInputAdapter: cls({
    title: "WeaponAttackInputAdapter",
    summary: "조준과 차징 명령을 지금 든 무기의 WeaponBase에 전달합니다.",
    intent: "무기가 바뀌어도 공격 입력 해석은 같은 규격을 씁니다.",
    issue: "해석기가 WeaponManager에 직접 기대면 무기 변경이 입력 핵심에 영향을 줍니다.",
    final: "IAttackInputSink에서 현재 무기를 잡아 기존 입력 형식으로 바꿉니다.",
    next: "데모에서는 기존 무기 입력을 연결했고, 별도 출력 방식은 남았습니다.",
    classes: ["InputSystemV2RuntimeBehaviour"], evidence: [],
    code: [code("InputSystemV2/Integration/WeaponAttackInputAdapter.cs", "Receive", ["Receive", "Begin", "ApplyState", "Release", "Cancel"])],
    members: [
      { sig: "+Receive(sample)", desc: "공격 입력 단계를 판별해 조준 시작, 조작 상태 반영, 공격 해제 또는 취소를 처리합니다." },
      { sig: "-Begin(sample)", desc: "현재 무기를 찾아 이번 공격 조작의 시작 시점을 기록하고 초기 상태를 적용합니다." },
      { sig: "-ApplyState(sample)", desc: "진행 중인 공격의 조준 방향과 차징 진행도를 무기의 기존 입력 처리에 반영합니다." },
      { sig: "-Release(sample)", desc: "마지막 조준과 차징을 반영하고 발사 조건을 충족하면 무기에 입력 해제를 전달합니다." },
      { sig: "-Cancel(pointer)", desc: "취소된 포인터의 공격 추적을 끝내고 연결된 무기 상태를 정리합니다." },
      { sig: "+ResetInput()", desc: "진행 중인 공격에 연결된 무기를 비활성화하고 모든 입력 추적 기록을 비웁니다." },
    ],
    links: ["InputSystemV2RuntimeBehaviour"],
  }),

  ShieldDefenseInputAdapter: cls({
    title: "ShieldDefenseInputAdapter",
    summary: "방어 방향을 현재 든 방패의 궤도 회전으로 연결합니다.",
    intent: "방패 장착과 방어 입력 해석을 따로 관리합니다.",
    issue: "입력 코드가 방패 생성까지 알면 WeaponManager에 강하게 묶입니다.",
    final: "CurrentShield의 OrbitController로 DefenseInputSample을 회전 호출에 연결합니다.",
    next: "데모에서는 방어 입력을 회전에 연결했고, 감도 설정은 남았습니다.",
    classes: ["InputSystemV2RuntimeBehaviour"], evidence: [],
    code: [code("InputSystemV2/Integration/ShieldDefenseInputAdapter.cs", "Receive", ["Receive", "Begin", "ApplyDirection", "End"])],
    members: [
      { sig: "-ShieldOrbitController activeOrbitController", desc: "현재 방어 포인터에 연결돼 방향 변경과 회전 해제를 수행할 방패의 회전 제어기입니다." },
      { sig: "+Receive(sample)", desc: "방어 입력 단계에 따라 방패 조작을 시작하고 방향을 반영하거나 회전을 끝냅니다." },
      { sig: "-Begin(sample)", desc: "현재 방패에 조작을 연결하고 시작 방향이 유효하면 곧바로 적용합니다." },
      { sig: "-ApplyDirection(sample)", desc: "현재 방어 포인터의 유효한 방향을 방패 궤도 회전에 반영합니다." },
      { sig: "-End(pointer)", desc: "현재 방어를 조작하는 포인터의 종료나 취소가 들어오면 방패 조작을 초기화합니다." },
      { sig: "+ResetInput()", desc: "방패의 회전 정지를 요청하고 연결된 회전 제어기와 포인터 추적 상태를 비웁니다." },
    ],
    links: ["InputSystemV2RuntimeBehaviour"],
  }),

  InputSystemV2RuntimeBehaviour: cls({
    title: "InputSystemV2RuntimeBehaviour",
    summary: "조준과 방패를 움직이는 입력 단계를 조립하고 실행 상태를 관리합니다.",
    intent: "양손 입력을 한곳에서 연결하고 처리 규칙은 각 단계에 맡깁니다.",
    issue: "초기에는 진단을 끄면 무기 조작까지 멈췄습니다.",
    final: "실행 흐름을 분리하고 진단과 측정에는 관찰·외부 입력만 맡겼습니다.",
    next: "데모에서는 입력을 독립 실행했고, 씬 참조 자동 연결은 남았습니다.",
    classes: ["UnityPointerInputDriver", "WeaponAttackInputAdapter", "ShieldDefenseInputAdapter"], evidence: [],
    code: [code("InputSystemV2/Integration/InputSystemV2RuntimeBehaviour.cs", "BuildPipeline", ["Awake", "BuildPipeline", "ApplyCombatLayout", "ResetRuntime"])],
    members: [
      { sig: "-IPointerFrameSink runtimePipeline", desc: "포인터 입력과 프레임 완료를 전달하고 초기화할 수 있는 V2 입력 처리 경로입니다." },
      { sig: "-BuildPipeline()", desc: "입력 차단과 이동 필터, 프레임 병합, 공격·방어 해석 및 어댑터를 순서대로 연결합니다." },
      { sig: "+ApplyCombatLayout(layout)", desc: "공격과 방어를 나누는 새 화면 배치를 적용하고 변경 시 기존 입력을 정리합니다." },
      { sig: "+ResetRuntime()", desc: "입력 필터, 병합기, 조작 추적기와 장비 입력의 진행 상태를 초기화합니다." },
      { sig: "+BeginExternalInput()", desc: "실시간 입력을 중단하고 벤치마크 등의 외부 입력을 받을 준비를 합니다." },
      { sig: "+SubmitExternalSample(sample)", desc: "외부 입력 모드에서 가져온 포인터 샘플을 같은 V2 처리 경로에 투입합니다." },
      { sig: "+CompleteExternalFrame()", desc: "외부 입력의 프레임이 끝나면 대기 중인 이동을 전달하고 공격 차징을 갱신합니다." },
    ],
    links: ["UnityPointerInputDriver", "WeaponAttackInputAdapter", "ShieldDefenseInputAdapter"],
  }),

  LegacyInputProvider: cls({
    title: "LegacyInputProvider",
    summary: "기존 양손 조작은 터치와 마우스를 읽어 TouchRouter에 넘깁니다.",
    intent: "막고 쏘는 조작을 V2와 비교할 기준으로 사용합니다.",
    issue: "입력 수집과 게임 처리 주기가 프레임 이벤트에 묶였습니다.",
    final: "기존 코드를 두고 측정용 연결부로 같은 입력을 주입했습니다.",
    next: "데모에서는 비교 기준으로 썼고, 제품 씬에서의 비활성화는 남았습니다.",
    classes: ["LegacyGestureAnalyzer", "V1BenchmarkInputAdapter"], evidence: [],
    code: [code("InputSystem/InputProvider.cs", "Update", ["Update", "SimulateMouseAsTouch", "IsUIBlocked"])],
    members: [
      { sig: "-TouchRouter touchRouter", desc: "V1에서 터치와 마우스로 만든 입력을 화면 영역에 따라 전달하는 라우터입니다." },
      { sig: "-Update()", desc: "활성 터치를 매 프레임 읽어 라우터에 전달하고 마우스 입력도 터치처럼 처리합니다." },
      { sig: "-SimulateMouseAsTouch()", desc: "마우스 버튼 조작을 터치 단계로 바꿔 기존 터치 입력 경로에 전달합니다." },
      { sig: "-IsUIBlocked(pointerId) bool", desc: "해당 포인터가 사용자 인터페이스에 걸려 게임 입력을 막아야 하는지 확인합니다." },
    ],
    links: ["LegacyGestureAnalyzer", "V1BenchmarkInputAdapter"],
  }),

  LegacyGestureAnalyzer: cls({
    title: "LegacyGestureAnalyzer",
    summary: "기존 조작은 손을 대고 있는 동안 매 프레임 입력을 갱신합니다.",
    intent: "양손 조작의 반복 처리 비용을 비교할 기준입니다.",
    issue: "동작이 이어지면 작은 변화에도 GestureUpdate 비용이 누적됩니다.",
    final: "공통 추적과 공격·방어 해석을 V2에서 분리했습니다.",
    next: "데모에서는 V1을 비교·복구 기준으로 남겼습니다.",
    classes: ["AttackGestureInterpreter", "DefenseGestureInterpreter"], evidence: [],
    code: [code("InputSystem/GestureAnalyzer.cs", "Update", ["Update", "ReceiveRawTouch", "OnTouchMoved"])],
    members: [
      { sig: "+ReceiveRawTouch(fingerId, touchPos, phase)", desc: "터치 단계마다 추적을 시작하고 이동 위치를 갱신하거나 종료합니다." },
      { sig: "-Update()", desc: "매 프레임 추적 중인 터치의 조작 상태를 확인하고 지속 입력 이벤트를 발생시킵니다." },
      { sig: "-OnTouchMoved(fingerId, pos)", desc: "해당 손가락의 위치와 이동 거리를 갱신하고 드래그와 차징 판정에 반영합니다." },
      { sig: "+Action~InputContext~ OnInputStay", desc: "누르고 있는 동안 이동과 차징 상태를 담은 입력을 매 프레임 구독자에게 전달합니다." },
      { sig: "+ResetTracking(notifyCancellation)", desc: "추적 중인 터치를 모두 지우고 요청 시 취소 이벤트를 보내 연결된 조작을 정리합니다." },
    ],
    links: ["AttackGestureInterpreter", "DefenseGestureInterpreter"],
  }),

  V1BenchmarkInputAdapter: cls({
    title: "V1BenchmarkInputAdapter", summary: "같은 조준 드래그를 기존 V1 입력에 넣습니다.",
    intent: "기존 V1 코드 수정 없이 동일 입력을 주입합니다.", issue: "EnhancedTouch 객체를 만들면 비교 도구가 Unity 입력 구현에 묶입니다.",
    final: "필수 입력만 추려 TouchRouter로 전달합니다.", next: "데모에서는 V1의 회귀 비교에 사용했습니다.",
    classes: ["V2BenchmarkInputAdapter", "InputComparisonBuildRunner"], evidence: [],
    code: [code("Performance/InputComparison/V1BenchmarkInputAdapter.cs", "Receive", ["Receive"])],
    members: [
      { sig: "+BeginSequence(viewportSize, startTimestamp)", desc: "측정용 화면 크기를 적용하고 실시간 입력을 끈 뒤 기존 조작을 초기화합니다." },
      { sig: "+Receive(sample)", desc: "공통 측정 샘플을 V1 화면 좌표와 터치 단계로 바꿔 기존 라우터에 넘깁니다." },
      { sig: "+EndSequence()", desc: "측정 시퀀스가 종료되면 V1 입력의 추적 상태를 비우고 샘플 처리를 끝냅니다." },
      { sig: "+ResumeLiveInput()", desc: "측정 중 비활성화한 V1 실시간 입력을 다시 켭니다." },
    ],
    links: ["V2BenchmarkInputAdapter", "InputComparisonBuildRunner"],
  }),

  V2BenchmarkInputAdapter: cls({
    title: "V2BenchmarkInputAdapter", summary: "같은 조준 드래그를 V2의 PointerSample로 바꿉니다.",
    intent: "수집 경로를 바꿔도 조작 해석이 유지되는지 확인합니다.", issue: "실제 입력과 합성 입력이 겹치면 측정값이 달라집니다.",
    final: "측정 중에는 외부 입력을 쓰고 종료하면 실제 입력으로 복구합니다.", next: "데모에서는 합성 입력을 주입했고, 실제 기기 입력 기록 재생은 남았습니다.",
    classes: ["V1BenchmarkInputAdapter", "InputComparisonBuildRunner"], evidence: [],
    code: [code("Performance/InputComparison/V2BenchmarkInputAdapter.cs", "Receive", ["Receive"])],
    members: [
      { sig: "+BeginSequence(viewportSize, startTimestamp)", desc: "화면 크기와 시퀀스 시작 시각을 설정하고 V2 경로를 외부 입력 모드로 전환합니다." },
      { sig: "+Receive(sample)", desc: "공통 측정 샘플의 좌표와 시각, 조작 단계를 V2 포인터 입력으로 변환해 넣습니다." },
      { sig: "+CompleteFrame()", desc: "V2 경로에 측정 프레임이 끝났음을 알려 이동 병합과 시간 기반 차징을 처리하게 합니다." },
      { sig: "+EndSequence()", desc: "측정 시퀀스를 마치고 V2 경로에 외부 입력이 끝났음을 알립니다." },
      { sig: "+ResumeLiveInput()", desc: "측정 이후 V2 경로가 실제 터치와 마우스 입력을 다시 받도록 전환합니다." },
    ],
    links: ["V1BenchmarkInputAdapter", "InputComparisonBuildRunner"],
  }),

  BenchmarkPointerSequencePlayer: cls({
    title: "BenchmarkPointerSequencePlayer", summary: "같은 조준 드래그를 두 버전에서 같은 순서로 재생합니다.",
    intent: "손으로 끌 때 생기는 편차를 없앱니다.", issue: "프레임 시간만 따르면 샘플 수가 달라질 수 있습니다.",
    final: "정해진 시각과 순서로 샘플을 입력 대상에 전달합니다.", next: "데모에서는 한 손가락을 재생했고, 여러 손가락 재생은 남았습니다.",
    classes: ["V1BenchmarkInputAdapter", "V2BenchmarkInputAdapter"], evidence: [],
    code: [code("Performance/InputComparison/BenchmarkPointerSequencePlayer.cs", "Play", ["Play"])],
    members: [
      { sig: "+Play(sequence, target, viewportSize)", desc: "입력 처리 대상을 준비하고 공통 측정 시퀀스를 재생할 시작 시간을 기록합니다." },
      { sig: "+Stop()", desc: "시퀀스 재생을 중지하고 현재 측정 대상에 입력 종료를 전달합니다." },
      { sig: "-ProcessCurrentFrame()", desc: "재생 시간까지 예약된 샘플을 순서대로 보내고 해당 프레임의 입력을 마감합니다." },
      { sig: "-EndPlayback(notifyCompletion)", desc: "재생 상태를 정리하고 입력 대상에 종료를 전달한 뒤 필요하면 재생 완료를 알립니다." },
    ],
    links: ["V1BenchmarkInputAdapter", "V2BenchmarkInputAdapter"],
  }),

  InputProfilerRecorderSession: cls({
    title: "InputProfilerRecorderSession", summary: "조준 입력의 Marker 호출 수와 실행 시간을 자동으로 모읍니다.",
    intent: "반복 측정에서 같은 방식으로 수치를 수집합니다.", issue: "순환 버퍼가 작으면 오래된 표본이 빠져 감소율이 왜곡됩니다.",
    final: "전달받은 버퍼 용량으로 기록하고 종료 시 측정 지표를 요약합니다.", next: "데모에서는 호출 수·시간을 쟀고, GC Alloc·P99는 남았습니다.",
    classes: ["InputComparisonBatchStatistics", "InputComparisonBuildRunner"], evidence: [],
    code: [code("Performance/InputComparison/InputProfilerRecorderSession.cs", "Start", ["Start", "StopAndCollect"])],
    members: [
      { sig: "+Start(version, capacity)", desc: "측정할 입력 버전에 해당하는 실행 구간의 시간과 호출 횟수 기록을 시작합니다." },
      { sig: "+StopAndCollect() IReadOnlyList~ProfilerMetricSummary~", desc: "실행 구간별 기록을 멈추고 시간과 호출 횟수를 요약한 뒤 기록 자원을 반환합니다." },
      { sig: "+Dispose()", desc: "열려 있는 실행 구간 기록기를 모두 반환하고 목록을 비웁니다." },
      { sig: "-AddRecorder(markerName, capacity)", desc: "지정한 구간의 기록기를 만들어 한 프레임 안의 샘플을 합산하도록 설정합니다." },
    ],
    links: ["InputComparisonBatchStatistics", "InputComparisonBuildRunner"],
  }),

  InputComparisonBatchStatistics: cls({
    title: "InputComparisonBatchStatistics", summary: "조준 드래그 반복 비용의 평균·중앙값·P95·최댓값을 계산합니다.",
    intent: "평균에 가려지는 비용 급증과 반복 편차도 봅니다.", issue: "10회에서 P95를 단순 인덱스로 고르면 최댓값과 같을 수 있습니다.",
    final: "정렬된 실행 결과에서 선형 보간으로 P95를 구합니다.", next: "데모에서는 반복 통계를 냈고, 신뢰구간은 남았습니다.",
    classes: ["InputProfilerRecorderSession", "InputComparisonBuildRunner"], evidence: [],
    code: [code("Performance/InputComparison/Results/InputComparisonBatchStatistics.cs", "Create", ["Create"])],
    members: [
      { sig: "+Create(version, runs) InputComparisonBatchStatistics", desc: "반복 측정 결과를 모아 구간별 통계와 각 실행의 구간 합계 통계를 계산합니다." },
      { sig: "+double AverageMarkerTotalMilliseconds", desc: "같은 입력 버전에서 실행별로 합산한 구간 시간의 평균을 밀리초로 보관합니다." },
      { sig: "+double MedianMarkerTotalMilliseconds", desc: "같은 입력 버전에서 실행별로 합산한 구간 시간의 중앙값을 밀리초로 보관합니다." },
      { sig: "+double P95MarkerTotalMilliseconds", desc: "같은 입력 버전에서 실행별로 합산한 구간 시간의 95번째 백분위수를 밀리초로 보관합니다." },
      { sig: "+double MaximumMarkerTotalMilliseconds", desc: "같은 입력 버전에서 실행별로 합산한 구간 시간 중 최댓값을 밀리초로 보관합니다." },
    ],
    links: ["InputProfilerRecorderSession", "InputComparisonBuildRunner"],
  }),

  InputComparisonBuildRunner: cls({
    title: "InputComparisonBuildRunner", summary: "조준 입력을 Development Build에서 반복 측정하고 JSON으로 남깁니다.",
    intent: "실행 빌드에서 막고 쏘는 입력 비용을 비교합니다.", issue: "무제한 FPS와 VSync 차이는 버퍼와 프레임 호출량에 영향을 줍니다.",
    final: "60 FPS, VSync 0으로 측정하고 기존 설정을 복구하며 기기 정보와 결과를 저장합니다.", next: "데모에서는 빌드 측정을 자동화했고, CI 기기 측정·회귀 판정은 남았습니다.",
    classes: ["InputProfilerRecorderSession", "InputComparisonBatchStatistics"], evidence: [],
    code: [code("Performance/InputComparison/InputComparisonBuildRunner.cs", "OnEnable", ["OnEnable", "StartBenchmarkWhenReady"])],
    members: [
      { sig: "-OnEnable()", desc: "측정 완료 알림을 구독하고 실행 조건을 확인하는 자동 시작 절차를 예약합니다." },
      { sig: "-StartBenchmarkWhenReady() IEnumerator", desc: "빌드 설정과 준비 상태를 확인한 뒤 지정한 대기 시간을 거쳐 반복 측정을 시작합니다." },
      { sig: "-ApplyBenchmarkFramePacing()", desc: "측정 전에 목표 프레임 속도를 설정하고 설정값에 따라 수직 동기화를 끕니다." },
      { sig: "-HandleBatchComparisonCompleted(result)", desc: "반복 측정 결과와 기기 정보를 문서에 모아 JSON으로 저장하고 프레임 설정을 복구합니다." },
      { sig: "-RestoreFramePacing()", desc: "측정이 끝나면 변경 전의 목표 프레임 속도와 수직 동기화 설정을 복구합니다." },
    ],
    links: ["InputProfilerRecorderSession", "InputComparisonBatchStatistics"],
  }),
});

window.dispatchEvent(new Event("codemap-input-v2-ready"));

// 입력 묶음은 파트 1이므로 "파트 2" 묶음 앞에 끼워 넣는다.
treeGroups.splice(
  Math.max(0, treeGroups.findIndex((group) => group.title.startsWith("파트 2"))),
  0,
  { title: "파트 1 · 양손 조작 · 입력 V2", ids: ["inputV2", "inputV1VsV2", "UnityPointerInputDriver", "PointerMovementThresholdFilter", "PointerMoveCoalescingSink", "CombatPointerRouter", "PointerGestureTracker", "AttackGestureInterpreter", "DefenseGestureInterpreter", "WeaponAttackInputAdapter", "ShieldDefenseInputAdapter", "InputSystemV2RuntimeBehaviour"] },
  { title: "파트 1 · 양손 조작 · 입력 성능 검증", ids: ["inputBenchmark", "LegacyInputProvider", "LegacyGestureAnalyzer", "BenchmarkPointerSequencePlayer", "V1BenchmarkInputAdapter", "V2BenchmarkInputAdapter", "InputProfilerRecorderSession", "InputComparisonBatchStatistics", "InputComparisonBuildRunner"] },
);

renderTree();
