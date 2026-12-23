# Shield & Shot

**Shield & Shot**은 왼손으로 방패를 들어 막고 오른손으로 조준해 쏘며 몬스터 웨이브를 버티는 Unity 기반 모바일 하이퍼캐주얼 슈팅 게임입니다. 기획 전체를 직접 맡았고, 6인 팀의 팀장·PM으로 개발했습니다.

![증강이 적용된 투사체 전투](assets/evidence/projectile-augment-result.gif)

<table>
  <tr>
    <td><a href="https://youtube.com/shorts/PGad_509g0w"><img src="assets/navigation/intro-video-link.svg" width="420" alt="50초 게임 소개 영상"></a></td>
    <td><a href="https://youtu.be/p6IyCVZkcaY"><img src="assets/navigation/portfolio-video-link.svg" width="420" alt="포트폴리오 영상"></a></td>
  </tr>
  <tr>
    <td><a href="https://drive.google.com/file/d/1q5mbOxxHbdVrnt2BMmELpDCsiamxqY8V/view?usp=sharing"><img src="assets/navigation/build-download-link.svg" width="420" alt="빌드 파일 다운로드"></a></td>
    <td><a href="https://sj97p.github.io/Shield-Shot-CodeMap/"><img src="assets/navigation/code-map-link.svg" width="420" alt="인터랙티브 기획 지도와 코드맵"></a></td>
  </tr>
</table>

## 프로젝트 개요

| 항목 | 내용 |
|---|---|
| 프로젝트 | Shield & Shot |
| 장르 | 모바일 하이퍼캐주얼 디펜스 슈팅 |
| 기간 | 2026.06.04 ~ 2026.07.08 (데모 기준) |
| 인원 | 6인 팀 프로젝트 |
| 역할 | 기획 전체 / 팀장·PM / 입력·증강·필드·PvP 구현 |
| 엔진 / 언어 | Unity 6.3.6f1 / C# |
| 핵심 기술 | Photon Fusion, Unity Input System, ScriptableObject, URP, VFX Graph |

## 기획한 재미: 같은 라운드, 다른 전투

같은 라운드를 다시 해도 매번 다른 경험이 되게 하는 것이 기획의 중심이었습니다. 플레이어가 전장에 들어오자마자 지형을 보고 "여기서 이렇게 하면 유리하겠다"는 전략을 떠올리게 만들고 싶었습니다.

- **양손 조작:** 왼손으로 막고 오른손으로 쏘는 모습이 콜로세움의 결투사 같기를 바랐습니다. 세운 전략대로 정확히 움직일 수 있어야 했습니다.
- **증강:** 웨이브를 버티며 고르는 증강과 무기·속성을 조합해 적을 쓸어버리는 쾌감을 노렸습니다.
- **랜덤 필드와 속성 반응:** 판마다 지형·물웅덩이·벽이 달라지고, 불·바람·얼음 화살이 지형과 반응해 전장이 바뀝니다.
- **무기 뽑기:** 뽑은 무기의 속성은 증강과 같은 구조로 화살에 붙고 스킬은 따로 발동해, 무엇을 뽑았느냐가 전투 방식을 바꾸게 했습니다.
- **랜덤 몬스터 스폰:** 같은 라운드도 다른 상황이 되게 했습니다.
- **1대1 PvP:** 증강과 무기 속성에 따라 상대를 다르게 공략하고, 상대 화살은 막고 내 화살은 맞히는 짜릿함을 노렸습니다. 데모에서는 증강까지 1대1에 적용했고, 무기 속성 화살은 붙이지 못했습니다.

### 차별성과 타겟층

- **차별성:** 양손에 역할을 나눠 왼손으로 막고 오른손으로 쏘는 조작, 그리고 증강·랜덤 몬스터 스폰·바뀌는 전장으로 같은 라운드를 다시 도전해도 다른 경험을 주는 것입니다.
- **타겟층:** 전장을 읽고 전략을 세우는 사람, 그 전장에서 막고 쏘는 전투의 손맛을 원하는 사람, 증강·무기·속성을 조합해 적을 쓸어버리는 쾌감을 원하는 사람을 함께 노렸습니다.

## 기획 지도: 한 판의 흐름과 맡은 부분

