// 기획 지도: 한 판을 여덟 단계로 나눈 데이터와 화면. 담당은 구현 기준이고 기획은 전부 직접 했다.
// flows는 단계 안에서, links는 단계 사이에서 오가는 값이다.
const planMap = {
  groups: [
    { id: "before", title: "판에 들어가기 전", stages: ["obtain", "select"] },
    { id: "round", title: "한 판", stages: ["arena", "combat", "augment", "reaction", "wave"] },
    { id: "versus", title: "사람과 겨루기", stages: ["duel"] },
  ],
  base: [
    { id: "settings", title: "설정·사운드", does: "화면 분할 방식 저장, 채널별 볼륨", path: "Core/Settings/, Audio/", owner: "mine", by: "직접 (사운드는 Suno로 직접 제작·뼈대 구현, 게임 적용은 팀원)", codeNode: "GameSettingsManager" },
  ],
  stages: [
    {
      id: "obtain",
      number: 1,
      title: "무기 얻기",
      fun: "뽑은 무기의 속성·스킬과 방패의 방어 능력이 전투 방식을 바꿉니다.",
      parts: [
        { id: "login", title: "로그인·서버 저장", does: "계정을 확인하고 아이템·재화·진행을 불러오고 저장합니다", path: "DataManagement/Login, Backend", owner: "team", by: "팀원" },
        { id: "table", title: "표 데이터", does: "무기·방패의 기본 능력과 비용·확률을 줍니다", path: "DataManagement/DataParsing", owner: "team", by: "팀원" },
        { id: "gacha", title: "뽑기", does: "다이아를 쓰고 서버가 정한 아이템을 받습니다", path: "DataManagement/GachaSystem", owner: "team", by: "팀원" },
        { id: "inventory", title: "소지품", does: "가진 아이템을 장착·강화·합성합니다", path: "DataManagement/InventorySystem", owner: "team", by: "팀원" },
        { id: "loadout", title: "출전 장비", does: "이번 판에 들고 갈 무기·방패를 기억합니다", path: "DataManagement/PlayerData", owner: "team", by: "팀원" },
        { id: "equip", title: "무기와 방패 만들기", does: "들고 온 장비의 능력·속성·스킬을 전투에 넣습니다", path: "GameplayCore/Weapon/Core", owner: "team", by: "팀원", codeNode: "WeaponBase" },
      ],
      flows: [
        { from: "login", to: "inventory", value: "가진 아이템" },
        { from: "table", to: "gacha", value: "아이템 기본 능력" },
        { from: "gacha", to: "inventory", value: "뽑은 무기, 뽑은 방패" },
        { from: "inventory", to: "loadout", value: "장착한 무기, 장착한 방패" },
        { from: "loadout", to: "equip", value: "주무기, 보조 무기, 방패" },
      ],
      extras: [{ title: "상점·광고", owner: "team", by: "팀원" }],
      links: [{ to: "select", value: "골드, 다이아, 열린 스테이지" }, { to: "combat", value: "주무기, 보조 무기, 방패" }, { to: "duel", value: "주무기, 보조 무기, 방패" }],
    },
    {
      id: "select",
      number: 2,
      title: "판 고르기",
      fun: "로비에서 스토리 스테이지나 무한 모드를 골라 전투로 들어갑니다.",
      parts: [
        { id: "progress", title: "재화와 진행", does: "열린 스테이지와 재화를 기억합니다", path: "DataManagement/PlayerData", owner: "team", by: "팀원" },
        { id: "lobby", title: "로비 화면", does: "깬 스테이지의 다음까지 열어 주고, 고른 스테이지로 들어갑니다", path: "UI/Lobby", owner: "team", by: "팀원" },
        { id: "sceneFlow", title: "씬 전환", does: "고른 값을 다음 씬으로 넘깁니다", path: "Core/SceneFlow", owner: "both", by: "뼈대 직접 / 서버 연동·로딩 화면 팀원", codeNode: "SceneFlowManager" },
        { id: "stage", title: "스테이지 진행", does: "정해진 스테이지를 시작합니다", path: "GameplayCore/Monster/Stage", owner: "team", by: "팀원" },
      ],
      flows: [
        { from: "progress", to: "lobby", value: "열린 스테이지, 골드, 다이아" },
        { from: "lobby", to: "sceneFlow", value: "고른 챕터, 고른 스테이지" },
        { from: "sceneFlow", to: "stage", value: "시작할 스테이지" },
      ],
      links: [{ to: "arena", value: "시작할 스테이지의 챕터" }],
    },
    {
      id: "arena",
      number: 3,
      title: "전장 열기",
      fun: "판마다 지형·물웅덩이·벽과 몬스터 배치가 달라져, 들어오자마자 전략을 세우게 합니다.",
      caseId: "grid-cell",
      media: "gridScene",
      parts: [
        { id: "stage", title: "스테이지 진행", does: "챕터에 맞는 전장을 준비시키고, 마릿수에 맞는 대형으로 몬스터를 내보냅니다", path: "GameplayCore/Monster/Stage", owner: "team", by: "팀원" },
        { id: "terrain", title: "지형", does: "챕터 지형을 깔고 물웅덩이를 무작위로 놓습니다", path: "GameplayCore/Field/Terrain", owner: "mine", by: "직접", caseId: "grid-cell", codeNode: "ArenaTerrainPainter" },
        { id: "wall", title: "벽과 카메라", does: "경계와 반사 벽을 세우고 화면을 맞춥니다", path: "GameplayCore/Field/Arena", owner: "mine", by: "직접", caseId: "grid-cell", codeNode: "ArenaRandomReflectWallBuilder" },
        { id: "cells", title: "전장 칸", does: "칸마다 지형과 속성을 기억합니다", path: "GameplayCore/Field/Element", owner: "mine", by: "직접", caseId: "grid-cell", codeNode: "ElementFieldGrid" },
        { id: "waveplan", title: "웨이브 구성", does: "난이도로 나올 몬스터와 마릿수·능력치·특성을 정합니다", path: "GameplayCore/Monster/Difficulty", owner: "team", by: "팀원" },
        { id: "monster", title: "몬스터", does: "정해진 능력과 행동으로 내려옵니다", path: "GameplayCore/Monster/Core", owner: "team", by: "팀원" },
      ],
      flows: [
        { from: "stage", to: "terrain", value: "챕터" },
        { from: "stage", to: "wall", value: "전장을 준비할 때" },
        { from: "terrain", to: "cells", value: "풀·모래·물 칸" },
        { from: "waveplan", to: "stage", value: "나올 몬스터, 마릿수, 능력치, 특성" },
        { from: "stage", to: "monster", value: "나올 자리, 능력치, 특성" },
      ],
      links: [{ to: "reaction", value: "풀·모래·물 칸" }, { to: "wave", value: "내려오는 몬스터" }],
    },
    {
      id: "combat",
      number: 4,
      title: "막고 쏘기",
      fun: "왼손으로 막고 오른손으로 조준해 쏘며, 세운 전략대로 정확히 움직입니다.",
      caseId: "input-v1-v2",
      media: "twoHand",
      parts: [
        { id: "input", title: "양손 입력", does: "터치를 왼쪽 방어와 오른쪽 조준으로 나눠 무기와 방패를 움직입니다", path: "InputSystemV2 (이전 방식은 InputSystem)", owner: "mine", by: "직접", caseId: "input-v1-v2", codeNode: "inputV2", codeNodes: ["inputBenchmark", "V1BenchmarkInputAdapter", "V2BenchmarkInputAdapter", "BenchmarkPointerSequencePlayer", "InputProfilerRecorderSession", "InputComparisonBatchStatistics", "InputComparisonBuildRunner"] },
        { id: "weapon", title: "무기", does: "모은 정도와 무기별 규칙에 따라 쏩니다", path: "GameplayCore/Weapon/Core, Strategy, Charge", owner: "team", by: "팀원", codeNode: "WeaponBase" },
        { id: "aim", title: "조준", does: "무기를 돌리고 조준선을 그립니다", path: "GameplayCore/Weapon/Aim", owner: "both", by: "조준선은 팀원이 처음 만들고, 실제 화살과 같은 기준을 쓰게 하는 구조는 직접", codeNode: "aimPrediction", codeNodes: ["IProjectileAimPredictionProvider"] },
        { id: "projectile", title: "투사체", does: "날아가 벽이나 적에 맞습니다", path: "GameplayCore/Weapon/Projectile", owner: "both", by: "이동·충돌·적중 행동을 붙이는 구조는 직접 / 화살 본체는 팀원이 처음 만들고 함께 고침", caseId: "projectile-augment", codeNode: "ProjectileBase" },
        { id: "shield", title: "방패", does: "주위를 돌며 투사체를 막거나 튕깁니다", path: "GameplayCore/Weapon/Shield/Core", owner: "team", by: "팀원" },
      ],
      flows: [
        { from: "input", to: "weapon", value: "조준 방향, 모은 정도, 발사 순간" },
        { from: "input", to: "shield", value: "도는 방향" },
        { from: "weapon", to: "aim", value: "조준 방향" },
        { from: "weapon", to: "projectile", value: "쏠 방향, 모은 정도, 치명타" },
      ],
      extras: [{ title: "타격감 연출", owner: "team", by: "팀원" }],
      links: [{ to: "augment", value: "쏜 화살(방향, 모은 정도)" }],
    },
    {
      id: "augment",
      number: 5,
      title: "증강으로 강해지기",
      fun: "웨이브를 버티며 고른 증강과 무기·속성을 조합해 적을 쓸어버립니다.",
      caseId: "projectile-augment",
      media: "augment",
      parts: [
        { id: "level", title: "경험치와 레벨", does: "처치한 만큼 레벨을 올립니다", path: "GameplayCore/Player/PlayerLevelSystem.cs", owner: "team", by: "팀원" },
        { id: "pick", title: "증강 고르기", does: "카드를 뽑아 보여 주고 고른 증강을 넘깁니다", path: "GameplayCore/Augment", owner: "both", by: "카드 2장·선택 연출 직접 / 리롤·닫기·바인딩 팀원", caseId: "projectile-augment", codeNode: "augment" },
        { id: "owned", title: "가진 증강", does: "고른 증강을 더하거나 레벨을 올려 기억합니다", path: "GameplayCore/Player/PlayerStatus.cs", owner: "team", by: "팀원" },
        { id: "effects", title: "증강 효과", does: "분열·관통·반사·속성 같은 효과를 만듭니다", path: "GameplayCore/Weapon/Modifier", owner: "both", by: "효과를 붙이는 구조와 7종(난반사·분열·번개·불·얼음·독·바람) 직접 / 그 밖의 효과·무기 스킬 팀원", caseId: "projectile-augment", codeNode: "ProjectileBehaviorSO", codeNodes: ["augment"] },
        { id: "projectile", title: "투사체", does: "받은 효과로 날고 부딪히고 맞힙니다", path: "GameplayCore/Weapon/Projectile", owner: "both", by: "이동·충돌·적중 행동을 붙이는 구조는 직접 / 화살 본체는 팀원이 처음 만들고 함께 고침", caseId: "projectile-augment", codeNode: "ProjectileBase" },
        { id: "monster", title: "몬스터", does: "맞으면 체력이 줄고 죽으면 경험치를 줍니다", path: "GameplayCore/Monster/Core", owner: "team", by: "팀원" },
      ],
      flows: [
        { from: "monster", to: "level", value: "경험치" },
        { from: "level", to: "pick", value: "레벨이 오른 순간" },
        { from: "pick", to: "owned", value: "고른 증강" },
        { from: "owned", to: "projectile", value: "이번 발에 넣을 증강" },
        { from: "effects", to: "projectile", value: "이동 효과, 충돌 효과, 적중 효과" },
        { from: "effects", to: "monster", value: "피해" },
      ],
      links: [{ to: "reaction", value: "속성이 붙은 화살" }, { to: "duel", value: "같은 증강 구조(증강은 대전에서 새로 고름)" }],
    },
    {
      id: "reaction",
      number: 6,
      title: "전장이 반응한다",
      fun: "불·바람·얼음 화살이 지형과 반응해 전장과 상태 이상을 바꿉니다.",
      caseId: "grid-cell",
      media: "waterIce",
      moreMedia: ["fireGrass", "windSand"],
      parts: [
        { id: "arrow", title: "속성 화살", does: "지나간 칸을 속성으로 칠합니다. 바람 가속이 붙은 화살은 바람 칸에서 빨라집니다", path: "GameplayCore/Weapon/Modifier/Behavior", owner: "mine", by: "직접", caseId: "projectile-augment", codeNode: "ProjectileBehaviorSO" },
        { id: "cells", title: "전장 칸", does: "지형·남은 속성·새 속성으로 반응을 정하고 퍼뜨립니다", path: "GameplayCore/Field/Element", owner: "mine", by: "직접", caseId: "grid-cell", codeNode: "field", codeNodes: ["ElementFieldGrid"] },
        { id: "terrain", title: "지형", does: "언 물의 겉모습을 바꿉니다", path: "GameplayCore/Field/Terrain", owner: "mine", by: "직접", caseId: "grid-cell", codeNode: "ArenaTerrainPainter" },
        { id: "status", title: "상태 이상", does: "화상·독·빙결의 피해와 느려짐을 맡습니다", path: "GameplayCore/Monster/Status", owner: "mine", by: "직접", caseId: "grid-cell", codeNode: "StatusEffectController" },
      ],
      flows: [
        { from: "arrow", to: "cells", value: "속성, 속성 레벨, 지속 시간" },
        { from: "cells", to: "arrow", value: "칸의 속성" },
        { from: "cells", to: "terrain", value: "언 물 칸" },
        { from: "cells", to: "status", value: "상태 이상, 주기마다 줄 피해, 느려짐" },
        { from: "arrow", to: "status", value: "독, 빙결" },
      ],
      extras: [{ title: "상태·필드 VFX 연결", owner: "mine", by: "직접", codeNode: "ElementFieldVisualController" }],
      links: [{ to: "augment", value: "남은 속성 칸이 다음 화살에 영향" }, { to: "wave", value: "몬스터에게 걸린 상태 이상" }],
    },
    {
      id: "wave",
      number: 7,
      title: "웨이브 버티기",
      fun: "웨이브를 모두 막으면 이기고 체력이 다하면 지며, 결과에 따라 보상을 받습니다.",
      parts: [
        { id: "stage", title: "스테이지 진행", does: "웨이브를 차례로 열고, 처치 수와 남은 몬스터를 세어 승패와 보상을 정합니다", path: "GameplayCore/Monster/Stage", owner: "team", by: "팀원" },
        { id: "monster", title: "몬스터와 공격", does: "내려와 공격하고, 죽으면 알립니다. 일반 몬스터와 보스의 공격을 쏩니다", path: "GameplayCore/Monster/Core, GameplayCore/Monster/Attack", owner: "team", by: "팀원" },
        { id: "health", title: "플레이어 체력", does: "피해를 받고 다하면 집니다", path: "GameplayCore/Player/PlayerStatus.cs", owner: "team", by: "팀원" },
        { id: "hud", title: "전투 화면", does: "웨이브·남은 몬스터·체력과 결과를 보여 줍니다", path: "UI/InGame", owner: "team", by: "팀원" },
      ],
      flows: [
        { from: "monster", to: "stage", value: "죽은 순간, 사라진 순간" },
        { from: "monster", to: "health", value: "피해" },
        { from: "health", to: "hud", value: "남은 체력" },
        { from: "stage", to: "hud", value: "웨이브, 남은 몬스터, 승패, 번 골드" },
      ],
      links: [{ to: "augment", value: "처치한 만큼 쌓인 경험치" }, { to: "select", value: "번 골드, 새로 열린 스테이지" }],
    },
    {
      id: "duel",
      number: 8,
      title: "1대1 결투",
      fun: "증강과 무기에 따라 상대를 다르게 공략하고, 상대 화살은 막고 내 화살은 맞힙니다.",
      caseId: "fusion-pvp",
      media: "pvpAugmentRound",
      parts: [
        { id: "match", title: "매칭", does: "상대를 찾아 진영을 나눕니다", path: "Network/NetworkMatchManager.cs, Network/Match", owner: "mine", by: "직접", caseId: "fusion-pvp", codeNode: "NetworkMatchManager" },
        { id: "round", title: "경기 진행", does: "준비·증강 선택·전투·종료를 두 사람에게 맞춥니다", path: "Network/PvP/Match", owner: "mine", by: "직접", caseId: "fusion-pvp", codeNode: "PvpMatchStateController" },
        { id: "pvpAugment", title: "대전 증강", does: "증강 창을 열고 고른 증강을 투사체에 실을 값으로 바꿉니다", path: "Network/PvP/Augment", owner: "mine", by: "직접", caseId: "fusion-pvp", codeNode: "PvpProjectileAugmentPayload" },
        { id: "pvpWeapon", title: "대전 무기", does: "든 무기와 조준을 상대 화면에도 보여 줍니다", path: "Network/PvP/Weapon", owner: "mine", by: "직접", caseId: "fusion-pvp", codeNode: "NetworkWeaponManager" },
        { id: "pvpProjectile", title: "대전 투사체", does: "쏜 사람과 증강을 담아 두 화면에 쏩니다", path: "Network/PvP/Projectile", owner: "mine", by: "직접", caseId: "fusion-pvp", codeNode: "pvpProjectile" },
        { id: "pvpShield", title: "대전 방패", does: "상대 투사체를 막거나 튕깁니다", path: "Network/PvP/Shield", owner: "both", by: "방패 생성과 장착 정보 공유는 직접 / 각도 동기화와 반사는 팀원과 함께", caseId: "fusion-pvp", codeNode: "NetworkShieldActor" },
        { id: "pvpPlayer", title: "대전 캐릭터", does: "맞을 수 있는지 가리고 체력을 줄입니다", path: "Network/PvP/Player", owner: "mine", by: "직접", caseId: "fusion-pvp", codeNode: "PvpWeaponHitTarget" },
        { id: "pvpView", title: "대전 화면", does: "내 진영이 아래에 오게 돌리고 체력·점수와 시작 카운트다운을 보여 줍니다", path: "Network/PvP/View", owner: "mine", by: "직접", caseId: "fusion-pvp", codeNode: "PvpBattleHudPresenter" },
      ],
      flows: [
        { from: "match", to: "round", value: "내 진영, 상대" },
        { from: "round", to: "pvpAugment", value: "증강을 고를 때" },
        { from: "pvpAugment", to: "round", value: "선택을 마친 진영" },
        { from: "pvpAugment", to: "pvpProjectile", value: "증강, 증강 레벨" },
        { from: "pvpWeapon", to: "pvpProjectile", value: "쏠 방향, 모은 정도, 무기 능력치" },
        { from: "pvpProjectile", to: "pvpShield", value: "쏜 사람" },
        { from: "pvpProjectile", to: "pvpPlayer", value: "쏜 사람, 피해량, 치명타" },
        { from: "pvpPlayer", to: "round", value: "점수를 얻은 진영" },
        { from: "pvpPlayer", to: "pvpView", value: "남은 체력" },
      ],
      links: [],
    },
  ],
  crossings: [
    { from: "reaction", to: "augment", value: "남은 속성 칸이 다음 화살에 영향" },
    { from: "wave", to: "augment", value: "처치한 만큼 쌓인 경험치" },
    { from: "wave", to: "select", value: "번 골드와 새로 열린 스테이지" },
    { from: "obtain", to: "combat", value: "장착한 무기와 방패" },
    { from: "obtain", to: "duel", value: "장착한 무기와 방패" },
    { from: "augment", to: "duel", value: "같은 증강 구조로 싸우되, 증강은 대전에서 새로 고름" },
  ],
};

