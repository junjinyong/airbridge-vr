# AirBridge

Meta Quest 3용 **드론 기반 응급 물자 배송·현장 응급처치 안내 VR 교육 시뮬레이터**를 개발하는 프로젝트입니다. 서울대학교 **VR/AR의 개론 및 실습 (001), 2026년 2학기** 팀 프로젝트입니다.

**Rescue Mission**에서 병원 앞 AED를 직접 집어 드론에 싣고, 약 824m 떨어진 농가까지 비행해 환자에게 전달할 수 있습니다. 출발 준비와 현장 인계는 사람이 움직이는 1인칭이고, 비행 중에는 드론의 1인칭과 3인칭을 오갈 수 있습니다. [검증 현황](docs/project/status.md)에서 환경별 확인 범위를 볼 수 있습니다.

## Part 1·2·3의 구분

전체 훈련 흐름을 구현·통합하기 위한 구간 구분입니다. 세 구간이 모두 완성됐다는 뜻은 아닙니다.

| 구간 | 시작과 끝 | 현재 상태 |
| --- | --- | --- |
| Part 1: 신고 접수·적재 | 신고를 받고 물자를 선택·적재한 뒤 조종석으로 이동하기까지 | 고정 AED 요청, 병원 앞 탁자에서 집기·드론에 싣기·출발 |
| Part 2: 드론 비행 | 조종 화면에서 병원 바닥 이륙 → 목적지 접근·안전 착륙까지 | PC/Quest 데모 구현, 결과·재시작 지원 |
| Part 3: 인계·응급처치 안내 | 비행 완료 후 물자 수령·인계와 검토된 응급처치 안내 | 드론에서 AED 꺼내기·환자에게 전달·가상 회복. 안내는 후속 작업 |

