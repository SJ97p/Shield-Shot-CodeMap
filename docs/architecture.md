# 전체 구조 — 한 판의 순서로 본 여섯 축

기획은 전부 직접 했고, 구현은 핵심 전투 시스템과 1대1 대전을 맡았습니다. 이 문서는 [시스템 지도](https://sj97p.github.io/Shield-Shot-CodeMap/#systems)를 글로 옮긴 것입니다. 직접 맡은 부분만 모은 지도는 [내가 맡은 부분](https://sj97p.github.io/Shield-Shot-CodeMap/#map=mine)에 있습니다.

## 의도 — 어떤 경험을 주고 싶었나

같은 라운드를 다시 해도 매번 다른 경험이 되게 하는 것이 기획의 중심이었습니다. 그 아래 다섯 가지 기획 축(DES)을 두었습니다.

| 축 | 주고 싶었던 경험 |
|---|---|
| DES-01 | 같은 라운드, 다른 전투 |
| DES-02 | 결투사 같은 양손 조작 |
| DES-03 | 고를 때마다 다른 무기가 되는 증강 |
| DES-04 | 상대 화살은 막고 내 화살은 맞히는 결투 |
| DES-05 | 뽑은 무기가 전투 방식을 바꾼다 |

## 설계 — 한 판의 순서로 나눈 여섯 축

| 순서 | 축 | 기획 축 | 직접 구현한 부분 | 문서 |
|---|---|---|---|---|
| 1 | 무기 얻기 | DES-05 | 없음(기획만, 구현은 팀원) | — |
| 2 | 전장 열기 | DES-01 | 랜덤 필드 생성 | [시드 기반 전장 생성](systems/seed-based-arena-generation.md) |
| 3 | 막고 쏘기 | DES-02 | 양손 입력 V1 → V2 | [Input V1 → V2](systems/input-system-v2-refactoring.md) · [입력 벤치마크](systems/input-system-v2-benchmark.md) · [조준선과 실제 판정](systems/projectile-aim-prediction.md) |
| 4 | 증강으로 강해지기 | DES-03 | 증강·투사체 행동 구조, 화살 효과 7종, 증강 선택 UI(뼈대) | [투사체 행동 조립 구조](systems/projectile-behavior-augment-injection.md) |
| 5 | 전장이 반응한다 | DES-01·05 | 속성 필드 반응, 상태이상, 상태·필드 VFX 연결 | [칸 단위 속성 필드](systems/element-field-grid.md) |
| 6 | 1대1 결투 | DES-04 | 1대1 매칭, 네트워크 전투 | [PvP 화살 동기화](systems/pvp-network-projectile-sync.md) · [피격 판정 복구](systems/pvp-hit-detection-recovery.md) · [무기·방패 생성](systems/network-weapon-shield-spawn.md) · [복구 회고](systems/pvp-network-recovery-postmortem.md) |
| 기반 | 씬 전환·설정 | — | 씬 전환 구조(뼈대), 설정·사운드 | [씬 전환 구조](systems/scene-context-flow.md) |

## 구조 — 축 사이의 연결

직접 만든 부분 사이의 연결입니다. 모든 선은 코드에서 확인했습니다.

```mermaid
flowchart LR
    INPUT["양손 입력 V2"] -->|"팀원 무기 시스템을 거쳐"| AUG["증강·투사체 행동 구조"]
    PICK["증강 선택 UI"] --> AUG
    AUG --> FX["화살 효과 7종"]
    GEN["랜덤 필드 생성"] -->|"지형을 칸에 기록"| REACT["속성 필드 반응"]
    FX -->|"화살이 칸을 칠함"| REACT
    REACT -.->|"남은 속성 칸이 다음 화살에 영향"| FX
    REACT --> STATUS["상태이상"]
    FX -->|"독"| STATUS
    STATUS --> VFX["상태·필드 VFX"]
    MATCH["1대1 매칭"] --> PVP["네트워크 전투"]
    AUG -->|"증강 코드·레벨 묶음"| PVP
```

## 만들며 막힌 문제와 해결

- **문제:** 혼자 하는 전투와 Photon Fusion PvP는 화살의 생성·소멸 흐름이 달라, 혼자 할 때 되던 증강·피해·연출이 PvP에서 빠졌습니다.<br>
  **해결:** 둘을 같은 코드로 억지로 합치지 않고, 흐름이 다른 부분은 나눴습니다. 대신 피해·행동·증강 묶음·연출 종류처럼 같아야 하는 기준은 명시적인 데이터로 넘겼습니다([PvP 화살 동기화](systems/pvp-network-projectile-sync.md)).
- **문제:** 진행 중인 팀 프로젝트라 병합 뒤 PvP 기능이 깨지는 일이 반복됐습니다.<br>
  **해결:** 임시 우회 대신 원래 설계 방향(칸 좌표 기준 생성, ID 기반 프리팹 복구, 네트워크 사건으로 연출 전달)을 기준으로 되살렸습니다([복구 회고](systems/pvp-network-recovery-postmortem.md)).

## 설계 원칙

- Unity Inspector 누락이나 프리팹 설정 차이가 런타임 전체 실패로 이어지지 않도록 대체값과 방어 로직을 둡니다.
- 입력 V2는 단계마다 바뀌는 이유를 나누고(SRP), 작은 인터페이스(ISP)와 생성 지점의 의존성 조립(DIP)으로 Unity 컴포넌트끼리의 직접 결합을 줄였습니다.
- 추상화는 모든 클래스에 두지 않고, 대체 구현·정책 교환·테스트 대역이 필요한 경계에만 두었습니다.

## 데모에서 남은 한계

[데모에서 멈춘 지점과 남은 한계](systems/current-status-and-roadmap.md)에 축별로 정리했습니다.
