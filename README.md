# Shield & Shot

왼손 방패로 막고 오른손으로 조준해 쏘며 몬스터 웨이브를 버티는 모바일 디펜스 슈팅입니다. 6인 팀의 팀장·PM으로 기획 전체를 맡았고 입력, 증강, 필드, 1대1 대전을 구현했습니다.

<a href="https://youtube.com/shorts/PGad_509g0w"><img src="assets/navigation/video-intro.jpg" width="400" alt="50초 게임 소개 영상 보기"></a> <a href="https://youtu.be/p6IyCVZkcaY"><img src="assets/navigation/video-portfolio.jpg" width="400" alt="포트폴리오 영상 보기"></a>

**[기획 지도 열기](https://sj97p.github.io/Shield-Shot-CodeMap/)** · [빌드 파일](https://drive.google.com/file/d/1q5mbOxxHbdVrnt2BMmELpDCsiamxqY8V/view?usp=sharing) · [구현 문서](docs/index.md)

| 기간 | 2026.06.04 ~ 2026.07.08 (데모 기준) |
|---|---|
| 인원 | 6인 팀 |
| 맡은 일 | 기획 전체, 팀장·PM, 입력·증강·필드·PvP 구현 |
| 기술 | Unity 6.3.6f1, C#, Photon Fusion, Unity Input System, ScriptableObject |

## 어떤 재미를 기획했나

**같은 라운드를 다시 해도 매번 다른 전투**가 되게 하는 것이 중심이었습니다. 전장에 들어온 플레이어가 지형을 보고 어디에 무엇을 쏠지 스스로 정하게 하고 싶었습니다.

- **막으면서 쏜다:** 왼손은 방패, 오른손은 조준을 맡아 결투사 같은 긴장감을 줍니다.
- **화살이 달라진다:** 고른 증강이 화살의 행동을 바꾸고 서로 조합됩니다.
- **전장이 반응한다:** 지형과 물웅덩이, 벽이 판마다 바뀌고 불·바람·얼음 화살이 지형과 반응합니다.
- **사람과도 겨룬다:** 같은 증강 구조로 상대 화살은 막고 내 화살은 맞히는 1대1 결투를 합니다.

## 만들면서 계속 따진 두 가지

매번 다른 전투를 만들려면 증강과 지형, 상황이 계속 늘어나야 합니다. 그래서 기능마다 두 가지를 물었습니다.

- **다음 것을 더할 때도 이 구조를 쓸 수 있나:** 증강이나 지형을 더할 때마다 기존 코드를 고쳐야 한다면 조합이 늘어날 수 없습니다.
- **플레이어가 느끼는 일에만 쓰고 있나:** 모바일에서 화살과 몬스터가 한꺼번에 움직입니다. 플레이에 보태지 않는 계산은 앞에서 덜어 냅니다.

| 기능 | 다시 쓰는 것 | 덜어 낸 것 |
|---|---|---|
| 양손 입력 | 입력을 받는 단계와 무기·방패에 전하는 단계를 따로 교체 | 손떨림처럼 뜻 없는 움직임 |
| 증강 | 같은 행동 단위를 여러 증강과 1대1에서 함께 사용 | 증강마다 화살 본체를 고치는 일 |
| 전장 | 지형, 벽, 속성 반응이 같은 칸 하나를 사용 | 칸마다 두는 오브젝트와 충돌체 |
| 1대1 결투 | 혼자 할 때의 증강 행동을 그대로 사용 | 증강 데이터를 통째로 보내는 일 |

## 기획 지도

[![기획 지도. 무기 얻기부터 1대1 결투까지 여덟 칸과 칸 사이를 오가는 값](assets/atlas-map.png)](https://sj97p.github.io/Shield-Shot-CodeMap/)

게임을 플레이 순서대로 여덟 칸으로 나누고 칸 사이를 오가는 값을 적었습니다. 지도를 누르면 칸마다 플레이 화면과 문제, 판단, 코드가 열립니다.

## 직접 만든 것

### 양손 입력

<img src="assets/evidence/two-hand-shield-aim.gif" width="240" alt="왼손으로 방패를 돌리며 오른손으로 조준하는 모바일 화면">

두 손이 엇갈려도 방패와 공격이 뒤바뀌지 않아야 했습니다. 터치를 시작한 위치로 역할을 정하고 손을 뗄 때까지 유지합니다. 손떨림은 입력이 들어오는 단계에서 걸러 조준과 방패까지 전해지지 않습니다.

뜻 없는 움직임을 앞에서 거르자 뒤에서 반복하던 계산도 줄었습니다. 같은 드래그를 10초씩 10번 재생해 비교했을 때, Galaxy S23+에서 입력 처리에 쓴 시간이 평균 360ms에서 123ms가 됐습니다. 게임 전체가 아니라 입력 처리만 잰 값입니다.

[코드 흐름](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=combat/input&code=flow) · [구현 문서](docs/systems/input-system-v2-refactoring.md) · [측정 방법과 원본 자료](docs/systems/input-system-v2-benchmark.md)

### 화살의 행동을 바꾸는 증강

<img src="assets/evidence/projectile-augment-result.gif" width="480" alt="증강을 고른 뒤 화살이 벽에 닿아 갈라지는 전투 화면">

고른 증강끼리 겹쳐야 판마다 다른 화살이 나옵니다. 그래서 효과를 화살 본체에 하나씩 써넣지 않고, 이동할 때와 부딪힐 때, 맞혔을 때 붙는 행동으로 나눴습니다. 쏘는 순간 화살에 조립하므로 효과끼리 조합되고, 팀원도 화살 본체를 고치지 않고 같은 방식으로 새 효과를 더했습니다. 난반사, 분열, 번개, 불, 얼음, 독, 바람 일곱 가지를 직접 만들었습니다.

[코드 흐름](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=augment/effects&code=flow) · [구현 문서](docs/systems/projectile-behavior-augment-injection.md)

### 화살에 반응하는 전장

<img src="assets/evidence/element-field-water-ice.gif" width="480" alt="얼음 화살을 맞은 물웅덩이가 이어진 곳까지 얼어붙는 화면">

처음에는 칸마다 오브젝트와 충돌체를 두는 방식을 검토했습니다. 칸이 많아 모바일에서 부담이 크고 칸의 경계에서 판정도 어긋나서, 전장을 칸 데이터로만 기억하게 했습니다. 지형과 벽, 속성 반응이 모두 이 칸을 쓰고, 화면은 바뀐 칸의 타일만 다시 그리며 끝난 타일은 재사용합니다.

 지형과 남아 있던 속성, 새로 온 속성이 만났을 때 어떤 반응이 날지는 규칙 한곳에서 정합니다. 얼음은 반경으로 자르지 않고 이어진 물 칸을 따라가며 얼려서, 플레이어가 결과를 예측하고 쏠 곳을 고를 수 있습니다.

[코드 흐름](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=reaction/cells&code=flow) · [구현 문서](docs/systems/element-field-grid.md)

### 1대1 결투

<img src="assets/evidence/pvp-augment-round.gif" width="400" alt="두 클라이언트가 라운드 사이에 증강을 고르고 싸우는 1대1 화면">

증강 데이터는 네트워크로 그대로 보낼 수 없어서 번호와 레벨만 묶어 보냅니다. 화살을 만드는 쪽은 그 번호로 혼자 할 때와 같은 행동을 찾아 붙입니다. 전장은 같은 시드로 두 화면에 똑같이 만들고, 피격과 연출은 두 화면에 같은 사건으로 보냅니다.

[코드 흐름](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=duel/pvpProjectile&code=flow) · [구현 문서](docs/systems/pvp-network-projectile-sync.md)

## 누가 무엇을 만들었나

| 담당 | 내용 |
|---|---|
| 직접 구현 | 양손 입력, 화살 효과 7종과 행동 구조, 랜덤 필드, 속성 반응, 상태 이상, 1대1 매칭과 네트워크 전투 |
| 함께 구현 | 씬 전환, 증강 선택 화면, 조준선과 화살 본체, 대전 방패 |
| 팀원 구현 | 로그인·서버 저장, 뽑기, 소지품, 상점·광고, 몬스터·웨이브, 무기·방패, 타격감 연출, 그 밖의 효과, 아트 |

## 코드 구성

폴더 하나가 기능 영역 하나입니다. 위에서 아래로만 참조하는 것을 원칙으로 삼고, 아래에서 위로 알릴 일은 `Core`의 알림 통로로 전합니다.

```mermaid
flowchart TB
  TOP["Scenes · UI<br/>씬 준비, 로비·전투·결과 화면"] --> NET["Network<br/>매칭, 1대1 대전"]
  NET --> GAME["GameplayCore<br/>무기·투사체·증강·전장·몬스터"]
  INPUT["InputSystemV2<br/>양손 입력 해석"] --> GAME
  GAME --> DATA["DataManagement<br/>소지품·뽑기·상점, 표 데이터"]
  DATA --> BACK["Backend<br/>로그인, 서버 저장"]
  GAME -.->|"체력·웨이브 알림"| BUS["Core<br/>씬 전환·설정·오브젝트 풀, 알림 통로, 공통 계산"]
  DATA -.->|"재화 알림"| BUS
  TOP -.->|"알림을 받음"| BUS
```

한 클래스는 한 가지 일만 맡깁니다. 칸 좌표와 벽 반사, 무작위 고르기처럼 기획을 모르는 계산은 값만 받는 작은 부품으로 `Core`에 두고 전장과 무기, 대전 코드가 함께 씁니다. 속성 반응, 조준선의 반사 횟수, 증강 후보 거르기처럼 규칙이 담긴 판단도 따로 떼어, 쓰는 쪽은 결과만 받습니다.

이 저장소의 `src`에는 직접 만든 부분을 중심으로 코드만 담았습니다. 자세한 설계는 [구현 문서](docs/index.md)에 있습니다.