const ownerLabel = { mine: "직접 구현", both: "직접 + 팀원", team: "팀원 구현" };
const planState = { stage: null, part: null, onlyMine: false, showBase: false };

// 여섯 축으로 나눴던 예전 지도의 주소를 새 단계로 잇는다.
const legacyMapNodes = {
  login: "obtain/login", gacha: "obtain/gacha", inventory: "obtain/inventory", shop: "obtain",
  fieldGen: "arena/terrain", monster: "arena/monster", input: "combat/input", weapon: "combat/weapon", juice: "combat",
  augmentUi: "augment/pick", augmentCore: "augment/projectile", arrowFx: "augment/effects", otherFx: "augment/effects",
  fieldReaction: "reaction/cells", status: "reaction/status", fieldVfx: "reaction", match: "duel/match", pvp: "duel/pvpProjectile",
  sceneFlow: "select/sceneFlow",
};

function planStage(id) {
  return planMap.stages.find((stage) => stage.id === id) || null;
}

function stageLabel(stage) {
  return `${stage.number} ${stage.title}`;
}

function stagesOfCase(caseId) {
  return planMap.stages.filter((stage) => stage.caseId === caseId);
}

function stageHash() {
  return `#stage=${[planState.stage, planState.part].filter(Boolean).join("/")}`;
}

