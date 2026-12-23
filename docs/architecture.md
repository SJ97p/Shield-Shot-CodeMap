# 전체 구조 — 한 판의 흐름으로 본 여덟 단계

기획은 전부 직접 했고, 구현은 핵심 전투 시스템과 1대1 대전을 맡았습니다. 단계마다 구성 요소와 오가는 값은 [기획 지도](https://sj97p.github.io/Shield-Shot-CodeMap/)에서, 직접 만든 것만 남긴 지도는 [직접 만든 것만](https://sj97p.github.io/Shield-Shot-CodeMap/#map=mine)에서 볼 수 있습니다.

## 의도 — 단계마다 노린 재미

같은 라운드를 다시 해도 매번 다른 경험이 되게 하는 것이 기획의 중심이었습니다.

| 단계 | 노린 재미 | 직접 구현한 부분 | 문서 |
|---|---|---|---|
| 1 무기 얻기 | 뽑은 무기의 속성·스킬과 방패의 방어 능력이 전투 방식을 바꿉니다. | 없음(기획만, 구현은 팀원) | — |
| 2 판 고르기 | 로비에서 스토리 스테이지나 무한 모드를 골라 전투로 들어갑니다. | 씬 전환 구조(뼈대) | [씬 전환 구조](systems/scene-context-flow.md) |
| 3 전장 열기 | 판마다 지형·물웅덩이·벽과 몬스터 배치가 달라져 전략을 세우게 합니다. | 랜덤 필드 생성 | [시드 기반 전장 생성](systems/seed-based-arena-generation.md) |
| 4 막고 쏘기 | 왼손으로 막고 오른손으로 조준해, 세운 전략대로 움직입니다. | 양손 입력 V1 → V2, 조준 기준(팀원 코드를 고침) | [Input V1 → V2](systems/input-system-v2-refactoring.md) · [입력 벤치마크](systems/input-system-v2-benchmark.md) · [조준선과 실제 판정](systems/projectile-aim-prediction.md) |
| 5 증강으로 강해지기 | 웨이브를 버티며 고른 증강과 무기·속성을 조합해 적을 쓸어버립니다. | 증강·투사체 행동 구조, 화살 효과 7종, 증강 선택 UI(뼈대) | [투사체 행동 조립 구조](systems/projectile-behavior-augment-injection.md) |
| 6 전장이 반응한다 | 불·바람·얼음 화살이 지형과 반응해 전장과 상태 이상을 바꿉니다. | 속성 필드 반응, 상태이상, 상태·필드 VFX 연결 | [칸 단위 속성 필드](systems/element-field-grid.md) |
| 7 웨이브 버티기 | 웨이브를 모두 막으면 이기고 체력이 다하면 집니다. | 없음(기획만, 구현은 팀원) | — |
| 8 1대1 결투 | 증강과 무기에 따라 상대를 다르게 공략하고, 상대 화살은 막고 내 화살은 맞힙니다. | 1대1 매칭, 네트워크 전투 | [PvP 화살 동기화](systems/pvp-network-projectile-sync.md) · [피격 판정 복구](systems/pvp-hit-detection-recovery.md) · [무기·방패 생성](systems/network-weapon-shield-spawn.md) · [복구 회고](systems/pvp-network-recovery-postmortem.md) |

모든 단계의 기반인 설정·사운드도 직접 만들었습니다(사운드의 게임 적용은 팀원).

## 구조 — 단계 사이의 연결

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

[데모에서 멈춘 지점과 남은 한계](systems/current-status-and-roadmap.md)에 단계별로 정리했습니다.
