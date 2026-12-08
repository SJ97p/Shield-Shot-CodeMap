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
    <td><a href="https://sj97p.github.io/Shield-Shot-CodeMap/"><img src="assets/navigation/code-map-link.svg" width="420" alt="인터랙티브 코드맵"></a></td>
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

## 전체 기획: 같은 라운드, 다른 전투

같은 라운드를 다시 해도 매번 다른 경험이 되게 하는 것이 기획의 중심이었습니다. 플레이어가 전장에 들어오자마자 지형을 보고 "여기서 이렇게 하면 유리하겠다"는 전략을 떠올리게 만들고 싶었습니다.

- **양손 조작:** 왼손으로 막고 오른손으로 쏘는 모습이 콜로세움의 결투사 같기를 바랐습니다. 세운 전략대로 정확히 움직일 수 있어야 했습니다.
- **증강:** 웨이브마다 고르는 증강과 무기·속성을 조합해 적을 쓸어버리는 쾌감을 노렸습니다.
- **랜덤 필드와 속성 반응:** 판마다 지형·물웅덩이·벽이 달라지고, 불·바람·얼음 화살이 지형과 반응해 전장이 바뀝니다.
- **무기 뽑기:** 뽑은 무기의 속성·스킬이 증강과 같은 방식으로 화살에 붙어, 무엇을 뽑았느냐가 전투 방식을 바꾸게 했습니다.
- **랜덤 몬스터 스폰:** 같은 라운드도 다른 상황이 되게 했습니다.
- **1대1 PvP:** 증강과 무기 속성에 따라 상대를 다르게 공략하고, 상대 화살은 막고 내 화살은 맞히는 짜릿함을 노렸습니다. 데모에서는 증강까지 1대1에 적용했고, 무기 속성 화살은 붙이지 못했습니다.

### 차별성과 타겟층

- **차별성:** 양손에 역할을 나눠 왼손으로 막고 오른손으로 쏘는 조작, 그리고 증강·랜덤 몬스터 스폰·바뀌는 전장으로 같은 라운드를 다시 도전해도 다른 경험을 주는 것입니다.
- **타겟층:** 전장을 읽고 전략을 세우는 사람, 그 전장에서 막고 쏘는 전투의 손맛을 원하는 사람, 증강·무기·속성을 조합해 적을 쓸어버리는 쾌감을 원하는 사람을 함께 노렸습니다.

## 시스템 구조에서 내가 맡은 부분