function homeHash() {
  return planState.onlyMine ? "#map=mine" : "#cases";
}

// 이 코드가 기획 지도의 어느 칸을 만드는지 찾는다. codeNode·codeNodes로 적은 칸이 먼저고, 없으면 폴더가 가장 깊게 맞는 칸이다.
function planPlacesOf(nodeId) {
  const places = [
    ...planMap.stages.flatMap((stage) => stage.parts.map((part) => ({ stage, part }))),
    ...planMap.stages.flatMap((stage) => (stage.extras || []).filter((part) => part.codeNode).map((part) => ({ stage, part }))),
    ...planMap.base.map((part) => ({ stage: null, part })),
  ];
  const written = places.filter(({ part }) => part.codeNode === nodeId || (part.codeNodes || []).includes(nodeId));
  if (written.length) return written;
  const file = nodes[nodeId] && nodes[nodeId].code && nodes[nodeId].code[0] ? nodes[nodeId].code[0].path : "";
  const depth = ({ part }) => Math.max(0, ...((part.path || "").match(/[A-Za-z]\w*(?:\/[\w.]+)*/g) || [])
    .filter((folder) => file === folder || file.startsWith(`${folder}/`)).map((folder) => folder.length));
  const deepest = Math.max(0, ...places.map(depth));
  return deepest ? places.filter((place) => depth(place) === deepest) : [];
}

