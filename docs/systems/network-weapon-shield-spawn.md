# 뽑은 무기로 1대1까지 — 네트워크 무기·방패 생성

> 단계: 8 1대1 결투 (1 무기 얻기와 연결) · [기획 지도](https://sj97p.github.io/Shield-Shot-CodeMap/#stage=duel)

## 의도 — 어떤 경험을 주고 싶었나

뽑은 무기의 속성·스킬이 전투 방식을 바꾸는 것이 기획의 한 축이었습니다. 1대1에서도 로비·인벤토리에서 장착한 무기와 방패로 싸워야 했습니다.

## 설계 — 그 경험을 위해 정한 규칙

- 상대 화면에도 내가 장착한 무기·방패가 그대로 보여야 합니다.
- 장착 정보는 상대 화면이 복구할 수 있는 최소 정보로 보냅니다.

## 구조 — 규칙을 지키려고 만든 구조

상대 화면은 내 로컬 `WeaponItem`·`ShieldItem` 인스턴스를 가질 수 없습니다. 그래서 장착 데이터를 직접 참조하지 않고, 네트워크로 공유한 ID를 기준으로 각 화면이 같은 프리팹을 불러오게 했습니다.

```text
InputAuthority 화면
→ 게임 진입 데이터(없으면 PlayerDataManager)에서 장착 무기·방패 확인
→ WeaponId / ShieldId / WeaponType 전송
→ StateAuthority가 네트워크 값으로 저장
→ 각 화면이 Resources/Prefabs/Network에서 프리팹 로드
→ 무기는 장착 위치 아래, 방패는 플레이어를 중심으로 도는 별도 오브젝트로 생성
```

## 코드에서 확인할 수 있는 지점

- `NetworkWeaponManager`: 무기 ID 공유와 입력 연결
- `LocalWeaponLoadout`: 장착한 무기를 읽어 보낼 값으로 변환. 대전용 프리팹이 없는 무기는 기본 활로 대체
- `NetworkWeaponFactory`: 무기 ID에 맞는 프리팹 생성
- `NetworkShieldSpawnSetup`: 방패 ID 공유
- `NetworkShieldFactory`: 방패 생성과 연결
- `NetworkWeaponPrefabResolver`, `NetworkShieldPrefabResolver`, `NetworkPrefabResources`: ID에 맞는 프리팹 찾기와 기본 프리팹 대체
