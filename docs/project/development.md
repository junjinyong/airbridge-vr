# 개발 환경과 작업 절차

팀원을 위한 현재 실행·협업 안내입니다. 한국어/영어를 혼용합니다. 구현·검증 근거는 [status.md](status.md), 파일 역할은 [architecture.md](architecture.md), 에이전트 규칙은 [AGENTS.md](../../AGENTS.md)에 있습니다. 과거 대화를 읽거나 다른 개발자의 캐시·로그인을 복사할 필요는 없습니다.

## 프로젝트를 처음 받았을 때

1. [저장소](https://github.com/junjinyong/airbridge-vr)를 clone합니다. 새 작업은 최신 `main`, PR 검토는 해당 브랜치에서 시작합니다. 브랜치의 실제 파일·원격 상태를 확인하며, 오래된 문서의 초기 브랜치를 재생성하지 않습니다.
2. Unity Hub에서 [ProjectVersion.txt](../../ProjectSettings/ProjectVersion.txt)의 Editor를 설치합니다. 현재는 **6000.3.24f1 LTS**입니다. 개인 설치 버전에 맞추어 프로젝트를 업그레이드하지 않습니다.
3. Unity Hub의 **Add project from disk**로 저장소 루트를 엽니다. `Assets`, `Packages`, `ProjectSettings`가 프로젝트 루트에 있어야 합니다. 패키지는 manifest/lockfile로 복원합니다.
4. 복원·컴파일 후 **AirBridge → Rescue Mission → Open Full Demo**를 엽니다. **Play → Game 뷰 클릭**으로 조작하고 같은 버튼으로 정지합니다.
5. Android 빌드가 필요할 때 같은 Editor의 **Android Build Support, Android SDK & NDK Tools, OpenJDK** 모듈을 설치합니다. PC Play에는 이 모듈·Quest·Python·Unity CLI가 필요하지 않습니다.

기존 프로젝트를 재초기화하지 않습니다. `AirBridge/Setup/Create Workflow Demo (once)`와 `AirBridge/Maps/Create Gangwon Prototype (once)`는 명시적인 최초 생성 도구이며 기존 루트 씬을 덮어쓰지 않습니다. 저장된 지도에는 이미 survey 입력이 적용돼 있어 `Apply Survey Controls`도 일상 실행 단계가 아닙니다.

기획·구현 범위를 정할 때는 [수행계획서](proposal.pdf)와 [공식 과제 요건](../course/project.pdf)을 확인합니다. 별도 `requirements.md`는 아직 없으며, 구현된 기능은 제안서 전체보다 작습니다.

처음부터 인계까지 실행하려면 [구조 임무 데모](#구조-임무-데모), 조종을 따로 연습하려면 [Part 2 비행 데모](#part-2-비행-데모)를 사용합니다. 환경별 실제 검증 범위는 [status](status.md)에서 확인합니다.

## 씬과 조작

| 항목 | 강원도 지도 `GangwonMap` | 기본 도형 `WorkflowDemo` |
| --- | --- | --- |
| 목적 | 인제읍 2×2km 관측과 타일 로딩 | 작은 공간의 도형·파란 드론으로 개발 경로 확인 |
| PC 수평 이동 | WASD, 가상 관측 리그의 수평 방향 기준 | WASD 또는 방향키, 월드 좌표 기준 |
| 회전 | PC ←/→, Quest 오른쪽 스틱 좌우 | 별도 회전 입력 없음 |
| 위아래 보기 | PC ↑/↓; Quest는 실제 고개 움직임 | 별도 키 입력 없음 |
| 높이 | PC Q/E, Quest 오른쪽 스틱 상하 | PC Q/E, Quest 오른쪽 스틱 상하 |
| 초기화 | PC R, Quest 오른쪽 A: 위치·방향 복귀 | PC R, Quest 오른쪽 A: 초기 pose 복귀 |
| 시점 전환 | PC C, Quest 오른쪽 B: 1인칭 ↔ 3인칭 | 없음 |
| Quest 이동 | 왼쪽 스틱 | 왼쪽 스틱 |
| 화면 확인 | 지형·도로·건물, `Detail tiles`, 출처 안내판 | 바닥·주황 큐브·초록 구·착륙 표식, 위치와 `LIVE` 시간 |

둘 다 단순한 기구학적 이동 데모입니다. 물리 충돌·추력·질량·배터리·응급 임무는 구현되어 있지 않습니다. 지도는 카메라 관측 리그를 이동시키며 실제 드론을 조종하는 완성된 임무가 아닙니다. Quest의 고개 방향과 리그의 가상 이동 방향은 별개입니다.

지도는 기존 1인칭으로 시작합니다. C/B를 한 번 누르면 기본 위치가 드론 뒤 9m·위 3m인 3인칭으로 전환됩니다. 길게 눌러도 반복 전환되지 않습니다. PC ↑/↓는 초당 60도로 위아래를 보며 ±80도로 제한됩니다. 3인칭 카메라는 드론을 바라보며 위아래로 돌고, 각 시점의 각도를 기억합니다. R/A는 선택한 시점을 유지하며 위치·방향과 PC 시야 각도를 초기화합니다. Quest에서는 추적 카메라 대신 XR Origin의 위치를 옮겨 실제 머리 움직임을 보존합니다. 시점 전환의 실제 기기 시야·편안함은 별도 검증 대상입니다.

현재 지도에 연결된 임시 도형 드론은 `Assets/_AirBridge/Drone/SurveyDrone.prefab`이며 3인칭에서만 표시됩니다. 새 Innerscene 모델은 별도 Part2Flight의 실제 비행 경로에 연결됐습니다. 이 관측 씬의 기본 도형은 개발용 샘플로 유지하며, 이 씬에는 카메라 충돌 회피·드론 비행 물리가 없습니다. 저장된 지도 씬에 연결돼 있으므로 일반 실행 때 생성 메뉴를 다시 실행하지 않습니다. `AirBridge/Maps/Apply Camera Toggle`은 기존 지도에 적용하는 명시적인 1회 마이그레이션 도구입니다.

## 강원도 지도 데모

지도는 인제읍 주변의 별도 실험 씬이며 최종 임무 장소가 아닙니다. 처음 위치에서 지도는 아래쪽에 있으므로 Quest에서는 고개를 내려 봅니다. PC 카메라는 아래를 향합니다. 지도 survey 속도는 최대 초당 80m, 회전은 초당 60도이므로 처음에는 조금씩 입력합니다.

- 시작할 때는 지도 루트만 엽니다. 상세 타일 씬을 모두 수동으로 열면 스트리밍 검증 조건이 달라집니다.
- `Detail tiles`는 최대 9개입니다. 충분히 이동하면 상세 타일이 교체되고, 먼 지형은 간단한 배경으로 남습니다. 이동은 지도 범위 안으로 제한됩니다.
- 도로·건물은 OSM에 있는 것만 표시합니다. 건물 높이·도로 폭 일부는 추정값이고, 고도는 나무·구조물을 포함하는 DSM입니다. 실사 외형이나 측량 정확도를 보장하지 않습니다.
- 일반 실행에는 다운로드·Python이 필요하지 않습니다. 재가공은 [데이터 안내](../../data/README.md), 좌표·메모리 구조는 [geodata.md](geodata.md), 출처는 [NOTICE](../../data/NOTICE.md)를 확인합니다.

## 구조 임무 데모

**AirBridge → Rescue Mission → Open Full Demo → Play → Game 뷰 클릭** 또는 `Assets/_AirBridge/Scenes/RescueMission.unity`를 엽니다. 시작 씬이 비행 씬과 지형 타일을 불러옵니다.

1. **방향키 위·아래**로 선택할 줄을 바꾸고 **좌·우**로 값을 바꿉니다. 추천 임무 또는 신고·경로·인계 직접 조합을 고르고, **PLAY MODE**에서 전체 임무나 한 구간 연습을 선택합니다. **Enter**를 누르면 시작합니다.
2. 지상은 **WASD**로 걷고 마우스로 봅니다. **왼쪽 클릭**으로 울리는 수화기를 집어 영어 음성과 화면 자막을 확인합니다. 추가 질문이 표시되면 다시 클릭합니다. 요청 물자를 집어서 발착장의 드론에 한 번씩 싣고, **PILOT CONSOLE**의 조종석을 클릭해 비행으로 전환합니다. **Esc**로 마우스를 놓고 Game을 클릭해 다시 잡습니다.
3. **E**를 눌러 이륙합니다. 출발 방위와 단서를 보고 비행하고, 착륙장에 **Shift + Q**로 천천히 접근합니다. 안전 착륙 뒤 화면이 지상으로 바뀝니다. 드론을 클릭해 물자를 꺼내 안내받은 사람이나 탁자에 전달합니다. 완료 후 **R**로 같은 임무, **Enter**로 임무 선택으로 돌아갑니다. 비행 도중 초기화하면 적재를 유지한 채 조종석으로 돌아갑니다.

Quest에서는 **오른쪽 스틱**으로 메뉴를 움직이고 **왼쪽 X**로 시작합니다. 지상에서는 **왼쪽 스틱 이동, 오른쪽 스틱 좌우 회전, 고개로 겨냥하고 오른쪽 트리거로 상호작용**합니다. 완료 후 **오른쪽 A**로 반복하거나 **왼쪽 X**로 선택 화면으로 돌아갑니다. 통합 APK 메뉴는 **AirBridge → Rescue Mission → Build Quest APK**입니다. [시나리오 구성](scenarios/README.md)과 [환경별 검증 기록](status.md#validation)을 확인하세요.

## Part 2 비행 데모

`Assets/_AirBridge/Scenes/Part2Flight.unity` 또는 **AirBridge → Part 2 → Open Flight Demo**를 열고 **Play → Game 뷰 클릭**합니다. 저장된 씬으로 실행하며 생성·다운로드를 반복하지 않습니다. 지도의 관측용 20m 높이 제한은 이 씬에 적용하지 않습니다.

| 입력 | 동작 |
| --- | --- |
| Enter / START FLIGHT | 병원 발착장에서 비행 시작 |
| WASD | 드론 수평 방향 기준 이동 명령 |
| E / Q | 상승 / 하강 |
| ← / → | 물리 드론 yaw 회전 |
| ↑ / ↓ | 기체 기울기와 분리된 카메라 pitch |
| C | 1인칭 / 3인칭 추적 시점 |
| Shift | 이동·상하·회전 명령을 20%로 줄여 정밀 접근 |
| Space | 이동 명령을 0으로 보내 감속; 즉시 정지·공간 고정은 아님 |
| R / RESET / RETRY | 같은 Play에서 병원으로 초기화; Enter로 다시 시작 |

처음에는 E로 건물보다 충분히 높게 올라간 뒤 나침반과 농로 단서를 따라 약 824m 떨어진 농가로 이동합니다. 120m 안에 들면 목적지 방향과 거리를 볼 수 있습니다. **Shift + Q**로 천천히 내려 형광 링 안에서 속도 0.8m/s 이하와 기울기 15° 이하를 1.5초 유지합니다. 제한 시간은 420초입니다. 중간에 부드럽게 착지하면 다시 이륙할 수 있으며 남은 시간은 계속 줄어듭니다. 독립 비행에서는 성공 후에도 다시 날 수 있고 기록은 보존됩니다.

저장된 씬의 훈련 경계는 X/Z 각각 ±950m, 지표 기준 최대 높이는 150m입니다. 범위·높이를 벗어나거나 지형 표면보다 5m 넘게 아래로 내려가면 실패합니다. 속도·충돌 수치는 교육용 임시값이며 실제 드론 운용 규정이 아닙니다.

비행 전용 씬은 AED가 적재된 상태로 시작합니다. 적재와 회수도 연습하려면 구조 임무 씬을 여세요. 기체 물리는 교육용 모델이며 병원과 도착지는 가상의 훈련 시설입니다.

Quest는 **직접 드론 공간에 들어가는 1·3인칭**이며 실제 고개 움직임을 유지합니다. 기체 roll/pitch와 PC 카메라 pitch는 Quest 시야에 전달하지 않고 yaw와 가상 이동만 따라갑니다. HUD는 머리를 따라가는 World Space Canvas이며 지면·건물에 가려지지 않게 표시합니다. **왼쪽 X 시작 / 왼쪽 스틱 이동 / 오른쪽 스틱 좌우 yaw·상하 상승/하강 / 왼쪽 grip 정밀 조작 / 오른쪽 grip 제동 / 오른쪽 B 시점 / 오른쪽 A 초기화**를 사용합니다. A 이후 X로 재시작합니다. 처음에는 제자리 상승·정지·시점 전환부터 확인합니다.

**AirBridge → Part 2 → Build Quest APK**는 `Artifacts/Builds/Part2/Android/AirBridgePart2.apk`를 만듭니다. 기존 관측 지도 APK와 구분하며 실제 기기 검증·편안함·성능은 [status](status.md)에 기록합니다. 같은 앱 ID로 설치하면 기존 지도 데모를 대체합니다.

`tools/flight/BuildPart2Flight.cs`의 `BuildPart2Flight.Build`는 명시적인 최초 생성 도구이며 기존 Part 2 씬이 있으면 중단합니다. `ProbeDronePhysics.cs`는 Play 안의 격리 물리 씬, `VerifyPart2Route.cs`는 테스트 전용 외부 조종기로 검증하며 사용자 게임에 자동 조종 기능을 추가하지 않습니다. `CorrectPatientPose.cs`는 초기 FBX 방향 보정, `ConfigurePart2Quest.cs`의 `ConfigurePart2Quest.Run`은 저장된 씬의 명시적인 XR 연결 마이그레이션입니다. 둘 다 일반 실행에 필요하지 않습니다.

### 출발지·도착지 지형 맞춤

현재 X/Z는 병원 발착장 `(-300, -650)`, 농가 착륙장 `(180, 20)`입니다. 지형 맞춤은 이 좌표에서 Y를 조정합니다. 건물은 살짝 묻히게 두고, 경사 때문에 더 묻힐 경우에만 건물 크기의 작은 기초를 사용합니다. 착륙장은 완만한 지형을 따라 기울게 배치합니다.

위치를 바꿀 때는 Hierarchy의 **Training sites… → Hospital site / Destination site** 그룹(또는 launch/destination 앵커)을 이동합니다. **Play 정지 → 씬 저장 → AirBridge → Part 2 → Fit Sites To Terrain**으로 다시 맞춥니다. 주변 자산·표식과 실제 이륙/착륙 높이를 함께 갱신하므로 앵커 Y만 임의로 고치거나 초기 생성 도구를 재실행하지 않습니다. 기초가 1m 이상 드러나야 하는 지형은 자동으로 큰 단을 만들지 않고 검토를 요구합니다. 조정 기준은 [지형 배치 규칙](geodata.md#flight-site-grounding), 검증은 [status](status.md)를 따릅니다.

## Codex CLI와 Unity CLI의 역할

사용자는 Codex CLI에 자연어로 요청하고 Unity Editor에서 결과를 확인합니다. 에이전트가 별도 프로그램인 공식 Unity CLI를 호출하며, 프로젝트의 `com.unity.pipeline` 패키지가 실행 중인 Editor와 통신합니다. 패키지의 역할과 지원 명령은 [공식 Unity Pipeline 문서](https://docs.unity.com/en-us/unity-cli/unity-pipeline/unity-pipeline-package)를 참고합니다. 대화 장소를 Unity CLI로 옮기거나 모든 팀원이 같은 AI 도구를 쓸 필요는 없습니다. 수동 Unity 개발도 지원합니다.

Unity CLI는 사용하는 사람의 PC에 별도 설치합니다. 아래는 macOS/Linux 셸 예시이며 Windows에서는 해당 셸의 경로·인용 방식을 사용합니다. 설치·명령 세부는 [공식 Unity CLI 안내](https://docs.unity.com/en-us/unity-cli/reference)를 참고합니다.

```bash
unity --version
unity open .
unity status --project-path "$PWD" --json
unity command --project-path "$PWD" --detail compact --json
```

Editor가 이미 열려 있으면 기존 연결부터 확인합니다. 패키지 복원·컴파일 전에는 연결이 나타나지 않을 수 있습니다. Editor 버전, 외부 CLI 버전, 프로젝트 Pipeline 버전은 서로 다른 번호 체계입니다. 새 환경이나 버전 변경 시 `--help`와 실제 명령 목록을 확인합니다. `unity command`는 기존 Editor를 제어하지만, Editor 실행 파일의 `-batchmode`는 별도 프로세스를 시작합니다.

### Agent plugins and skills

Codex를 통한 Unity 개발은 **공식 Unity plugin 설치·활성화**를 기본 설정으로 합니다. Skill은 작업 지침과 참고 자료·선택적 스크립트이고, 이 plugin은 관련 Skill을 묶어 제공합니다. 각자의 Codex 환경에 설치하므로 저장소 clone만으로 전달되지 않으며 Unity Package Manager의 설치 대상도 아닙니다. [공식 설치 안내](https://docs.unity.com/en-us/ai/unity-plugin/codex)에 따라 일반 터미널에서 실행합니다.

```bash
codex plugin marketplace add Unity-Technologies/unity-agent-plugin
codex plugin add unity@unity-agent-plugin
codex plugin list
```

설치·활성화 상태와 현재 세션의 Unity Skill 목록을 확인합니다. 목록이 이미 반영됐다면 세션을 유지할 수 있고, 나타나지 않으면 같은 프로젝트에서 새 Codex 세션을 시작합니다. 공식 plugin에 포함된 `unity-cli`를 `unity skill install codex` 등으로 중복 설치할 필요는 없습니다. 에이전트는 작업에 맞는 Skill과 참고 파일만 읽습니다. 설치나 Skill 인식 성공은 Editor 연결·Play 동작·Quest 실행 성공과 별개입니다.

**Meta VR Agentic Tools와 `metavr` CLI는 도입 예정**입니다. 아직 설치·실행 검증이 완료된 것으로 가정하지 않습니다. 도입할 때는 [Meta 공식 안내](https://github.com/meta-quest/agentic-tools#install-the-metavr-cli)에 따라 CLI를 별도 설치한 뒤 다음 명령으로 확인하고 plugin을 추가합니다.

```bash
metavr --version
codex plugin marketplace add meta-quest/agentic-tools
codex plugin add meta-vr
```

Quest UI·기기 진단 등 해당 작업에 맞춰 사용하며, 기기를 다루는 기능은 연결된 기기가 필요합니다. Skill 설치만을 이유로 현재 Unity OpenXR 구성을 Meta XR SDK로 전환하거나 패키지를 업그레이드하지 않습니다. 특정 SDK를 전제로 한 예제는 현재 프로젝트에 맞는지 먼저 확인합니다.

역할이 겹치는 커뮤니티 Unity CLI/MCP plugin과 동명 Skill의 추가 설치는 지양합니다. 공식 경로가 충족하지 못하는 구체적인 필요가 있을 때만 대안을 검토합니다. 역할을 보완하는 plugin은 함께 쓸 수 있지만 자동 hook, 추가 MCP 서버, 파일·캐시·설정 변경과 같은 상태를 확인해야 합니다. 한 Skill만 선택해도 다른 plugin의 자동 동작까지 중단된다고 가정하지 않으며, 공유 Editor의 조작 차례와 임시 설정 복구 규칙을 지킵니다. 설치 캐시·인증·개인 설정은 로컬에 두고 설치법과 팀 방침을 문서로 공유합니다.

## 사람과 에이전트의 조작 차례

사용자는 언제든 직접 Play·씬 탐색·편집을 할 수 있습니다. 에이전트 지시 때만 테스트해야 하는 것은 아니며, 응답이 끝난 뒤 에이전트가 Editor를 계속 감시하거나 조작하지 않습니다.

- 에이전트는 Play·씬 변경·재시작 전에 무엇을 하는지 알립니다. 통상 명령마다 승인을 받을 필요는 없지만 같은 Editor를 동시에 조작하지 않습니다.
- 사람이 테스트·편집 중이면 작업 완료나 차례 인계를 확인하기 전 Play/Stop, 씬 변경, 종료, 재로드를 유발하는 소스 수정을 피합니다. 독립적인 문서 작업은 진행할 수 있습니다.
- 테스트를 넘길 때에는 씬·조작·기대 결과·알려 줄 증상을 함께 안내합니다. 사용자는 “테스트 중이니 Editor는 그대로 둬” 또는 “끝났으니 수정해 줘”처럼 상태를 알려 주면 됩니다.
- 기존 Editor를 우선 사용합니다. 배치 검증·복구 등 종료가 필요한 이유를 설명하고, 저장하지 않은 작업과 실제 프로세스 종료·잠금 해제를 확인합니다. 매 기능마다 닫았다 여는 것이 기본 절차는 아닙니다.

Play 중 오브젝트의 임시 변경은 정지하면 보통 사라집니다. 보존할 씬 편집은 편집 모드에서 저장하고 소스에도 반영합니다. 인계할 때에는 Play 상태·저장 여부·열린 씬과 다음 행동을 알립니다.

## 반복 작업과 Editor 검증

1. Git 상태, 관련 문서·코드·설정, 대상 Editor 연결과 사람의 작업 상태를 확인합니다.
2. 코드와 필요한 씬·프리팹을 수정합니다. 씬/에셋 변경은 Unity API·지원 명령을 사용하고 GUID를 보존합니다.
3. 임포트·컴파일·도메인 재로드와 연결 복구를 기다립니다. 변경에 맞는 테스트, 실제 Play 동작, Console 오류, 필요한 렌더 캡처를 확인합니다.
4. 문제가 있으면 관련 검사만 다시 수행합니다. 변경·실패·새 우려가 없으면 이미 통과한 검사를 반복하지 않습니다.
5. 검증 후 임시 ticking·입력 라우팅 설정을 복구하고 결과와 미확인 항목을 설명합니다. 시간이 길어지면 [측정 안내](workflow-profiling.md)에 따라 단계와 소요 시간을 기록합니다.

다음은 Pipeline **1.0.0-pre.1** 명령으로 Part 2를 확인하는 예입니다. 조작 차례와 저장 상태를 먼저 확인합니다. 화면 밖의 Editor를 검사할 때만 임시 background ticking을 사용합니다.

```bash
unity command 'scene open' --project-path "$PWD" -- --path Assets/_AirBridge/Scenes/Part2Flight.unity
unity command 'editor set_auto_tick' --project-path "$PWD" -- --enabled true
unity command 'editor.playmode start' --project-path "$PWD"
unity status --until-ready --project-path "$PWD" --timeout 45 --json
unity command 'script eval' --project-path "$PWD" -- --code 'return new { playing = UnityEngine.Application.isPlaying, frames = UnityEngine.Time.frameCount, missionInstance = UnityEngine.Object.FindFirstObjectByType<AirBridge.Mission.FlightMission>()?.GetInstanceID() };'
unity command 'capture game_view' --project-path "$PWD" -- --source screen --output-path Artifacts/Captures/part2-flight.png
unity command 'script eval' --project-path "$PWD" -- --code 'return new { playing = UnityEngine.Application.isPlaying, frames = UnityEngine.Time.frameCount, missionInstance = UnityEngine.Object.FindFirstObjectByType<AirBridge.Mission.FlightMission>()?.GetInstanceID() };'
unity command 'console get' --project-path "$PWD" -- --tail 30 --level error
unity command 'editor.playmode stop' --project-path "$PWD"
unity command 'editor set_auto_tick' --project-path "$PWD" -- --enabled false
```

Play/재로드 직후 일시적 연결 오류가 나면 실제 상태가 안정된 뒤 재시도합니다. 두 조회는 `playing=true`, null이 아닌 같은 `missionInstance`, 증가한 frames여야 합니다. 재시작·재로드 후 카운터 감소는 정지 증거가 아니며 캡처/Play 플래그만으로 통과시키지 않습니다. 프레임 ticking과 입력 포커스는 별개입니다. 일반 조작은 Game 뷰를 클릭하고, 테스트의 임시 Input System 라우팅은 복구해 다른 앱에 입력하는 키를 게임이 소비하지 않게 합니다.

## 자동 테스트와 빌드

동일 폴더를 GUI와 별도 배치 Editor로 동시에 열지 않습니다. 저장·종료를 조율하거나 적절한 별도 작업 사본을 사용합니다. 잠금 파일을 삭제해 우회하지 않습니다.

Unity Play Mode 테스트는 기본 도형과 지도, 독립 비행, 가상 Touch 입력과 HMD 자세 보존, 전체 구조 임무를 검사합니다. `RescueMissionTests`는 전화 응답·AED 적재·조종석 전환과 실제 물리 착륙, 착륙 직후 첫 클릭 회수·인계·재시작을 검사합니다. 별도 인계 연습 검사는 27개 조합의 물품·도착지·인계 연결을 확인합니다. [환경별 실행 결과](status.md#validation)

실행 중인 Editor에서는 Pipeline의 `test run --mode playmode --async-tests true`로 검사하고 `test status`로 결과를 확인할 수 있습니다. `script recompile` 직후에는 기존 연결이 잠시 ready로 보일 수 있으므로 재로드 재연결뿐 아니라 `script recompile_status`의 `completed`/`up_to_date` 및 오류 없음도 확인합니다. 재로드 중의 일시적 연결 단절은 예상되는 상태입니다. Pipeline 1.0.0-pre.1에서 실패 응답에 요약만 보일 때는 `Temp/pipeline_test_status.json`의 개별 결과를 확인하고 `Artifacts/Diagnostics/`에 복사합니다. `Temp/` 결과는 Editor 종료 후 없어질 수 있습니다.

```bash
unity test . --mode PlayMode --output Artifacts/TestResults/playmode.xml --timeout 600 --json
```

그래픽 배치가 Play 진입에 멈추는 호스트에서는 테스트 명령 뒤에 `-- -nographics -noaudio -job-worker-count 2`를 붙여 검사할 수 있습니다. 화면·음향 검증은 별도입니다. 실패한 해당 작업 프로세스만 확인해 정리합니다. `unity build`가 관리하는 플래그를 `--args`로 중복 전달하지 않습니다.

| 빌드 대상 | Editor 메뉴 | 실행 메서드 | 출력 |
| --- | --- | --- | --- |
| 구조 임무 Quest | `AirBridge/Rescue Mission/Build Quest APK` | `AirBridge.Editor.FlightBuild.BuildRescueAndroid` | `Artifacts/Builds/RescueMission/Android/AirBridgeRescueMission.apk` |
| Part 2 Quest | `AirBridge/Part 2/Build Quest APK` | `AirBridge.Editor.FlightBuild.BuildAndroid` | `Artifacts/Builds/Part2/Android/AirBridgePart2.apk` |
| 지도 Android | `AirBridge/Build/Gangwon Map Quest APK` | `AirBridge.Editor.GangwonMapSetup.BuildAndroid` | `Artifacts/Builds/Gangwon/Android/AirBridgeGangwon.apk` |
| 기본 도형 Android | `AirBridge/Build/Android Quest APK` | `AirBridge.Editor.WorkflowDemoSetup.BuildAndroid` | `Artifacts/Builds/Android/AirBridgeDemo.apk` |
| 기본 도형 Linux | `AirBridge/Build/Linux Desktop` | `AirBridge.Editor.WorkflowDemoSetup.BuildLinux` | `Artifacts/Builds/Linux/AirBridgeDemo.x86_64` |

지도 APK CLI 예시:

```bash
unity build . --target Android --execute-method AirBridge.Editor.GangwonMapSetup.BuildAndroid --log-file Artifacts/Logs/build-gangwon-android.log --no-tail --timeout 1200 --allow-dirty-build --json
```

기본 도형은 메서드를 표의 값으로 바꿉니다. Linux는 `--target StandaloneLinux64`를 사용하며 아직 실행 검증하지 않았습니다. `--allow-dirty-build`는 미커밋 변경을 시험하는 옵션으로 커밋·push를 하지 않습니다. 검증할 버전의 재현성이 필요하면 깨끗한 커밋에서 빌드하고 provenance·APK 해시를 기록합니다. 메모리가 제한되면 `--args='-job-worker-count 2'`를 추가할 수 있습니다.

Part 2 메서드는 `Part2Flight`+16개 타일, 지도 메서드는 `GangwonMap`+같은 타일, 기본 도형 메서드는 `WorkflowDemo`만 포함합니다. 전체 Editor Build Settings 목록을 그대로 빌드하면 시작 씬이 다를 수 있으므로 위 메뉴/메서드를 사용합니다. 현재 Part 2처럼 기존 Editor가 열린 상태에서는 해당 메뉴 또는 CLI/Pipeline의 `AirBridge.Editor.FlightBuild.BuildAndroid()` 호출을 사용합니다. 위 `unity build` 배치 예시는 저장·종료를 조율했거나 분리된 작업 사본일 때 사용합니다. Editor 메뉴 빌드는 Build Profiles에서 필요한 플랫폼으로 전환하고 해당 모듈을 설치해야 합니다. 플랫폼 전환은 재임포트를 유발할 수 있습니다.

Android 설정은 ARM64/IL2CPP, Vulkan, min SDK 32, target SDK 자동 선택입니다. 각 Android 데모는 앱 식별자 `edu.snu.airbridge.workflowdemo`와 표시 이름 **AirBridge Workflow Demo**를 공유하므로 서로 대체 설치됩니다.

## Quest 검증 시점과 연결

일상 개발은 노트북에서 진행합니다. **큰 업데이트·주요 통합 단계에서 비정기적으로** Quest 검증을 수행하고, 최종 시연 전 전체 흐름을 기기에서 확인합니다. 작은 기능·PR마다 기기 재연결이나 전체 체크리스트를 요구하지 않습니다. 관측 지도 확인에 이어 2026-11-20 KST Part 2도 사용자가 기본 동작을 확인했습니다. 항목별 확인 범위·측정·APK 출처의 한계는 [status.md](status.md)에 있습니다.

현재 VR 경로는 **Quest 자체의 Android APK 실행**입니다. PC의 Standalone XR 로더는 꺼져 있으므로 Link+Editor Play를 같은 VR 검증 경로로 가정하지 않습니다. 연결·계정 단계는 사용자가, 설치·로그 수집 등 반복 명령은 사용할 수 있는 도구로 에이전트가 담당할 수 있습니다.

1. Quest와 연결된 휴대폰의 Meta Horizon 앱에서 대상 헤드셋의 개발자 모드를 켭니다. 휴대폰 페어링과 노트북의 USB 디버깅 승인은 별개입니다. 개발자 메뉴가 없으면 계정 인증·개발자 팀·기기 관리 제한을 공식 안내에서 확인합니다.
2. 데이터 USB 케이블로 PC에 연결하고 **헤드셋 안에서 USB 디버깅을 허용**합니다. 파일 접근 알림과 구분하며, 필요하면 기기 개발자 설정의 MTP Notification을 확인합니다.
3. SDK의 `platform-tools/adb`로 상태를 확인합니다. `device`는 승인 완료, `unauthorized`는 헤드셋 승인 필요입니다. 목록에 없으면 USB 인식·개발자 모드·디버깅 인터페이스·OS 권한을 나누어 확인하고 무조건 시스템 규칙부터 바꾸지 않습니다.
4. 검증할 APK를 설치하고 **라이브러리 → 알 수 없는 출처 → AirBridge Workflow Demo**에서 실행합니다. Part 2는 병원 바닥 시점·HUD부터 확인하고 왼쪽 X로 시작합니다. 관측 지도 APK라면 아래쪽 지도를 봅니다. 앱 이름이 같으므로 이름만으로 설치된 데모를 구분하지 않습니다.

macOS/Linux 명령 예시입니다. SDK 도구 경로와 기기 식별자는 로컬 값으로 지정하고 저장소에 실제 값을 넣지 않습니다. Windows는 `adb.exe`와 해당 셸 문법을 사용합니다.

```bash
AIRBRIDGE_ADB="/path/to/Android/SDK/platform-tools/adb"
"$AIRBRIDGE_ADB" devices -l
AIRBRIDGE_QUEST_SERIAL="replace-with-your-local-device-serial"
"$AIRBRIDGE_ADB" -s "$AIRBRIDGE_QUEST_SERIAL" install -r Artifacts/Builds/Gangwon/Android/AirBridgeGangwon.apk
"$AIRBRIDGE_ADB" -s "$AIRBRIDGE_QUEST_SERIAL" shell am force-stop edu.snu.airbridge.workflowdemo
```

마지막 명령은 검증이 끝난 뒤 해당 데모 앱만 종료할 때 사용합니다. 앱은 기기에 남습니다. 결과 기록 후 전송이 끝났다면 USB를 분리할 수 있습니다. 연결 설정의 최신 메뉴와 계정 요건은 [Meta 공식 안내](https://developers.meta.com/vr/documentation/android-apps/enable-developer-mode/)를 참고합니다.

### Part 2를 Quest 3에서 검토할 때

기기 세션이 잡혔을 때 필요한 항목을 고르는 목록입니다. 기본 동작 확인과 아래 전체 검사·성능 측정은 구분합니다. `FlightBuild.BuildAndroid`로 만든 Part 2 APK를 사용하고, 항목별 실제 확인 결과를 남깁니다.

- [ ] 병원 바닥에서 시작, HUD 가독성, 양안 화면과 고개 추적
- [ ] 왼쪽 X 시작, 양 스틱의 이동·yaw·상승/하강, 중립에서의 비행 응답
- [ ] 왼쪽 grip 정밀 조작, 오른쪽 grip 제동, 오른쪽 B 시점 전환과 시야 안정성
- [ ] 목적지 안내, 형광 착륙 링 접근·착륙 성공, 충돌/실패 표시
- [ ] 오른쪽 A 초기화 후 X로 재시작; 선택한 시점 유지와 상태 복구
- [ ] 불편함·화면 깨짐·종료 여부, 필요 시 FPS·메모리·장시간 안정성

### 지도 PR을 Quest 3에서 검토할 때

아래는 기기 검증 세션용 양식이며 모든 PR의 필수 merge 조건은 아닙니다. 검증할 코드에서 지도 APK를 빌드하거나 출처가 확인된 APK를 받습니다. 기존 APK를 재사용했다면 최신 PR 커밋의 재빌드 검증과 구분합니다.

- [ ] VR 앱 실행, 양안 화면, 머리 추적, 아래쪽 지도와 안내판 가독성
- [ ] 왼쪽 스틱 이동, 오른쪽 스틱 좌우 회전·상하 높이, 오른쪽 A 위치·방향 복귀
- [ ] 스틱 중립에서 정지, Quest용 화면 안내, 리그 방향과 머리 방향의 구분
- [ ] 여러 타일 구간의 로딩/해제, 최대 9개 표시, 종료·끊김·화면 깨짐·불편함
- [ ] 필요 시 프레임 시간·FPS·메모리·장시간 안정성 측정 및 최종 시연 전체 흐름

**커밋/소스 상태, APK 해시·빌드 시점, Quest 모델·OS, 항목별 결과·재현 방법**을 기록합니다. 체크박스는 완료 기록이 아닙니다. 현재 기기/계정 식별자와 인증정보를 로그에서 제거하고, 정확한 빌드 일치를 확인하지 못했으면 그 한계를 명시합니다. 일반 PR은 확인한 범위와 후속 QA를 메모해 통합할 수 있습니다.

## GitHub 협업

각 팀원은 자신의 작업 사본과 작업 브랜치에서 개발합니다. 공유 씬을 동시에 수정하면 담당 범위를 먼저 조율합니다. `commit`은 로컬 이력 기록, `push`는 원격 브랜치 전송, `PR`은 통합 검토 요청, `merge`는 `main`에 실제 통합하는 단계입니다.

1. 현재 변경을 보존하고 인증된 `fetch`로 최신 `main`을 확인한 뒤, 한 목적의 작업 브랜치를 만듭니다.
2. 구현·관련 테스트·문서를 함께 정리합니다. 큰 작업은 독립적으로 검토·통합할 수 있는 단위로 나눕니다.
3. 평소에는 PC/Editor와 관련 자동 검사를 사용하고, 큰 업데이트·통합 단계라면 합의한 비정기 Quest 검증을 포함합니다. 작은 작업을 다음 기기 검증 때까지 방치하지 않습니다.
4. 완료된 변경은 diff와 `.meta`·패키지 고정·설정·문서를 확인하여 commit·push하고 PR을 올립니다. 완료된 브랜치에 무관한 새 기능을 쌓지 않습니다.
5. 검토 후 `main`에 merge하고 실제 원격 반영을 확인합니다. 팀원은 기존 작업을 보존한 뒤 통합된 변경을 받습니다.
6. 고유 로컬 커밋·미push·미커밋 수정·새 파일을 보존하고, 완료된 **원격 브랜치와 로컬 브랜치를 각각 삭제**합니다. 다음 작업은 최신 `main` 기준의 새 브랜치에서 시작합니다.

**작업 브랜치는 목적을 달성하면 정리하고, `main`은 장기 통합 기준으로 유지합니다.** 일수 제한만으로 지우지 않습니다. Squash/rebase는 커밋 ID가 달라질 수 있어 실제 변경 통합을 확인합니다. 안전 삭제가 거부되면 원인을 확인하고 무조건 강제 삭제하지 않습니다. 다른 팀원이 사용하는 브랜치는 조율합니다.

원격 브랜치 삭제는 로컬 삭제와 별개이며, 미커밋 파일을 공유해 주지도 않습니다. `origin/...` 역시 마지막 조회의 로컬 기록이므로 최신 원격 상태와 다를 수 있습니다. 인증이 없으면 확인한 근거와 사용자 보고를 구분하고, 토큰을 대화·문서에 붙이지 않습니다. 로컬 `main`이 오래됐고 Editor가 열려 있다면 무작정 그 브랜치로 전환해 프로젝트 파일을 되돌리지 말고, 변경 보존과 최신 기준점 확보를 먼저 진행합니다.

문서 수정·상태 확인과 commit·push·merge 요청은 구분하며 기존 권한 범위를 따릅니다. 인계 시 미공유 작업과 PR·merge·삭제 중 남은 단계를 명시합니다.

## Git에 공유하는 것과 각자의 환경

| 공유 | 로컬 또는 별도 저장 |
| --- | --- |
| 소스·필수 생성 에셋과 `.meta`, 씬·프리팹·재질 | `Library/`, `Temp/`, `Logs/`, `UserSettings/`, IDE 캐시 |
| manifest/lockfile, 필요한 `ProjectSettings/`, `Assets/XR/` | 설치된 Editor·CLI·SDK·NDK·JDK, 개인 절대 경로 |
| 문서, portable 도구, 데이터 provenance·라이선스 | 로그인·라이선스·토큰·서명키·장치 식별자·개인 에이전트 설정 |
| 작은 가공 지도 입력과 런타임 데이터 | `data/raw/`, `Artifacts/`의 APK·로그·캡처·측정 결과 |

파일이 생성되거나 숨김 속성이라는 이유만으로 공유 여부를 결정하지 않습니다. 필요한 생성 에셋은 공유하되 캐시는 제외합니다. `.gitignore`는 이미 추적한 파일에 적용되지 않으므로 staging 전에 실제 diff·추적·ignore 상태를 확인합니다. 다른 사람의 변경을 일괄 staging하거나 개인 설정 폴더를 복사하지 않습니다.

현재 작은 지도에는 무거운 외부 모델·텍스처가 없습니다. 큰 데이터·바이너리·영상이 추가되면 크기·라이선스·재현성에 따라 Git LFS나 외부 저장을 선택하고 팀의 다운로드/생성 절차를 기록합니다. 현재 체크아웃의 최대 파일만 보고 미래에도 LFS가 불필요하다고 단정하지 않습니다.

## 문제 해결

먼저 컴파일/Safe Mode, 잘못된 대상, 재로드/IPC, SDK 누락, 자원 종료, 실제 lock 소유자를 구분합니다. 다른 앱·프로세스를 무차별 종료하거나 보호 기능을 끄지 않습니다.

| 증상 | 확인·대응 |
| --- | --- |
| 연결 없음/시간 초과 | 프로젝트·인스턴스와 CLI/Pipeline 버전·컴파일 상태를 확인합니다. ready 표시와 컴파일 완료는 별개이며, 재로드 뒤 실제 상태를 읽습니다. |
| Play/재로드 직후 잘못된 응답 | 일시적 `No Pipeline instance found`/응답 형식 오류가 관찰됐습니다. 안정된 연결에서 재시도하고 게임 오류와 구분합니다. 새 Editor 중복 실행·패키지 변경부터 하지 않습니다. |
| Skill 초기화 버전 불일치 | Part 2 당시 범용 create-xr 검사 스크립트가 pinned Pipeline의 응답을 읽지 못했습니다. 해당 초기화 절차는 중단하고 기존 OpenXR·핀을 유지한 지원 CLI/Pipeline 경로로 완료했습니다. 업데이트 후 재확인하되 자동 downgrade/프로젝트 재생성을 복구책으로 삼지 않습니다. |
| 샌드박스에서만 실패 | 캐시 쓰기·로컬 IPC 권한을 확인합니다. 인증정보를 프로젝트로 옮기지 않습니다. |
| 키 입력/프레임 정지 | Game 뷰 포커스와 같은 인스턴스의 frame 증가를 따로 확인합니다. 임시 ticking/focus 설정을 복구합니다. |
| 첫 실행 지연 | 패키지 복원·셰이더 컴파일을 기다리고 [계측](workflow-profiling.md)합니다. 초기화·재설치·캐시 공유부터 하지 않습니다. |
| Android 실패 | 해당 Editor의 Android 모듈·SDK/NDK/JDK와 첫 오류를 확인합니다. PC 성공만으로 Android를 통과시키지 않습니다. |
| 예상치 못한 종료 | 메모리/종료 기록을 확인합니다. 앱 정리는 사람과 조율하고 실패 작업 소유가 입증된 보조 프로세스만 정리합니다. |
| 여러 인스턴스/잠금 | `fuser -v Temp/UnityLockfile` 또는 `lsof Temp/UnityLockfile` 등으로 소유자를 확인합니다. 저장하지 않은 작업을 보존하고 필요할 때 정상 종료합니다. lock 강제 삭제는 하지 않습니다. |
| 임시 worktree 빌드 용량 | /tmp가 RAM 디스크인지 확인합니다. 새 Android 캐시가 수 GiB로 커져 복사 실패한 사례가 있습니다. 충분한 디스크·분리 캐시를 사용하고 원본 프로젝트의 mutable Library는 공유하지 않습니다. |
| Linux ADB 승인 후 연결 불안정 | USB/개발자 모드/실제 승인과 SDK·백엔드를 구분합니다. ADB 36.0.0 사례에서는 `ADB_LIBUSB=0` native 백엔드로 연결됐습니다. [공식 릴리스 노트](https://developer.android.com/tools/releases/platform-tools)를 확인하며 이 호스트 옵션을 프로젝트 공통 설정에 넣지 않습니다. |
| 호스트 그래픽/오디오 | 검증 호스트의 `-force-glcore -noaudio -job-worker-count 2` 우회는 로컬 사례입니다. 팀 공통 실행/Quest 렌더링 설정으로 복사하지 않으며, 오디오·다른 OS 검증을 뜻하지 않습니다. |

계정/토큰이 들어갈 수 있는 원문 로그는 ignored 출력에 보관합니다. 채팅·이슈·Git에는 관련 오류를 비밀정보 없이 요약합니다.