function openStage(id, partId = null, options = {}) {
  const stage = planStage(id);
  if (!stage) return;
  planState.stage = stage.id;
  planState.part = stage.parts.some((part) => part.id === partId) ? partId : null;
  lastPlace = { kind: "stage", id: stage.id };
  setAppView("stage", options);
}

function mediaButton(item) {
  const media = mediaOf(item);
  const label = media.video ? "영상 재생" : "화면 크게 보기";
  return `<button type="button" class="case-hero-media${media.video ? "" : " is-still"}" aria-label="${label}: ${escapeHtml(item.caption)}">
      <img src="${escapeHtml(media.poster)}" alt="">
      <span class="play-badge" aria-hidden="true">${media.video ? "▶ 재생" : "크게 보기"}</span>
      <span class="case-hero-caption">${escapeHtml(item.caption)}</span>
    </button>`;
}

function putMedia(holder, item) {
  holder.innerHTML = mediaButton(item);
  holder.querySelector("button").addEventListener("click", () => openMedia(item));
}

const planLegend = `
  <div class="map-legend">
    <span><i class="is-mine"></i>${ownerLabel.mine}</span>
    <span><i class="is-both"></i>${ownerLabel.both}</span>
    <span><i></i>${ownerLabel.team}</span>
  </div>`;

