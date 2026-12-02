Object.assign(nodes, {
  inputV2: system({
    title: "입력 시스템 V2 리팩터링",
    summary: "프레임 중심으로 반복 전파되던 V1 입력을 Source, Filter, Router, Gesture, Interpreter, Adapter 책임으로 분리하고 실제 기기에서 검증했습니다.",
    intent: "활 조작의 굼뜬 반응과 드래그 중 과도한 갱신을 단순 Update 최적화 문제가 아니라 입력 빈도가 UI·VFX·네트워크까지 전파될 수 있는 구조 문제로 보았습니다. 기존 V1은 기준선으로 보존하고 V2를 병렬 구현해 기능과 수치를 함께 비교했습니다.",
    issue: "V1은 InputProvider → TouchRouter → GestureAnalyzer → PlayerInputReceiver → Weapon 흐름으로 나뉘어 있었지만 수집, 제스처 갱신과 게임플레이 전달 주기가 프레임 흐름에 묶여 있었습니다. 작은 이동과 유지 상태도 GestureUpdate를 반복 실행했고, 특정 정책을 바꾸면 여러 계층을 함께 확인해야 했습니다.",
    final: "Unity 의존성은 Source/Policy에, 잡음 제거와 프레임 병합은 Filter에, 영역 판정은 Resolver/Router에, 상태 해석은 Gesture/Interpreter에, 기존 무기 연결은 Adapter에 배치했습니다. Windows Development Build에서 76.36%, Galaxy S23+에서 65.83%의 입력 Marker 비용 감소를 확인했습니다.",
    next: "회전 감도, 빠른 드래그 시 차징 해제, Network Tick 기반 전송 제한을 기존 파이프라인을 수정하지 않고 별도 정책으로 확장할 예정입니다.",
    classes: ["UnityPointerInputDriver", "PointerMovementThresholdFilter", "PointerMoveCoalescingSink", "CombatPointerRouter", "PointerGestureTracker", "AttackGestureInterpreter", "DefenseGestureInterpreter", "WeaponAttackInputAdapter", "ShieldDefenseInputAdapter", "InputSystemV2RuntimeBehaviour"],
    evidence: [],
    code: [
      code("InputSystemV2/Integration/InputSystemV2RuntimeBehaviour.cs", "BuildPipeline", ["Awake", "BuildPipeline", "ApplyCombatLayout", "ResetRuntime"]),
      code("InputSystemV2/Application/CombatPointerRouter.cs", "Receive", ["Receive", "Reset"]),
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
    summary: "기존 코드를 덮어쓰지 않고 V1을 기준선으로 남긴 채 V2를 별도 구현한 판단과 책임 재배치 과정입니다.",
    intent: "리팩터링 전 동작과 수치를 잃지 않고 기능 회귀, 입력량과 처리 비용을 직접 비교하려 했습니다. 최적화라는 결론을 코드 인상에 의존하지 않고 동일 입력으로 증명하는 것이 목표였습니다.",
    issue: "V1의 클래스가 하나로 합쳐진 것은 아니었지만 서로 다른 변경 이유가 프레임 이벤트 체인에 묶여 있었습니다. 입력 API, UI 차단, 영역 설정, 제스처 상태, 차징과 무기 호출이 독립적으로 교체하거나 시험하기 어려웠습니다.",
    final: "V1은 TouchRouter 앞 경계에 Benchmark Adapter를 두고, V2는 PointerSample 경계에 Adapter를 두었습니다. 같은 12,010개 샘플을 양쪽에 주입해 구조 차이만 비교했고, V2는 입력 진입 비용 일부를 사용해 비싼 지속 갱신의 전파를 크게 줄였습니다.",
    next: "향후 네트워크 비교에서도 로컬 입력 빈도와 송신 Tick을 분리하고 동일 명령 시나리오로 트래픽과 원격 보간 품질을 함께 측정할 예정입니다.",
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
    summary: "V1/V2에 동일한 10초 선형 드래그를 주입하고 워밍업과 10회 반복 측정으로 평균, 중앙값, P95와 최댓값을 수집했습니다.",
    intent: "사람의 드래그는 속도와 샘플 수가 매번 달라지므로 성능 개선의 근거가 될 수 없습니다. 동일 입력량과 동일 실행 조건을 자동으로 재현하고 Development Build와 실제 Android 기기에서 검증했습니다.",
    issue: "초기 측정에서는 Recorder 순환 버퍼 용량과 무제한 FPS 때문에 오래된 샘플이 유실되어 개선율이 과장될 수 있었습니다. Editor 단일 실행은 초기화와 프레임 변동의 영향도 컸습니다.",
    final: "60 FPS, VSync 0, 워밍업 1회, 버전별 10회, ProcessSamples Calls 12,010을 검증 조건으로 고정했습니다. Windows에서 76.36%, Galaxy S23+에서 65.83% 감소했으며 모바일에서 약 0.395 ms/frame을 확보했습니다.",
    next: "GC Alloc, 전체 Frame Time P99, 저사양 Android와 Network Tick 전송량을 같은 JSON 결과 체계에 추가할 예정입니다.",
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
    summary: "Unity 입력 Source와 V2 파이프라인 생명주기를 연결하고 프레임 완료를 전달합니다.",
    intent: "Unity 입력 수집 주기와 도메인 입력 해석을 분리합니다.",
    issue: "하위 계층이 EnhancedTouch와 Mouse를 직접 알면 합성 입력 교체와 독립 테스트가 어렵습니다.",
    final: "Source가 PointerSample을 만들고 Driver는 Sink 전달과 CompleteFrame 호출만 담당합니다.",
    next: "새 입력 장치는 IPointerSource 구현으로 추가할 수 있습니다.",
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
    summary: "최소 거리 미만의 포인터 이동 잡음을 입력 경계에서 제거합니다.",
    intent: "미세 떨림이 Gesture, 무기와 후속 시스템으로 전파되지 않게 합니다.",
    issue: "매 Move를 전달하면 실제 의미 변화 없이 하위 호출량이 증가합니다.",
    final: "마지막 허용 위치와 비교해 Move만 필터링하고 Began/Ended/Canceled 의미는 보존합니다.",
    next: "기기 DPI 기반 임계값 정책으로 확장할 수 있습니다.",
    classes: ["PointerMoveCoalescingSink", "CombatPointerRouter"], evidence: [],
    code: [code("InputSystemV2/Application/PointerMovementThresholdFilter.cs", "Accept", ["Accept", "Reset"])],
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
    summary: "같은 프레임에 들어온 여러 Move를 포인터별 마지막 값으로 병합합니다.",
    intent: "터치 샘플 빈도와 게임 로직 처리 빈도를 분리합니다.",
    issue: "고주사율 입력 장치의 모든 중간 좌표를 게임플레이가 처리할 필요는 없습니다.",
    final: "Began/Ended는 즉시 전달하고 Move는 CompleteFrame 시 한 번 전달합니다.",
    next: "네트워크 Snapshot 병합 정책에도 같은 개념을 적용할 수 있습니다.",
    classes: ["CombatPointerRouter"], evidence: [],
    code: [code("InputSystemV2/Application/PointerMoveCoalescingSink.cs", "CompleteFrame", ["Receive", "CompleteFrame", "Reset"])],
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
    summary: "포인터를 현재 레이아웃에 따라 공격 또는 방어 Gesture 경로로 전달합니다.",
    intent: "영역 정책과 Gesture 상태 추적을 분리합니다.",
    issue: "Router가 좌우·상하 계산까지 소유하면 설정 추가 때 전달 코드도 바뀝니다.",
    final: "ICombatInputChannelResolver에 판정을 위임하고 활성 포인터의 채널만 추적합니다.",
    next: "추가 액션 영역은 Resolver 정책과 채널 확장으로 대응할 수 있습니다.",
    classes: ["PointerGestureTracker", "AttackGestureInterpreter", "DefenseGestureInterpreter"], evidence: [],
    code: [code("InputSystemV2/Application/CombatPointerRouter.cs", "Receive", ["Receive", "Reset"])],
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
    summary: "포인터 생명주기를 Began, Changed, Completed, Canceled Gesture로 변환합니다.",
    intent: "공격과 방어 의미를 모르는 재사용 가능한 상태 추적기를 만듭니다.",
    issue: "포인터 상태와 차징/방패 의미를 함께 처리하면 기능 규칙이 얽힙니다.",
    final: "공통 Gesture 상태만 만들고 공격·방어 해석은 각 Interpreter에 위임합니다.",
    next: "멀티 포인터 Gesture가 필요하면 별도 조합 Tracker를 둘 수 있습니다.",
    classes: ["AttackGestureInterpreter", "DefenseGestureInterpreter"], evidence: [],
    code: [code("InputSystemV2/Application/PointerGestureTracker.cs", "Receive", ["Receive", "Reset"])],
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
    summary: "공격 Gesture를 조준, 차징, 해제와 취소 명령으로 해석합니다.",
    intent: "시간 기반 차징 규칙을 WeaponBase에서 분리합니다.",
    issue: "무기가 포인터 시간과 임계값까지 알면 입력 장치와 게임플레이가 결합됩니다.",
    final: "IInputClock과 AttackChargeSettings를 사용해 AttackInputSample만 출력합니다.",
    next: "빠른 드래그 시 차징 해제 규칙을 별도 정책으로 추가할 수 있습니다.",
    classes: ["WeaponAttackInputAdapter"], evidence: [],
    code: [code("InputSystemV2/Application/AttackGestureInterpreter.cs", "Receive", ["Receive", "Tick", "Reset"])],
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
    summary: "방어 Gesture를 시작, 방향 변경, 해제와 취소 명령으로 해석합니다.",
    intent: "방패 회전 구현과 포인터 상태 변환을 분리합니다.",
    issue: "Shield가 원시 Touch를 직접 받으면 테스트와 감도 정책 추가가 어렵습니다.",
    final: "DefenseInputSample만 출력하고 실제 궤도 회전은 Adapter에 맡깁니다.",
    next: "방패 감도와 방향 급변 필터를 독립 정책으로 추가할 수 있습니다.",
    classes: ["ShieldDefenseInputAdapter"], evidence: [],
    code: [code("InputSystemV2/Application/DefenseGestureInterpreter.cs", "Receive", ["Receive"])],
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
    summary: "V2 공격 출력을 기존 WeaponBase API로 번역합니다.",
    intent: "입력 도메인이 구체적인 무기 구현에 의존하지 않게 합니다.",
    issue: "Interpreter가 WeaponManager를 직접 알면 무기 변경이 입력 핵심 로직에 영향을 줍니다.",
    final: "IAttackInputSink 경계에서 현재 무기를 캡처하고 기존 입력 Context로 변환합니다.",
    next: "총기 등 다른 출력은 별도 Adapter로 같은 공격 계약을 구현할 수 있습니다.",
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
    summary: "V2 방어 출력을 현재 방패의 궤도 회전 API로 번역합니다.",
    intent: "방패 장착 책임과 입력 해석 책임을 유지한 채 두 시스템을 연결합니다.",
    issue: "V2가 방패 생성 과정을 알면 WeaponManager와 강하게 결합됩니다.",
    final: "CurrentShield 계약으로 OrbitController만 조회하고 DefenseInputSample을 변위 호출로 변환합니다.",
    next: "감도 설정은 Adapter 입력 경계 또는 궤도 회전 정책으로 확장할 수 있습니다.",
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
    summary: "V2 제품 파이프라인을 조립하고 생명주기를 관리하는 Composition Root입니다.",
    intent: "구체 객체 생성은 한곳에 모으되 처리 규칙은 응집된 객체에 위임합니다.",
    issue: "초기에는 Live Diagnostic이 Runtime을 소유해 진단을 끄면 무기도 멈췄습니다.",
    final: "제품 Runtime을 독립시키고 Diagnostic과 Benchmark는 관찰 또는 외부 주입만 수행합니다.",
    next: "씬 참조를 자동 바인딩하는 Installer를 추가하면 제품 프리팹 배치가 단순해집니다.",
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
    summary: "Enhanced Touch와 Mouse를 직접 읽어 기존 TouchRouter로 전달하는 V1 입력 시작점입니다.",
    intent: "개선 전 기준선을 숨기지 않고 V2와 직접 비교합니다.",
    issue: "수집 주기와 게임 로직 갱신 주기가 프레임 이벤트 체인에 연결됩니다.",
    final: "제품 V1은 보존하고 Benchmark Adapter를 별도 추가해 동일 입력을 주입했습니다.",
    next: "V2 전환 검증이 끝나면 제품 씬에서는 비활성화합니다.",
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
    summary: "V1 포인터 상태와 매 프레임 지속 입력 이벤트를 생성합니다.",
    intent: "V2에서 줄이려 한 반복 처리 구간의 기준선입니다.",
    issue: "활성 Gesture가 유지되면 작은 상태 변화에도 GestureUpdate 비용이 누적됩니다.",
    final: "V2에서는 공통 Tracker와 공격/방어 Interpreter로 책임을 분리했습니다.",
    next: "V1은 성능 비교와 안전한 롤백 기준으로 유지합니다.",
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
    title: "V1BenchmarkInputAdapter", summary: "공통 Benchmark Sample을 V1 입력 경계로 변환합니다.",
    intent: "기존 V1 제품 코드를 수정하지 않고 동일 입력을 주입합니다.", issue: "EnhancedTouch 객체를 억지로 생성하면 비교 도구가 Unity 구현 세부사항에 묶입니다.",
    final: "V1이 요구하는 최소 입력 데이터로 변환해 TouchRouter 경로에 전달합니다.", next: "V1 제거 전까지 회귀 기준으로 유지합니다.",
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
    title: "V2BenchmarkInputAdapter", summary: "공통 Benchmark Sample을 V2 PointerSample 경계로 변환합니다.",
    intent: "실제 Source를 교체해도 파이프라인 의미가 유지되는지 검증합니다.", issue: "Live 입력과 합성 입력이 동시에 들어오면 결과가 오염됩니다.",
    final: "측정 중 외부 입력 모드로 전환하고 종료 후 Live 입력 상태를 복구합니다.", next: "Recorded device trace 재생으로 확장할 수 있습니다.",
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
    title: "BenchmarkPointerSequencePlayer", summary: "버전에 독립적으로 결정론적 입력 시퀀스를 재생합니다.",
    intent: "사람의 입력 편차를 제거합니다.", issue: "프레임 시간에만 의존하면 실행마다 샘플 수가 달라질 수 있습니다.",
    final: "정해진 Timestamp와 Sample 순서를 Target 계약으로 전달합니다.", next: "복수 포인터 시나리오를 추가할 수 있습니다.",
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
    title: "InputProfilerRecorderSession", summary: "입력 Marker의 Calls와 실행 시간을 자동 수집합니다.",
    intent: "Profiler 창 수동 판독 대신 반복 가능한 수치를 만듭니다.", issue: "Recorder 순환 버퍼가 작으면 오래된 샘플 유실로 개선율이 왜곡됩니다.",
    final: "시나리오 조건에 맞는 Capacity와 종료 프레임을 보장하고 Metric Summary를 생성합니다.", next: "GC Alloc과 P99 수집을 추가할 예정입니다.",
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
    title: "InputComparisonBatchStatistics", summary: "반복 실행 결과의 평균, 중앙값, P95와 최댓값을 계산합니다.",
    intent: "평균만으로 숨겨지는 스파이크와 반복 안정성을 함께 봅니다.", issue: "10회 P95를 단순 인덱스로 고르면 최댓값과 동일해질 수 있습니다.",
    final: "정렬된 Run 결과에서 선형 보간으로 P95를 계산합니다.", next: "반복 수 증가 시 신뢰구간을 추가할 수 있습니다.",
    classes: ["InputProfilerRecorderSession", "InputComparisonBuildRunner"], evidence: [],
    code: [code("Performance/InputComparison/InputComparisonBatchStatistics.cs", "Create", ["Create"])],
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
    title: "InputComparisonBuildRunner", summary: "Development Build에서 조건 고정, 자동 실행과 JSON 저장을 담당합니다.",
    intent: "Editor 결과를 최종 성능 근거로 사용하지 않습니다.", issue: "무제한 FPS와 VSync 차이는 Recorder Capacity와 프레임 호출량을 바꿉니다.",
    final: "60 FPS, VSync 0을 적용하고 측정 후 원래 설정을 복원하며 기기 정보와 결과를 저장합니다.", next: "CI 기기 팜과 기준치 회귀 실패 판정으로 확장할 수 있습니다.",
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

treeGroups.push(
  { title: "입력 시스템 V2", ids: ["inputV2", "inputV1VsV2", "inputBenchmark"] },
  { title: "입력 파이프라인 클래스", ids: ["UnityPointerInputDriver", "PointerMovementThresholdFilter", "PointerMoveCoalescingSink", "CombatPointerRouter", "PointerGestureTracker", "AttackGestureInterpreter", "DefenseGestureInterpreter", "WeaponAttackInputAdapter", "ShieldDefenseInputAdapter", "InputSystemV2RuntimeBehaviour"] },
  { title: "입력 성능 검증 클래스", ids: ["LegacyInputProvider", "LegacyGestureAnalyzer", "BenchmarkPointerSequencePlayer", "V1BenchmarkInputAdapter", "V2BenchmarkInputAdapter", "InputProfilerRecorderSession", "InputComparisonBatchStatistics", "InputComparisonBuildRunner"] },
);

renderTree();
