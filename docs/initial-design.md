# 개발 전에 그린 설계 다이어그램

개발에 들어가기 전에 전체 구조를 PlantUML 다이어그램과 인터페이스로 먼저 그렸고, 팀은 이 다이어그램을 기준으로 개발을 시작했습니다. 다이어그램만으로 모두가 같은 구조를 이해하지는 못해서, 투사체·몬스터 쪽은 개발 중에 구조와 규칙을 여러 번 설명하며 맞췄습니다.

다이어그램은 기획·설계를 맡은 제가 그렸습니다. 각 부분을 누가 구현했는지는 [전체 구조](architecture.md)의 칸 색과 같습니다. 아래는 당시 원본이고, 개발하면서 바뀐 부분은 맨 아래에 최종 코드와 대조해 적었습니다.

![전체 시스템 데이터 흐름과 레이어 구조](design/overview.png)

## 다이어그램 목록

| 다이어그램 | 내용 | 원본 |
|---|---|---|
| [전체 구조](design/overview.png) | 입력·설정, 게임플레이, 관리, UI, 이벤트 레이어와 데이터 흐름 | [overview.puml](design/overview.puml) |
| [입력과 무기](design/input-weapon.png) | 터치 입력을 공격·방어로 나누고 무기 전략에 전달 | [input-weapon.puml](design/input-weapon.puml) |
| [투사체](design/projectile.png) | 투사체 구성과 분열·관통·반사 특성 붙이기 | [projectile.puml](design/projectile.puml) |
| [몬스터](design/monster.png) | 몬스터 상태와 이동·공격 전략 | [monster.puml](design/monster.puml) |
| [웨이브와 스폰](design/wave-spawn.png) | 웨이브 전략, 스폰 형태, 클리어 판정 | [wave-spawn.puml](design/wave-spawn.puml) |
| [UI와 팝업](design/ui-popup.png) | HUD 이벤트 구독과 팝업 스택 | [ui-popup.puml](design/ui-popup.puml) |
| [씬과 설정](design/scene-settings.png) | 씬 전환, 설정·사운드 | [scene-settings.puml](design/scene-settings.puml) |

## 최종 코드와 대조

### 같은 이름으로 코드에 남은 것

| 영역 | 이름 |
|---|---|
| 입력 | `TouchRouter`, `GestureAnalyzer`, `InputContext` |
| 무기·투사체 | `WeaponManager`, `IWeaponStrategy`, `StatCalculator`, `ProjectileObjectPool` |
| 몬스터 | `MonsterBase`, `IMovementBehavior`, `IAttackBehavior`, `ZigzagMovement` |
| 스폰 | `MonsterSpawner`, `ISpawnFormation` |
| UI | `UIEventBus`, `UIManager`, `AugmentPopupUI` |
| 설정·사운드 | `GameSettingsManager`, `SoundManager`, `AudioChannel` |

### 바뀐 것

- **웨이브:** 다이어그램의 `IWaveStrategy`·`WaveManager` 자리는 웨이브별 난이도를 내주는 `IDifficultyWaveSource`로 이어졌습니다.
- **몬스터 난이도:** 다이어그램에서는 난이도가 배율 하나(`diffMult`)였습니다. 최종 코드는 `DifficultyProfileSO`가 웨이브 난이도를 수량·능력치·특성으로 나눠 씁니다.
- **씬 전환:** `SceneTransferManager`·`BaseScene` 대신 씬마다 `BaseSceneController`를 상속하는 구조가 됐습니다([씬 전환 구조](systems/scene-context-flow.md)).
- **화살 효과:** 최종 코드의 화살 효과는 증강을 행동 단위로 붙이는 구조로 들어갑니다([투사체 행동 조립 구조](systems/projectile-behavior-augment-injection.md)).

### 다이어그램에만 있는 이름

`WaveManager`, `WaveClearChecker`, `WaveTimingController`, `MonsterComposer`, `MonsterHitHandler`, `UI_Popup`, `HPBarUI`, `ResolutionManager` 등은 최종 코드에 같은 이름으로 남지 않았습니다.