function planCard(stage) {
  const shown = stage.parts.filter((part) => !planState.onlyMine || part.owner !== "team");
  const hasMine = stage.parts.some((part) => part.owner !== "team");
  const chips = shown.length
    ? `<ul>${shown.map((part) => `<li class="map-chip is-${part.owner}">${escapeHtml(part.title)}</li>`).join("")}</ul>`
    : `<p class="plan-only">기획만 맡고 구현은 팀원이 했습니다.</p>`;
  return `
    <article class="plan-card${hasMine ? " is-mine" : ""}">
      <p class="case-number">${stage.number}</p>
      <h4><button type="button" data-stage="${stage.id}">${escapeHtml(stage.title)}</button></h4>
      <p>${escapeHtml(stage.fun)}</p>
      ${chips}
      ${stage.caseId ? `<button type="button" class="text-link-button" data-plan-case="${stage.caseId}">파트 글 읽기 →</button>` : ""}
    </article>`;
}

function renderPlanHome() {
  const root = document.getElementById("plan-map");
  const base = planMap.base[0];
  root.innerHTML = `
    <div class="plan-bar">
      <div>
        <p class="plan-lead">기획은 전부 직접 했고, 색은 구현 담당입니다.</p>
        ${planLegend}
      </div>
      <div class="map-modes" role="group" aria-label="보기 선택">
        <button type="button" data-plan-mine="" aria-pressed="${!planState.onlyMine}" class="${planState.onlyMine ? "" : "is-active"}">전체</button>
        <button type="button" data-plan-mine="1" aria-pressed="${planState.onlyMine}" class="${planState.onlyMine ? "is-active" : ""}">직접 만든 것만</button>
      </div>
    </div>
    ${planMap.groups.map((group) => `
      <section class="plan-group is-${group.id}">
        <h3>${escapeHtml(group.title)}</h3>
        <div class="plan-row">${group.stages.map((id) => planCard(planStage(id))).join("")}</div>
      </section>`).join("")}
    <section class="plan-crossings">
      <h3>단계를 건너 이어지는 것</h3>
      <ul>${planMap.crossings.map((item) => `<li><span>${escapeHtml(stageLabel(planStage(item.from)))} → ${escapeHtml(stageLabel(planStage(item.to)))}</span>${escapeHtml(item.value)}</li>`).join("")}</ul>
    </section>
    <div class="map-base" id="plan-base">
      <span>모든 단계의 기반</span>
      <button type="button" class="map-chip is-${base.owner}" data-plan-base aria-expanded="${planState.showBase}">${escapeHtml(base.title)}</button>
    </div>
    ${planState.showBase ? partDetail(base, null) : ""}`;

  root.querySelectorAll("[data-stage]").forEach((button) => button.addEventListener("click", () => openStage(button.dataset.stage)));
  root.querySelectorAll("[data-plan-case]").forEach((button) => button.addEventListener("click", () => selectCase(button.dataset.planCase)));
  root.querySelectorAll("[data-plan-mine]").forEach((button) => button.addEventListener("click", () => {
    planState.onlyMine = Boolean(button.dataset.planMine);
    writeHash(homeHash());
    renderPlanHome();
  }));
  root.querySelector("[data-plan-base]").addEventListener("click", () => {
    planState.showBase = !planState.showBase;
    renderPlanHome();
  });
}