기획은 전부 직접 했고, 칸 색은 구현 담당입니다(빨간 칸 직접 구현, 점선 칸 뼈대 직접 + 팀원, 흰 칸 팀원 구현). 한 판의 순서대로 여섯 축을 놓았고, 아래 띠는 모든 축을 받치는 기반입니다. 뽑은 무기의 속성·스킬은 증강과 같은 방식으로 화살에 붙고, 화살이 바꾼 전장은 다시 다음 화살에 영향을 줍니다. 직접 맡은 파트는 아래 [맡은 파트](#맡은-파트) 표에서 코드맵의 파트 화면으로 이어지고, 축을 눌러 하위 구조와 코드까지 보는 지도는 [코드맵 부록](https://sj97p.github.io/Shield-Shot-CodeMap/#systems)에 있습니다.

```mermaid
flowchart TB
  subgraph PLAY["한 판의 순서"]
    direction LR
    subgraph A1["1 무기 얻기 · 뒤끝 서버"]
      direction TB
      LOGIN["로그인·서버 저장"]:::team
      GACHA["무기·방패 뽑기"]:::team
      INV["인벤토리·장착"]:::team
      SHOP["상점·광고"]:::team
    end
    subgraph A2["2 전장 열기"]
      direction TB
      FIELD["랜덤 필드 생성"]:::mine
      MON["몬스터·웨이브"]:::team
    end
    subgraph A3["3 막고 쏘기"]
      direction TB
      INPUT["양손 입력 V1 → V2"]:::mine
      WEAPON["무기·방패·차징"]:::team
      JUICE["타격감 연출"]:::team
    end
    subgraph A4["4 증강으로 강해지기"]
      direction TB
      PICK["증강 선택 UI"]:::both
      AUG["증강·투사체 행동 구조"]:::mine
      FX["화살 효과 7종<br/>난반사·분열·번개<br/>불·얼음·독·바람"]:::mine
      FX2["그 밖의 효과·무기 스킬"]:::team
    end
    subgraph A5["5 전장이 반응한다"]
      direction TB
      REACT["속성 필드 반응"]:::mine
      STATUS["상태이상"]:::mine
      VFX["상태·필드 VFX 연결"]:::mine
    end
    subgraph A6["6 1대1 결투"]
      direction TB
      MATCH["1대1 매칭"]:::mine
      PVP["네트워크 전투"]:::mine
    end
    LOGIN ~~~ GACHA ~~~ INV ~~~ SHOP
    FIELD ~~~ MON
    INPUT ~~~ WEAPON ~~~ JUICE
    PICK ~~~ AUG ~~~ FX ~~~ FX2
    REACT ~~~ STATUS ~~~ VFX
    MATCH ~~~ PVP
    A1 --> A2 --> A3 --> A4 --> A5 --> A6
    A5 -.->|"남은 속성 칸이 다음 화살에 영향"| A4
  end
  subgraph BASE["기반"]
    direction LR
    SCENE["씬 전환 구조"]:::both
    SET["설정·사운드"]:::mine
  end
  PLAY ~~~ BASE
  classDef mine fill:#DF5D4B,color:#fff,stroke:#DF5D4B
  classDef both fill:#fff,color:#333,stroke:#DF5D4B,stroke-width:2px,stroke-dasharray:5 3
  classDef team fill:#fff,color:#333,stroke:#999
```

| 구분 | 내용 |
|---|---|
| 직접 구현 (빨간 칸) | 양손 입력 V1 → V2, 증강·투사체 행동 구조, 화살 효과 7종(난반사·분열·번개·불·얼음·독·바람), 랜덤 필드 생성, 속성 필드 반응, 상태이상, 상태·필드 VFX 연결, 1대1 매칭, 1대1 네트워크 전투, 설정·사운드(사운드는 Suno로 직접 제작·뼈대 구현, 게임 적용은 팀원) |
| 뼈대 직접 + 팀원 (점선 칸) | 씬 전환 구조(서버 연동·로딩 화면은 팀원), 증강 선택 UI(카드 2장·선택 연출은 직접, 리롤·닫기·바인딩은 팀원) |
| 팀원 구현 (흰 칸) | 로그인·서버 저장(뒤끝), 무기·방패 뽑기(뒤끝 서버 함수), 인벤토리·장착, 상점·광고, 몬스터·웨이브, 무기·방패·차징, 타격감 연출, 그 밖의 효과·무기 스킬, 아트 |
| 팀장·PM | 기획을 작업 단위로 나누고 일정과 진행을 관리했습니다. 개발 전에 전체 구조를 다이어그램과 인터페이스로 먼저 그려 팀이 그 위에서 개발하게 했고, 그럼에도 투사체·몬스터 쪽은 구조를 맞추기 어려워 개발 중에 설명을 거듭하며 맞췄습니다([개발 전 설계 다이어그램](docs/initial-design.md)). |

## 맡은 파트

각 파트를 어떤 재미로 기획했고, 어떻게 만들었고, 만들며 생긴 문제를 어떻게 판단해 풀었는지는 코드맵의 파트 화면에서 읽을 수 있습니다.

| 파트 | 노린 재미 | 맡은 범위 | 코드맵 |
|---|---|---|---|
| 양손 조작 | 왼손으로 막고 오른손으로 조준해 쏘며, 세운 전략대로 움직이는 결투의 긴장감을 노렸습니다. | 양손 입력 V1 → V2 | [파트 읽기](https://sj97p.github.io/Shield-Shot-CodeMap/#case=input-v1-v2) |
| 증강 | 웨이브마다 증강을 골라 무기·속성과 조합해 적을 쓸어버리는 쾌감을 주고 싶었습니다. | 증강 선택 UI(카드·선택 연출), 증강·투사체 행동 구조, 화살 효과 7종 | [파트 읽기](https://sj97p.github.io/Shield-Shot-CodeMap/#case=projectile-augment) |
| 랜덤 필드와 속성 반응 | 같은 라운드에서도 지형을 보고 판마다 다른 전략을 떠올리게 하고 싶었습니다. | 랜덤 필드 생성, 속성 필드 반응, 상태이상, 피격·상태·필드 VFX 연결 | [파트 읽기](https://sj97p.github.io/Shield-Shot-CodeMap/#case=grid-cell) |
| 1대1 결투 | 증강과 무기 속성으로 상대를 다르게 공략하며, 상대 화살은 막고 내 화살은 맞히는 짜릿함을 노렸습니다. | 1대1 매칭, 1대1 네트워크 전투 | [파트 읽기](https://sj97p.github.io/Shield-Shot-CodeMap/#case=fusion-pvp) |