전화 신고, 여러 물자 선택, 중량·배터리 모델, 검토된 응급처치 안내는 후속 작업입니다. [구현 계획](docs/project/part2-plan.md#training-goal-and-part-boundaries)과 [수행계획서](docs/project/proposal.pdf)에 범위를 기록합니다.

## 지금 실행할 수 있는 것

이 저장소 **루트가 기존 Unity 프로젝트**입니다. Unity **6000.3.24f1 LTS**, URP, Input System, OpenXR를 사용하며 정확한 버전은 [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt)와 [manifest.json](Packages/manifest.json)에 고정되어 있습니다.

| 씬 | 용도 | PC 조작 |
| --- | --- | --- |
| `Assets/_AirBridge/Scenes/RescueMission.unity` | AED 적재 → 비행·착륙 → 환자 인계 ([사용법](docs/project/development.md#구조-임무-데모)) | 지상은 WASD·마우스로 움직이고 가까이에서 왼쪽 클릭, 적재 후 Enter로 비행 시작 |
| `Assets/_AirBridge/Scenes/Part2Flight.unity` | 병원 출발·물리 비행·환자 옆 착륙 ([사용법](docs/project/development.md#part-2-비행-데모)) | Enter 시작, WASD 이동, ←/→ 회전, ↑/↓ 시야, Q/E 하강/상승, Shift 정밀 조작, Space 제동, C 시점, R 초기화 |
| `Assets/_AirBridge/Scenes/GangwonMap.unity` | 인제읍 2×2km 지도 관측·타일 로딩 데모 | WASD 이동, ←/→ 회전, ↑/↓ 위아래 보기, Q/E 높이, R 위치·시야 초기화, C 시점 전환 |
| `Assets/_AirBridge/Scenes/WorkflowDemo.unity` | 작은 공간에서 기본 도형과 파란 드론을 이용한 개발 경로 확인 | WASD 또는 방향키 이동, Q/E 높이, R 초기화 |
| `Assets/_AirBridge/Scenes/AssetReview.unity` | PC 전용 에셋 후보 비교 ([사용법](docs/project/asset-review.md)) | 1–5 선택, 방향키 회전, +/- 확대, V 드론 비교, G 팩 크기, Tab 맵 비행 |

지도 데모의 이동은 **가상 관측 리그의 수평 방향** 기준이며, Quest에서 고개를 돌리는 방향과는 별개입니다. 기본 도형 데모의 이동은 월드 좌표 기준입니다.

Part 2 Quest 조작은 **왼쪽 X 시작 / 왼쪽 스틱 이동 / 오른쪽 스틱 좌우 회전·상하 높이 / 왼쪽 grip 정밀 조작 / 오른쪽 grip 제동 / 오른쪽 B 시점 / 오른쪽 A 초기화**입니다. 출발 후 420초 안에 목적지 착륙 링에 안전하게 내려야 합니다. 중간에 부드럽게 착지했을 때는 오른쪽 스틱 위(PC는 E)로 다시 이륙할 수 있습니다.

Quest 지도 조작은 **왼쪽 스틱 이동 / 오른쪽 스틱 좌우 회전·상하 높이 / 오른쪽 A 초기화 / 오른쪽 B 시점 전환**입니다. 지도는 기존 1인칭으로 시작하며, C/B를 누를 때마다 드론 뒤를 따라가는 3인칭과 전환됩니다. 기본 도형 데모에는 스틱 좌우 회전과 시점 전환이 없습니다.

PC에서 전체 구조 임무를 검증했고, 착륙 직후 드론을 클릭해 AED를 꺼내는 동작은 사용자가 다시 확인했습니다. 통합 Quest APK는 회수 조작 수정 전에 빌드했으며, 해당 APK의 헤드셋 플레이 확인은 남아 있습니다. [환경별 검증 기록](docs/project/status.md#validation)

## 처음 실행하기

1. [공유 저장소](https://github.com/junjinyong/airbridge-vr)를 clone합니다. 새 작업은 최신 `main`을 기준으로 시작하며, 검토 중인 PR을 실행할 때는 해당 브랜치를 선택합니다. 실제 원격 상태는 Git/GitHub에서 확인합니다.
2. Unity Hub에서 **6000.3.24f1**을 설치하고 **Add project from disk**로 저장소 루트를 엽니다. 새 프로젝트를 만들거나 초기화 도구를 다시 실행하지 않습니다.
3. 패키지 복원·컴파일이 끝나면 **AirBridge → Rescue Mission → Open Full Demo**를 엽니다. 비행만 연습할 때는 **AirBridge → Part 2 → Open Flight Demo**를 엽니다.
4. **Play → Game 뷰 클릭** 후 화면 안내를 따라 AED를 집고 드론에 싣습니다. **Enter**로 출발한 뒤 나침반과 농로 단서를 따라갑니다. 착륙 후 드론에서 AED를 꺼내 환자에게 전달하면 됩니다.

PC Play는 저장된 씬과 에셋을 사용합니다. Android 빌드에는 해당 Editor의 Android Build Support 및 SDK·NDK·OpenJDK 모듈이 필요합니다. 통합 Quest APK는 **AirBridge → Rescue Mission → Build Quest APK**, 비행 전용은 **AirBridge → Part 2 → Build Quest APK**로 만듭니다.

## 디렉토리와 파일 안내

| 위치 | 현재 역할 |
| --- | --- |
| `Assets/_AirBridge/` | 프로젝트 코드, 씬, 생성된 재질·지형·지도 에셋과 테스트 |
| `Assets/XR/` | Unity XR 패키지에서 생성한 공유 XR 설정 |
| `Packages/`, `ProjectSettings/` | 패키지 고정, Editor·렌더링·플랫폼·빌드 설정 |
| `tools/geodata/`, `data/` | 지도 소스 변환 도구, 가공 입력, 출처·라이선스 |
| `tools/flight/` | 구조 임무와 독립 비행 씬 제작·XR 연결·환자 자세 보정·격리 물리 및 비행 경로 검증 도구 |
| `tools/workflow/` | 개발 feedback loop 시간 분석·명령 측정 도구 |
| `tools/assets/`, `data/processed/asset-preview/` | 명시적인 에셋 변환·비교 씬 도구, 작은 원본 드론과 출처·해시 |
| `docs/course/` | 강의계획·오리엔테이션·공식 프로젝트 요건 PDF |
| `docs/project/` | 수행계획서 PDF, 설계·현황·개발 안내·결정 기록 |
| `Artifacts/` | Git에서 제외하는 로컬 로그·APK·테스트·캡처·측정 결과 |

`Mission/`의 `FlightMission`은 비행 상태를, `RescueScenario`는 AED 적재부터 인계까지의 단계와 물품 상태를 관리합니다. [컴포넌트와 데이터 흐름](docs/project/architecture.md)

## 개발과 협업

일상 개발은 노트북의 Unity Editor와 PC 조작·관련 자동 테스트로 진행합니다. 사용자는 Codex CLI에 자연어로 요청하고, 에이전트는 공식 Unity CLI와 프로젝트의 Pipeline 패키지로 실행 중인 Editor를 제어합니다. 팀원은 에이전트 없이 Unity Editor만 사용해도 됩니다. 사람과 에이전트의 Play·씬 편집 차례는 [개발 안내](docs/project/development.md#사람과-에이전트의-조작-차례)를 따릅니다.

브랜치는 **최신 `main` → 한 작업 브랜치 → 구현·검증 → PR·merge → 반영 확인 → 완료된 원격·로컬 브랜치 삭제** 순서로 짧게 유지합니다. 큰 업데이트·주요 통합 단계에서는 비정기 Quest 검증을 포함하고, 최종 시연 전에는 기기에서 전체 흐름을 확인합니다. 작은 변경마다 기기 검증을 기다리지는 않습니다.

Git에는 소스·필수 에셋과 `.meta`, 패키지·설정, 문서와 재현 도구를 공유합니다. `Library/` 같은 캐시, `UserSettings/`, APK·로그·캡처, 개인 설치 경로·인증·라이선스·장치 식별 정보는 각자 관리합니다. 대용량 데이터·빌드·영상은 [데이터 안내](data/README.md)와 [개발 절차](docs/project/development.md#git에-공유하는-것과-각자의-환경)에 따라 저장 방식을 결정합니다.

## 문서 읽는 순서

- [개발 환경·명령·기기 검증·GitHub·문제 해결](docs/project/development.md)
- [구현 현황·검증 근거·다음 작업](docs/project/status.md)
- [Part 2 비행 구간 구현 계획](docs/project/part2-plan.md), [에셋 비교·사용자 검토 결과](docs/project/asset-review.md)
- [현재 구조와 파일 역할](docs/project/architecture.md)
- [현재 적용하는 기술·협업 결정](docs/project/decisions.md)
- [지도 기술 설계](docs/project/geodata.md), [데이터 재가공](data/README.md), [라이선스 고지](data/NOTICE.md)
- [개발 시간 측정과 과거 분석 표본](docs/project/workflow-profiling.md)
- [에이전트 지침과 문서 인덱스](AGENTS.md)

`AGENTS.md`와 LLM용 지침·설계·결정·상태 문서는 영어로 작성합니다. README와 팀원용 개발·데이터·시간 측정 안내는 한국어·영어를 혼용할 수 있습니다. 공식 제출 요건과 기한은 [강의 프로젝트 안내](docs/course/project.pdf)를 확인합니다.