function partDetail(part, stage) {
  const name = (id) => stage.parts.find((item) => item.id === id).title;
  const incoming = stage ? stage.flows.filter((flow) => flow.to === part.id).map((flow) => `${flow.value} ← ${name(flow.from)}`) : [];
  const outgoing = stage ? stage.flows.filter((flow) => flow.from === part.id).map((flow) => `${flow.value} → ${name(flow.to)}`) : [];
  const row = (label, list) => (list.length ? `<dt>${label}</dt><dd>${list.map(escapeHtml).join("<br>")}</dd>` : "");
  const actions = [
    part.caseId ? `<button type="button" class="case-cta" data-plan-case="${part.caseId}">이 파트 읽기 · 기획부터 결과까지</button>` : "",
    part.codeNode && nodes[part.codeNode] ? `<button type="button" class="case-open" data-plan-code="${part.codeNode}">구조와 코드 보기</button>` : "",
  ].join("");
  return `
    <article class="map-detail is-${part.owner}">
      <h3>${escapeHtml(part.title)} <small>${ownerLabel[part.owner]}</small></h3>
      <dl>
        <dt>하는 일</dt><dd>${escapeHtml(part.does)}</dd>
        <dt>구현</dt><dd>${escapeHtml(part.by)}</dd>
        ${row("받는 값", incoming)}${row("넘기는 값", outgoing)}
        <dt>폴더</dt><dd><code>${escapeHtml(part.path)}</code></dd>
      </dl>
      ${actions ? `<div class="map-actions">${actions}</div>` : ""}
    </article>`;
}

