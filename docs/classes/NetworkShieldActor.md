# NetworkShieldActor — 방패 각도와 반사를 두 화면에 같게

> 단계: 8 1대1 결투 · 시스템 문서: [네트워크 무기·방패 생성](../systems/network-weapon-shield-spawn.md)

## 맡은 일

방패 참조를 연결하고, 방패 궤도 각도를 상대 화면에 동기화하며, 방패에 맞은 화살의 반사를 처리합니다.

## 설계 이유

생성 시점과 입력 연결 시점이 어긋나면 조작과 충돌 상태가 꼬였습니다. 입력 권한 쪽이 방패 각도를 보내면(`RPC_SetOrbitAngle`) 상태 권한 쪽이 `NetworkedOrbitAngle`에 기록하고 상대 화면은 `LateUpdate`에서 그 각도를 부드럽게 따라가며, 반사는 `NotifyShieldHit`에서 권한에 따라 실행하거나 요청합니다.

## 소스

- `src/Assets/_Project/_Scripts/Network/PvP/Shield/NetworkShieldActor.cs`
