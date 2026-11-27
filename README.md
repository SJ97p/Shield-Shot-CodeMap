# Shield & Shot Code Map

**Shield & Shot**은 왼손으로 방어를 유지하고 오른손으로 조준·공격하며 몬스터 웨이브를 막는 Unity 기반 하이퍼캐주얼 슈팅 게임입니다.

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
| 역할 | 팀장·PM / 전투·입력·증강·필드·네트워크 시스템 설계 및 통합 |
| 엔진 / 언어 | Unity 6.3.6f1 / C# |
| 핵심 기술 | Photon Fusion, Unity Input System, ScriptableObject, URP, VFX Graph |
| 직접 구현·재구성 | Input System V2, Projectile Behavior/Augment, ElementField Grid, Photon Fusion 전투 통합 |

<details>
<summary>주요 사례 바로가기</summary>

- [Grid Cell 기반 속성 전장](https://sj97p.github.io/Shield-Shot-CodeMap/#case=grid-cell)
- [양손 조작 Input V1 → V2](https://sj97p.github.io/Shield-Shot-CodeMap/#case=input-v1-v2)
- [증강 조합과 투사체 행동 주입](https://sj97p.github.io/Shield-Shot-CodeMap/#case=projectile-augment)
- [Photon Fusion 1대1 전투 연동](https://sj97p.github.io/Shield-Shot-CodeMap/#case=fusion-pvp)

</details>