게임을 플레이 순서대로 여덟 단계로 나눠 기획했습니다. 기획은 전부 직접 했고, 칸 색은 구현 담당입니다(빨간 칸 직접 구현, 점선 칸 직접 + 팀원, 흰 칸 팀원 구현). 뽑은 무기의 속성은 증강과 같은 구조로 화살에 붙고, 화살이 바꾼 전장은 다시 다음 화살에 영향을 줍니다. 단계를 눌러 구성 요소와 오가는 값, 코드까지 보는 지도는 [코드맵 첫 화면](https://sj97p.github.io/Shield-Shot-CodeMap/)에 있습니다.

```mermaid
flowchart TB
  subgraph BEFORE["판에 들어가기 전"]
    direction LR
    subgraph S1["1 무기 얻기"]
      direction LR
      LOGIN["로그인·서버 저장"]:::team
      GACHA["무기·방패 뽑기"]:::team
      INV["인벤토리·장착"]:::team
      SHOP["상점·광고"]:::team
    end
    subgraph S2["2 판 고르기"]
      direction TB
      SCENE["씬 전환 구조"]:::both
    end
    LOGIN ~~~ GACHA ~~~ INV ~~~ SHOP
    S1 --> S2
  end
  subgraph ROUND["한 판"]
    direction LR
    subgraph S3["3 전장 열기"]
      direction TB
      FIELD["랜덤 필드 생성"]:::mine
      SPAWN["웨이브 구성·몬스터"]:::team
    end
    subgraph S4["4 막고 쏘기"]
      direction TB
      INPUT["양손 입력 V1 → V2"]:::mine
      SHOT["조준·화살 본체"]:::both
      WEAPON["무기·방패·차징"]:::team
      JUICE["타격감 연출"]:::team
    end
    subgraph S5["5 증강으로 강해지기"]
      direction TB
      PICK["증강 선택 UI"]:::both
      AUG["증강·투사체 행동 구조"]:::mine
      FX["화살 효과 7종<br/>난반사·분열·번개<br/>불·얼음·독·바람"]:::mine
      FX2["그 밖의 효과·무기 스킬"]:::team
    end
    subgraph S6["6 전장이 반응한다"]
      direction TB
      REACT["속성 필드 반응"]:::mine
      STATUS["상태이상"]:::mine
      VFX["상태·필드 VFX 연결"]:::mine
    end
    subgraph S7["7 웨이브 버티기"]
      direction TB
      WAVE["웨이브 진행·승패·보상"]:::team
      ATTACK["몬스터·보스 공격"]:::team
    end
    FIELD ~~~ SPAWN
    INPUT ~~~ SHOT ~~~ WEAPON ~~~ JUICE
    PICK ~~~ AUG ~~~ FX ~~~ FX2
    REACT ~~~ STATUS ~~~ VFX
    WAVE ~~~ ATTACK
    S3 --> S4 --> S5 --> S6 --> S7
    S6 -.->|"남은 속성 칸이 다음 화살에 영향"| S5
  end
  subgraph VERSUS["사람과 겨루기"]
    direction LR
    subgraph S8["8 1대1 결투"]
      direction LR
      MATCH["1대1 매칭"]:::mine
      PVP["네트워크 전투"]:::mine
      PSHIELD["대전 방패"]:::both
    end
    MATCH ~~~ PVP ~~~ PSHIELD
  end
  BEFORE --> ROUND
  BEFORE --> VERSUS
  ROUND ~~~ VERSUS
  classDef mine fill:#DF5D4B,color:#fff,stroke:#DF5D4B
  classDef both fill:#fff,color:#333,stroke:#DF5D4B,stroke-width:2px,stroke-dasharray:5 3
  classDef team fill:#fff,color:#333,stroke:#999
```

그림에 없는 연결도 있습니다. 장착한 무기와 방패는 한 판과 1대1 결투에서 함께 쓰고, 결투에서는 같은 증강 구조로 라운드 사이에 증강을 새로 고릅니다. 웨이브를 버티며 번 골드와 새로 열린 스테이지는 다음 판을 고를 때 쓰입니다. 설정·사운드는 모든 단계의 기반이라 그림에서 뺐습니다.

| 구분 | 내용 |
|---|---|
| 직접 구현 (빨간 칸) | 양손 입력 V1 → V2, 증강·투사체 행동 구조, 화살 효과 7종(난반사·분열·번개·불·얼음·독·바람), 랜덤 필드 생성, 속성 필드 반응, 상태이상, 상태·필드 VFX 연결, 1대1 매칭, 1대1 네트워크 전투, 설정·사운드(사운드는 Suno로 직접 제작·뼈대 구현, 게임 적용은 팀원) |
| 직접 + 팀원 (점선 칸) | 씬 전환 구조(서버 연동·로딩 화면은 팀원), 증강 선택 UI(카드 2장·선택 연출은 직접, 리롤·닫기·바인딩은 팀원), 조준·화살 본체(처음 만든 것은 팀원, 행동을 붙이는 구조와 조준 기준은 직접), 대전 방패(생성·장착 정보 공유는 직접, 각도 동기화·반사는 팀원과 함께) |
| 팀원 구현 (흰 칸) | 로그인·서버 저장(뒤끝), 무기·방패 뽑기(뒤끝 서버 함수), 인벤토리·장착, 상점·광고, 몬스터·웨이브, 무기·방패·차징, 타격감 연출, 그 밖의 효과·무기 스킬, 아트 |
| 팀장·PM | 기획을 작업 단위로 나누고 일정과 진행을 관리했습니다. 개발 전에 전체 구조를 다이어그램과 인터페이스로 먼저 그려 팀이 그 위에서 개발하게 했고, 그럼에도 투사체·몬스터 쪽은 구조를 맞추기 어려워 개발 중에 설명을 거듭하며 맞췄습니다([개발 전 설계 다이어그램](docs/initial-design.md)). |

### 기획 지도에서 코드로

단계 이름을 누르면 그 단계의 구성과 오가는 값이, 코드 이름을 누르면 그 코드의 역할과 전문이 열립니다. 코드 화면 위쪽에서 맡은 기획 단계로 다시 돌아갈 수 있습니다.

| 단계 | 직접 만든 부분 → 코드 |
|---|---|
| [1 무기 얻기](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=obtain) | 기획만 맡고 구현은 팀원이 했습니다. |
| [2 판 고르기](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=select) | 씬 전환(직접 + 팀원) → [`SceneFlowManager`](https://sj97p.github.io/Shield-Shot-CodeMap/#code=SceneFlowManager) |
| [3 전장 열기](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=arena) | 지형 → [`ArenaTerrainPainter`](https://sj97p.github.io/Shield-Shot-CodeMap/#code=ArenaTerrainPainter) · 벽과 카메라 → [`ArenaRandomReflectWallBuilder`](https://sj97p.github.io/Shield-Shot-CodeMap/#code=ArenaRandomReflectWallBuilder) · 전장 칸 → [`ElementFieldGrid`](https://sj97p.github.io/Shield-Shot-CodeMap/#code=ElementFieldGrid) |
| [4 막고 쏘기](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=combat) | 양손 입력 → [`CombatPointerRouter`](https://sj97p.github.io/Shield-Shot-CodeMap/#code=CombatPointerRouter) · 조준(직접 + 팀원) → [`AimLineRenderer`](https://sj97p.github.io/Shield-Shot-CodeMap/#code=AimLineRenderer) · 투사체(직접 + 팀원) → [`ProjectileBase`](https://sj97p.github.io/Shield-Shot-CodeMap/#code=ProjectileBase) |
| [5 증강으로 강해지기](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=augment) | 증강 효과(직접 + 팀원) → [`ProjectileBehaviorSO`](https://sj97p.github.io/Shield-Shot-CodeMap/#code=ProjectileBehaviorSO) · 효과를 화살에 붙이기(직접 + 팀원) → [`ProjectileShooter`](https://sj97p.github.io/Shield-Shot-CodeMap/#code=ProjectileShooter) |
| [6 전장이 반응한다](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=reaction) | 칸의 반응 → [`ElementReactionResolver`](https://sj97p.github.io/Shield-Shot-CodeMap/#code=ElementReactionResolver) · 상태 이상 → [`StatusEffectController`](https://sj97p.github.io/Shield-Shot-CodeMap/#code=StatusEffectController) · 화면 효과 → [`ElementFieldVisualController`](https://sj97p.github.io/Shield-Shot-CodeMap/#code=ElementFieldVisualController) |
| [7 웨이브 버티기](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=wave) | 기획만 맡고 구현은 팀원이 했습니다. |
| [8 1대1 결투](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=duel) | 매칭 → [`NetworkMatchManager`](https://sj97p.github.io/Shield-Shot-CodeMap/#code=NetworkMatchManager) · 경기 진행 → [`PvpMatchStateController`](https://sj97p.github.io/Shield-Shot-CodeMap/#code=PvpMatchStateController) · 대전 투사체 → [`NetworkProjectileFireHandler`](https://sj97p.github.io/Shield-Shot-CodeMap/#code=NetworkProjectileFireHandler) · 대전 캐릭터 → [`PvpWeaponHitTarget`](https://sj97p.github.io/Shield-Shot-CodeMap/#code=PvpWeaponHitTarget) · 대전 화면 → [`PvpBattleHudPresenter`](https://sj97p.github.io/Shield-Shot-CodeMap/#code=PvpBattleHudPresenter) |

## 맡은 파트

각 파트를 어떤 재미로 기획했고, 어떻게 만들었고, 만들며 생긴 문제를 어떻게 판단해 풀었는지는 코드맵의 파트 화면에서 읽을 수 있습니다.

| 파트 | 단계 | 노린 재미 | 맡은 범위 | 코드맵 |
|---|---|---|---|---|
| 양손 조작 | 4 막고 쏘기 | 왼손으로 막고 오른손으로 조준해 쏘며, 세운 전략대로 움직이는 결투의 긴장감을 노렸습니다. | 양손 입력 V1 → V2 | [파트 읽기](https://sj97p.github.io/Shield-Shot-CodeMap/#case=input-v1-v2) |
| 증강 | 5 증강으로 강해지기 | 웨이브를 버티며 증강을 골라 무기·속성과 조합해 적을 쓸어버리는 쾌감을 주고 싶었습니다. | 증강 선택 UI(카드·선택 연출), 증강·투사체 행동 구조, 화살 효과 7종 | [파트 읽기](https://sj97p.github.io/Shield-Shot-CodeMap/#case=projectile-augment) |
| 랜덤 필드와 속성 반응 | 3 전장 열기 · 6 전장이 반응한다 | 같은 라운드에서도 지형을 보고 판마다 다른 전략을 떠올리게 하고 싶었습니다. | 랜덤 필드 생성, 속성 필드 반응, 상태이상, 피격·상태·필드 VFX 연결 | [파트 읽기](https://sj97p.github.io/Shield-Shot-CodeMap/#case=grid-cell) |
| 1대1 결투 | 8 1대1 결투 | 증강과 무기 속성으로 상대를 다르게 공략하며, 상대 화살은 막고 내 화살은 맞히는 짜릿함을 노렸습니다. | 1대1 매칭, 1대1 네트워크 전투(대전 방패의 각도 동기화·반사는 팀원과 함께) | [파트 읽기](https://sj97p.github.io/Shield-Shot-CodeMap/#case=fusion-pvp) |

## 코드 구성

폴더 하나가 기능 영역 하나입니다. 화면은 전투를 알지만 전투는 화면을 모르도록, 위에서 아래로만 참조하게 나눴습니다. 아래에서 위로 알릴 일은 이벤트나 인터페이스로 전합니다.

```mermaid
flowchart TB
  TOP["Scenes · UI<br/>씬 준비, 로비·전투·결과 화면"] --> NET["Network<br/>매칭, 1대1 대전"]
  NET --> GAME["GameplayCore<br/>무기·투사체·증강·전장·몬스터"]
  INPUT["InputSystemV2<br/>양손 입력 해석"] --> GAME
  GAME --> DATA["DataManagement<br/>소지품·뽑기·상점, 표 데이터"]
  DATA --> BACK["Backend<br/>로그인, 서버 저장"]
  GAME -.->|"체력·웨이브 알림"| BUS["Core<br/>씬 전환·설정·오브젝트 풀, 알림 통로"]
  DATA -.->|"재화 알림"| BUS
  TOP -.->|"알림을 받음"| BUS
```

서버 저장 데이터를 담은 `BackendGameData` 하나만 아직 `DataManagement`를 거꾸로 참조합니다.

### 파트별 코드 흐름

| 파트 | 코드 흐름 | 이렇게 나눈 이유 |
|---|---|---|
| 양손 조작 | `UnityPointerInputDriver` → `PointerMovementThresholdFilter` → `CombatPointerRouter` → `AttackGestureInterpreter`·`DefenseGestureInterpreter` → `WeaponAttackInputAdapter`·`ShieldDefenseInputAdapter` | 입력을 받는 일, 왼손·오른손을 가르는 일, 무기에 전하는 일을 따로 고칠 수 있습니다. |
| 증강 | `AugmentPopupUI` → `AugmentManager` → `PlayerStatus` → `ProjectileShooter` → `ProjectileBehaviorSO` → `ProjectileBase` | 효과가 쏘는 순간 화살에 붙어, 화살 코드를 고치지 않고 새 증강을 더할 수 있습니다. |
| 랜덤 필드 | `ArenaTerrainPainter` → `ElementFieldGrid`(지형·물웅덩이를 칸에 기록), `ElementFieldGrid` → `ArenaRandomReflectWallBuilder`(칸 좌표로 벽을 배치) | 지형·벽·속성이 같은 칸 좌표를 써서, 놓을 자리와 반응할 자리를 한 기준으로 계산합니다. |
| 속성 반응 | `FieldPaintMovementBehavior` → `ElementFieldGrid`(반응 규칙은 `ElementReactionResolver`) → `ElementFieldEffectSystem` → `StatusEffectController` | 반응 규칙은 한곳에서 정하고, 화면 효과와 상태 이상은 칸의 결과만 읽습니다. |
| 1대1 결투 | `NetworkMatchManager` → `NetworkWeaponManager` → `NetworkProjectileFireHandler`(증강은 `NetworkProjectileAugmentApplier`가 붙임) → `NetworkProjectileActor` → `PvpWeaponHitTarget` → `PvpWeaponHealth` | 발사와 피격만 네트워크용으로 바꾸고, 증강 효과는 싱글과 같은 `ProjectileBehaviorSO`를 씁니다. |
