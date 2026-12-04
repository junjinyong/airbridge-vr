# AirBridge

AirBridge는 **119 드론 오퍼레이터가 산간 마을에 응급 물자를 배송하는 과정**을 연습하는 Meta Quest 3용 VR 교육 프로젝트입니다. 노트북에서도 같은 임무를 플레이할 수 있습니다. 서울대학교 *VR/AR의 개론 및 실습 (001)*, 2026년 2학기 팀 프로젝트입니다.

## 솔개마을에서 하는 일

| 구간 | 훈련자가 하는 일 |
| --- | --- |
| 지령과 출격 준비 | 운용센터에서 119 상황실의 전화를 받고 밀봉 의약품 키트 한 개를 골라 드론에 싣습니다. 조종석으로 돌아가 비행을 시작합니다. |
| 산길 비행과 수색 | 비와 안개, 횡풍, 새떼, 송전선을 고려해 조종합니다. 빨간 안내선은 마을 입구까지만 이어집니다. 이후에는 도로 옆 빨간 지붕과 손 흔드는 주민을 찾아 마당에 천천히 착륙합니다. |
| 수령 확인 | 착륙한 기체에서 주민이 키트를 꺼내 집 안으로 가져가는 모습을 지켜봅니다. 주민이 현관 안에 들어가면 임무가 끝납니다. |

현재 연습의 초점은 지령 이해, 비행 판단과 안전 착륙입니다. 물품 중량에 따른 비행·배터리 변화, 혼합 적재, 전문가 검토를 거친 응급처치 안내는 후속 범위입니다. [훈련 시나리오](docs/project/scenarios/mountain-dispatch.md) · [구현·검증 현황](docs/project/status.md)

## 처음 실행하기

1. [저장소](https://github.com/junjinyong/airbridge-vr)를 clone합니다. PR을 검토할 때는 해당 작업 브랜치를 선택합니다.
2. Unity Hub에서 **6000.3.24f1 LTS**를 설치하고 **Add project from disk**로 저장소 루트를 엽니다. 첫 패키지 복원과 컴파일이 끝날 때까지 기다립니다. 씬과 에셋은 저장소에 들어 있습니다. [공유 Editor 버전](ProjectSettings/ProjectVersion.txt)
3. **AirBridge → Rescue Mission → Open Full Demo → Play**를 누르고 **Game** 뷰를 클릭합니다. **Enter**로 시작해 수화기를 겨냥하고 왼쪽 클릭하면 지령을 듣습니다. 선반의 키트, 드론, 조종석 순으로 상호작용한 뒤 **Enter**로 모터를 시동하고 **E**로 이륙합니다.
4. **Quest 3**에서는 같은 Editor의 Android Build Support, SDK·NDK와 OpenJDK 모듈을 설치합니다. **AirBridge → Rescue Mission → Build Quest APK**로 빌드해 헤드셋에 설치합니다. *Mountain delivery*가 보이면 **왼쪽 X**로 시작하고, **오른손으로 가리켜 트리거**를 누릅니다. [설치·실행](docs/project/development.md#quest-검증-시점과-연결) · [비행 조작표](docs/project/development.md#구조-임무-데모)

## 어떤 씬을 열까?

씬은 `Assets/_AirBridge/Scenes/`에 있습니다.

| 씬 | 용도 |
| --- | --- |
| `RescueMission` | 기본 시연. 솔개마을 고정 지령부터 주민 수령까지 한 씬에서 진행합니다. |
| `RescuePractice` | 인제 배경의 선택형 연습. 신고·경로·현장 인계를 조합하거나 특정 구간을 따로 연습합니다. [선택과 편집](docs/project/scenarios/README.md) |
| `Part2Flight` | 병원에서 이륙해 농가 옆에 착륙하는 824 m 독립 물리 비행입니다. [비행 조작과 성공 조건](docs/project/development.md#part-2-비행-데모) |
| `GangwonMap` | 인제읍 2×2 km의 OSM·고도 데이터와 타일 로딩을 관찰합니다. [지도 조작](docs/project/development.md#강원도-지도-데모) |
| `WorkflowDemo` / `AssetReview` | 각각 기본 도형으로 입력·실행을 확인하는 씬과 PC에서 모델의 크기·외형을 비교하는 씬입니다. [에셋 비교](docs/project/asset-review.md) |

## 팀에서 작업할 때

일상 개발은 노트북에서 진행하고, 큰 변경과 최종 시연 전에는 Quest에서 확인합니다. Codex CLI에 자연어로 요청하면 에이전트가 공식 Unity CLI와 Pipeline으로 Editor를 조작합니다. 팀원은 같은 프로젝트를 Unity에서 직접 열어 검토할 수 있습니다. Play 중인 사람이 있으면 편집·테스트 차례를 먼저 맞춥니다. [개발 안내](docs/project/development.md#codex-cli와-unity-cli의-역할)

새 작업은 최신 `main`에서 짧은 브랜치로 시작합니다. 리뷰할 때 관련 코드·에셋·테스트·문서를 함께 push하고, merge가 확인되면 완료된 브랜치를 정리합니다. [GitHub 협업](docs/project/development.md#github-협업)

| 위치 | 무엇을 찾을 수 있나 |
| --- | --- |
| `Assets/_AirBridge/`, `Assets/XR/` | 런타임·Editor 코드, 공유 씬·에셋·테스트, XR 설정. [파일별 역할](docs/project/architecture.md) |
| `Packages/`, `ProjectSettings/` | 팀이 함께 쓰는 패키지 버전, 플랫폼과 빌드 설정 |
| `tools/mountain/`, `tools/geodata/`, `data/` | 솔개마을 지형·컨트롤러 제작과 인제 원자료 변환. [지도 설계](docs/project/geodata.md) · [데이터와 출처](data/README.md) |
| `tools/flight/`, `tools/rural/`, `tools/assets/`, `tools/workflow/` | 비행·연습 씬과 에셋 제작, 개발 시간 측정. [측정 방법](docs/project/workflow-profiling.md) |
| `docs/project/`, `docs/course/` | [설계 결정](docs/project/decisions.md), [비행 계획](docs/project/part2-plan.md), [수행계획서](docs/project/proposal.pdf), [공식 과제 요건](docs/course/project.pdf) |
| `Artifacts/` | 각자 생성하는 APK·로그·캡처·측정 결과. Git 공유 범위는 [개발 안내](docs/project/development.md#git에-공유하는-것과-각자의-환경)에 있습니다. |

에이전트용 영어 지침과 문서 인덱스는 [AGENTS.md](AGENTS.md)에 있습니다.