function stageGraph(stage) {
  const narrow = window.matchMedia("(max-width: 860px)").matches;
  const boxes = stage.parts.map((part) => `  ${part.id}["${part.title}"]:::${part.owner}`);
  const lines = stage.flows.map((flow) => `  ${flow.from} -->|"${flow.value}"| ${flow.to}`);
  return [
    `flowchart ${narrow ? "TB" : "LR"}`, ...boxes, ...lines,
    "  classDef mine fill:#DF5D4B,color:#fff,stroke:#DF5D4B",
    "  classDef both fill:#fff,color:#333,stroke:#DF5D4B,stroke-width:2px,stroke-dasharray:5 3",
    "  classDef team fill:#fff,color:#333,stroke:#999",
  ].join("\n");
}

async function renderStage() {
  const stage = planStage(planState.stage);
  const root = els.stageView;
  const index = planMap.stages.indexOf(stage);
  const previous = planMap.stages[index - 1];
  const next = planMap.stages[index + 1];
  const group = planMap.groups.find((item) => item.stages.includes(stage.id));
  const title = (id) => stage.parts.find((part) => part.id === id).title;
  const incoming = planMap.stages.flatMap((from) => from.links.filter((link) => link.to === stage.id).map((link) => ({ id: from.id, value: link.value })));
  const linkRow = (id, arrow, value) => `<li><button type="button" class="map-chip" data-stage="${id}">${arrow} ${escapeHtml(stageLabel(planStage(id)))}</button><span>${escapeHtml(value)}</span></li>`;
  const part = stage.parts.find((item) => item.id === planState.part);
  const story = stage.caseId ? getCase(stage.caseId) : null;

  root.innerHTML = `
    <div class="plan-nav">
      <nav class="map-crumb" aria-label="위치"><button type="button" data-plan-home>기획 지도</button><span aria-hidden="true">›</span><span>${escapeHtml(stageLabel(stage))}</span></nav>
      <div class="plan-steps">
        ${previous ? `<button type="button" class="case-open" data-stage="${previous.id}">← ${escapeHtml(stageLabel(previous))}</button>` : ""}
        ${next ? `<button type="button" class="case-open" data-stage="${next.id}">${escapeHtml(stageLabel(next))} →</button>` : ""}
      </div>
    </div>
    <header class="stage-head${stage.media ? "" : " is-text-only"}">
      <div>
        <p class="case-number">${escapeHtml(group.title)} · ${stage.number}단계</p>
        <h2>${escapeHtml(stage.title)}</h2>
        <p>${escapeHtml(stage.fun)}</p>
        ${story ? `<button type="button" class="case-cta" data-plan-case="${story.id}">파트 글 읽기 · ${escapeHtml(story.step)}</button>` : ""}
      </div>
      ${stage.media ? `<div data-stage-media="${stage.media}"></div>` : ""}
    </header>
    <section class="stage-flow">
      <h3>구성과 오가는 값</h3>
      <div class="stage-graph" aria-hidden="true"></div>
      <details class="map-chain"><summary>오가는 값을 글로 보기</summary>
        <ul>${stage.flows.map((flow) => `<li><strong>${escapeHtml(title(flow.from))} → ${escapeHtml(title(flow.to))}</strong><span>${escapeHtml(flow.value)}</span></li>`).join("")}</ul>
      </details>
    </section>
    <section class="stage-parts">
      <h3>구성 요소</h3>
      <div class="map-nodes">${stage.parts.map((item) => `
        <button type="button" class="map-node is-${item.owner}${item === part ? " is-open" : ""}" data-part="${item.id}" aria-expanded="${item === part}">
          <strong>${escapeHtml(item.title)}</strong>
          <span>${escapeHtml(item.does)}</span>
          <small>${ownerLabel[item.owner]}</small>
        </button>`).join("")}</div>
      <div id="stage-part">${part ? partDetail(part, stage) : ""}</div>
      ${stage.extras ? `<div class="map-base"><span>그 밖의 구성</span>${stage.extras.map((item) => (item.codeNode
        ? `<button type="button" class="map-chip is-${item.owner}" data-plan-code="${item.codeNode}">${escapeHtml(item.title)}</button>`
        : `<span class="map-chip is-${item.owner}">${escapeHtml(item.title)}</span>`)).join("")}</div>` : ""}
      ${planLegend}
    </section>
    ${incoming.length + stage.links.length ? `<section class="stage-links">
      <h3>다른 단계와 이어지는 값</h3>
      <ul>${incoming.map((item) => linkRow(item.id, "←", item.value)).join("")}${stage.links.map((item) => linkRow(item.to, "→", item.value)).join("")}</ul>
    </section>` : ""}
    ${stage.moreMedia ? `<section class="stage-more"><h3>실행 화면</h3><div>${stage.moreMedia.map((key) => `<div data-stage-media="${key}"></div>`).join("")}</div></section>` : ""}`;

  root.querySelector("[data-plan-home]").addEventListener("click", () => setAppView("cases"));
  root.querySelectorAll("[data-stage]").forEach((button) => button.addEventListener("click", () => openStage(button.dataset.stage)));
  root.querySelectorAll("[data-stage-media]").forEach((holder) => putMedia(holder, evidence[holder.dataset.stageMedia]));
  root.querySelectorAll("[data-part]").forEach((button) => button.addEventListener("click", () => {
    planState.part = planState.part === button.dataset.part ? null : button.dataset.part;
    writeHash(stageHash());
    const open = stage.parts.find((item) => item.id === planState.part);
    root.querySelectorAll("[data-part]").forEach((item) => {
      item.classList.toggle("is-open", item.dataset.part === planState.part);
      item.setAttribute("aria-expanded", String(item.dataset.part === planState.part));
    });
    document.getElementById("stage-part").innerHTML = open ? partDetail(open, stage) : "";
  }));
  root.onclick = (event) => {
    const button = event.target.closest("[data-plan-case], [data-plan-code]");
    if (!button) return;
    if (button.dataset.planCase) selectCase(button.dataset.planCase);
    else {
      setAppView("code", { resetNode: false, updateHash: false });
      selectNode(button.dataset.planCode, { preserveScroll: false });
    }
  };

  const box = root.querySelector(".stage-graph");
  try {
    const { svg } = await mermaid.render(`stage-graph-${stage.id}`, stageGraph(stage));
    if (box.isConnected) {
      box.innerHTML = svg;
      box.querySelectorAll("g.node").forEach((shape) => {
        const id = (shape.id.match(/flowchart-(.+)-\d+$/) || [])[1];
        const card = root.querySelector(`[data-part="${id}"]`);
        if (!card) return;
        shape.addEventListener("click", () => {
          if (planState.part !== id) card.click();
          card.scrollIntoView({ block: "center" });
        });
      });
    }
  } catch (error) {
    box.hidden = true;
    root.querySelector(".map-chain").open = true;
  }
}

// 지도 주소(#stage, #systems, #map)를 연다. 지도 주소가 아니면 false.
function openPlanHash(hash) {
  const stageMatch = hash.match(/^#stage=([^/]+)(?:\/(.+))?$/);
  if (stageMatch && planStage(stageMatch[1])) {
    openStage(stageMatch[1], stageMatch[2], { updateHash: false });
    return true;
  }
  const mapMatch = hash.match(/^#map=([^/]+)(?:\/(.+))?$/);
  if (hash !== "#systems" && !mapMatch) return false;
  const [, first, second] = mapMatch || [];
  const target = legacyMapNodes[second] || (planStage(first) ? first : null);
  if (target) {
    const [stageId, partId] = target.split("/");
    openStage(stageId, partId, { updateHash: false });
    history.replaceState(null, "", stageHash());
    return true;
  }
  planState.onlyMine = first === "mine";
  planState.showBase = first === "base";
  setAppView("cases", { updateHash: false });
  document.getElementById(first === "base" ? "plan-base" : "plan-map").scrollIntoView();
  return true;
}
