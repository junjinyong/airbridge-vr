# 개발 환경과 작업 절차

이 문서는 새 팀원과 에이전트가 같은 저장소를 재현하고 작업을 이어가기 위한 안내입니다.
현재 구현·검증 여부는 [status.md](status.md), 작업 원칙은 [AGENTS.md](../../AGENTS.md)를 함께 확인합니다.
주 독자는 팀원이며 한국어·영어를 혼용할 수 있습니다. 에이전트용 지침과 내부 참조 문서는 영어로 유지합니다.

## 프로젝트를 처음 받았을 때

1. Git으로 [공유 저장소](https://github.com/junjinyong/airbridge-vr)를 받고 프로젝트가 포함된 브랜치를 선택합니다. 초기 공유 커밋·브랜치와 확인 범위는 [status.md](status.md)에 있습니다. 저장소 루트에 `Assets`, `Packages`, `ProjectSettings`가 있는지 확인합니다. `main`에 아직 합쳐지지 않은 브랜치의 프로젝트를 받으려면 해당 브랜치를 선택해야 합니다.
2. `ProjectSettings/ProjectVersion.txt`에 적힌 Unity Editor를 Unity Hub에서 설치합니다. 초기 버전은 **6000.3.24f1 LTS**입니다.
3. PC에서 Play할 때는 헤드셋이 필요하지 않습니다. Android APK를 빌드하려면 같은 Editor의 **Android Build Support**, **Android SDK & NDK Tools**, **OpenJDK** 모듈을 설치합니다.
4. Unity Hub에서 기존 프로젝트로 저장소 루트를 추가하고 엽니다. 패키지는 `Packages/manifest.json`과 `packages-lock.json`으로 복원됩니다.
5. `Assets/_AirBridge/Scenes/WorkflowDemo.unity`를 열고 Play합니다. Game 뷰를 클릭한 뒤 키보드로 조작합니다.

이미 만들어진 프로젝트를 매번 initialize하지 않습니다. `AirBridge/Setup/Create Workflow Demo (once)`는 최초 생성에 사용한 도구이며, 씬이 있으면 덮어쓰기를 거부합니다. 새 기능은 기존 소스·씬·프리팹을 편집해서 추가합니다.

에디터에서 자동으로 프로젝트 업그레이드를 제안하더라도 팀의 기준 버전부터 확인합니다. 개인 PC의 설치 버전에 맞추기 위해 프로젝트 버전이나 패키지를 임의로 올리지 않습니다.

## 데모에서 확인할 동작

- 바닥, 주황 큐브, 초록 구와 착륙 표식, 파란 드론이 보입니다.
- WASD 또는 방향키: 수평 이동. Q/E: 하강/상승. R: 초기 위치 복귀.
- 이동 범위는 작은 씬 안으로 제한합니다. 충돌·추력·전력 계산이 없는 작업 경로 확인용 이동입니다.
- 안내판의 `LIVE` 시간이 진행되고 드론 위치가 바뀝니다. 정지된 화면만으로 실행 성공을 판단하지 않습니다.
- Android 빌드에서는 Quest용 XR Origin과 헤드 추적 카메라를 활성화합니다. 왼쪽 스틱: 수평 이동, 오른쪽 스틱: 높이, 오른쪽 A: 초기화입니다. 실기 검증 전까지 이 입력은 구성 완료 상태로만 취급합니다.

## Codex CLI와 Unity CLI의 역할

사용자는 계속 Codex CLI에서 자연어로 요청합니다. Unity CLI는 에이전트가 호출하는 별도 실행 도구입니다. 사용자가 대화 장소를 바꿀 필요는 없습니다.

Unity Editor 안의 `com.unity.pipeline` 패키지가 Unity CLI 명령을 받아 현재 프로젝트를 읽거나 수정합니다. 에이전트용 Unity 사용 지침을 설치하는 것과, 프로젝트에 Pipeline을 구성하는 것과, 실제 Editor에 연결되는 것은 별개의 단계입니다.

Unity CLI는 각자의 PC에 별도로 설치합니다. 설치 경로와 로그인 상태는 Git으로 복사하지 않습니다. 기본 실행에는 Codex나 Unity CLI가 필요하지 않습니다. Unity Editor에서 직접 Play하면 됩니다.

저장소 루트에서 다음을 확인합니다. 예시는 macOS/Linux 셸 기준이며 Windows에서도 같은 CLI 명령을 사용할 수 있습니다. 경로는 각자의 clone 위치를 지정합니다.

```bash
unity --version
unity open .
unity status --project-path "$PWD" --json
unity command --project-path "$PWD" --detail compact --json
```

`unity status`는 연결된 Editor를 조회합니다. 로컬 캐시 복원과 컴파일이 끝나기 전에는 연결이 나타나지 않을 수 있습니다. CLI 버전과 Pipeline 버전은 프로젝트의 Unity Editor 버전과 다른 번호 체계를 사용합니다. 명령의 실제 사용법은 설치된 `unity --help` 및 연결된 Editor의 명령 목록으로 확인합니다.

## 사람과 에이전트의 조작 차례

Editor가 열려 있으면 그대로 두고 사용해도 됩니다. 사용자는 직접 Play하거나 씬을 살펴보고 편집할 수 있습니다. 에이전트의 지시가 있을 때만 테스트해야 하는 것은 아닙니다. 에이전트는 요청을 처리하는 동안 도구를 호출하며, 응답이 끝난 뒤 사용자의 Editor를 계속 감시하거나 자동 조작하지 않습니다.

- **에이전트가 구현·검증할 때:** 시작 전에 Play 조작이나 Editor 재시작 여부를 안내합니다. 같은 Editor를 함께 조작하면 결과가 섞일 수 있으므로, 사용자는 관찰하고 직접 테스트를 시작할 때 차례를 맞춥니다. 통상 작업의 명령마다 별도 승인을 받지는 않습니다.
- **사용자에게 테스트를 넘길 때:** 실행할 씬, 조작, 기대 결과와 확인할 항목을 알려 줍니다. 사용자가 테스트를 끝내거나 차례를 넘길 때까지 에이전트는 Play/Stop·씬 변경·Editor 종료 및 재로드를 일으킬 코드 수정을 피합니다. 독립적인 문서 작업 등은 계속할 수 있습니다.
- **사용자가 직접 작업 중일 때:** 다음 요청에 “지금 내가 테스트 중이니 Editor는 건드리지 말고 설명해 줘” 또는 “테스트 끝났으니 이어서 수정해 줘”처럼 상태를 알려 주면 조율하기 쉽습니다. 에이전트도 기존 상태와 저장하지 않은 작업부터 확인합니다.
- **Editor를 닫아야 할 때:** 별도 배치 테스트·빌드나 오류 복구처럼 이유가 있을 때만 안내하고 진행합니다. 사용자가 작업 중이면 마무리할 차례를 먼저 맞춥니다. 새 기능을 수정할 때마다 창을 닫았다 여는 방식은 기본 절차가 아닙니다.

Play는 같은 버튼으로 정지할 수 있습니다. 씬을 편집해 보존하려면 Play를 멈춘 편집 상태에서 작업하고 저장합니다. Play 중 씬 오브젝트의 임시 변경은 정지하면 보통 사라집니다. 초기 설정 때 발생한 충돌·잠금 오류는 정상적인 테스트 절차와 구분합니다.

## 반복 작업

1. 작업 브랜치, diff, 공유 문서와 현재 Editor의 프로젝트 경로를 확인합니다.
2. 사용자와 씬 편집·Play 조작 차례를 맞추고 저장하지 않은 작업을 보호합니다.
3. 에이전트는 C#을 수정하고 씬·프리팹은 Unity API 또는 지원되는 Editor 명령으로 변경합니다.
4. 재컴파일·도메인 재로드가 끝난 뒤 연결 상태를 확인합니다.
5. Play Mode에서 프레임 진행과 실제 동작을 확인하고 Console 오류를 읽습니다. 필요한 화면은 `Artifacts/` 아래에 캡처해 확인합니다.
6. 오류를 수정하고 관련 검사를 다시 실행합니다. 어떤 검사가 자동인지, 어떤 부분이 사용자 또는 Quest 확인을 기다리는지 보고합니다.
7. 검증을 위해 Play했다면 끝날 때 정지하고, 사용자가 열어 볼 씬과 조작법을 안내합니다.

화면 밖의 Editor는 실행이 느려지거나 정지할 수 있습니다. 현재 Pipeline에 `editor set_auto_tick`이 있는지 확인하고, 자동 검증 전에 사용합니다. Play 진입 후 연결 복구와 프레임 진행을 확인합니다. 아래는 Pipeline **1.0.0-pre.1**에서 확인한 명령입니다. 예전 내장 가이드의 `editor_play`, `set_autotick`, `capture_game_view` 등과 이름·인자가 다르므로 연결된 패키지의 목록을 기준으로 합니다.

```bash
unity command 'scene open' --project-path "$PWD" -- --path Assets/_AirBridge/Scenes/WorkflowDemo.unity
unity command 'editor set_auto_tick' --project-path "$PWD"
unity command 'editor.playmode start' --project-path "$PWD"
unity status --until-ready --project-path "$PWD" --timeout 45 --json
unity command 'script eval' --project-path "$PWD" -- --code 'return new { playing = UnityEngine.Application.isPlaying, frames = UnityEngine.Time.frameCount, droneInstance = UnityEngine.Object.FindFirstObjectByType<AirBridge.Drone.WorkflowDemoDrone>().GetInstanceID() };'
unity command 'capture game_view' --project-path "$PWD" -- --source screen --output-path Artifacts/Captures/workflow-demo.png
unity command 'script eval' --project-path "$PWD" -- --code 'return new { playing = UnityEngine.Application.isPlaying, frames = UnityEngine.Time.frameCount, droneInstance = UnityEngine.Object.FindFirstObjectByType<AirBridge.Drone.WorkflowDemoDrone>().GetInstanceID() };'
unity command 'console get' --project-path "$PWD" -- --tail 30 --level error
unity command 'editor.playmode stop' --project-path "$PWD"
unity command 'editor set_auto_tick' --project-path "$PWD" -- --enabled false
```

`--` 뒤는 Editor 명령의 인자입니다. 예를 들어 CLI의 타임아웃과 Editor 명령의 타임아웃은 단위나 이름이 다를 수 있어 분리합니다. 위 두 번의 조회 모두 `playing=true`이고 같은 `droneInstance`를 가리키면서 프레임 값이 증가하는지 확인합니다. 중간에 Play를 정지·재시작하거나 스크립트를 재로드하면 비교 조건이 달라집니다. 프레임 값이 줄었다는 이유만으로 실행 정지 문제로 판단하지 않습니다. 캡처만 성공하거나 Play 상태라고 나오는 것만으로 프레임 진행·입력 동작이 검증되지는 않습니다. 임시 런타임 변경은 Play를 멈추면 사라지므로 지속할 변경은 소스·직렬화된 에셋에도 반영합니다. 자동 검증용 ticking도 작업 후 원래 상태로 복구합니다.

## 자동 테스트와 빌드

같은 프로젝트가 Editor에 열려 있으면 별도의 배치 프로세스로 다시 열지 않습니다. 저장 후 닫거나, Git의 다른 작업 사본에서 배치 검증합니다. 종료 명령이 수락되어도 프로세스 종료까지 시간이 걸릴 수 있으므로 실제 종료와 잠금 해제를 확인한 뒤 배치 작업을 시작합니다. 잠금 파일을 삭제해 우회하지 않습니다. 배치 작업이 끝나면 `unity open .`으로 다시 열 수 있습니다.

Play Mode 테스트는 가상 키보드 입력을 실제 Input System에 보내 이동·초기화와 PC 카메라 선택을 확인합니다.
포커스 없는 배치 실행에서는 Input System의 Game 뷰 포커스 정책 때문에 가상 키 입력도 차단될 수 있습니다. 테스트는 실행 중에만 입력 라우팅을 바꾸고 원래 설정을 복구합니다. 일반 개발에서는 Game 뷰를 클릭하면 되며, 사용자가 다른 창에서 타이핑할 때 드론이 움직이도록 프로젝트 설정을 바꾸지 않습니다.

```bash
unity test . --mode PlayMode --output Artifacts/TestResults/playmode.xml --timeout 600 --json
```

이 노트북에서 그래픽 배치 실행이 Play 진입 단계에 멈춘 경우에는 테스트용으로 `-- -nographics -noaudio -job-worker-count 2`를 뒤에 붙여 검사할 수 있습니다. 그래픽·오디오를 끈 검사는 화면·음향 검증을 대신하지 않으므로 렌더링과 실제 Quest 검증을 별도로 수행합니다. 원래 실행 중인 사용자의 Editor와 잠금을 먼저 확인하고, 실패한 작업 프로세스임이 확인된 경우에만 종료·재시도합니다.

Quest용 Android APK:

```bash
unity build . --target Android --execute-method AirBridge.Editor.WorkflowDemoSetup.BuildAndroid --log-file Artifacts/Logs/build-android.log --no-tail --timeout 1200 --allow-dirty-build --json
```

Linux 데스크톱 빌드:

```bash
unity build . --target StandaloneLinux64 --execute-method AirBridge.Editor.WorkflowDemoSetup.BuildLinux --log-file Artifacts/Logs/build-linux.log --no-tail --timeout 1200 --allow-dirty-build --json
```

`--allow-dirty-build`는 아직 커밋하지 않은 로컬 변경을 시험할 때 사용하는 옵션이며 변경을 커밋하거나 push하지 않습니다. 정식 재현 검증은 커밋된 깨끗한 작업 사본에서 수행하는 편이 좋습니다. 빌드 결과는 각각 `Artifacts/Builds/Android/AirBridgeDemo.apk`, `Artifacts/Builds/Linux/AirBridgeDemo.x86_64`에 생성됩니다.

Android minimum SDK는 32이고 target SDK는 Unity의 자동 선택을 사용합니다. 첫 검증 APK의 target SDK는 설치된 도구 체인에서 36으로 선택됐습니다. 다른 PC에서도 실제 APK의 SDK·ABI를 확인하며, 배포 요구에 따라 target SDK를 고정할 때는 공유 설정 변경으로 검토합니다. 메모리가 제한된 PC에서는 빌드 명령에 `--args='-job-worker-count 2'`를 추가할 수 있습니다. 첫 Android 빌드는 패키지 가져오기·셰이더·IL2CPP·Gradle 작업으로 수 분 걸릴 수 있습니다.

Editor에서도 `AirBridge/Build` 메뉴를 사용할 수 있습니다. 대상 플랫폼의 빌드 모듈을 설치하고 Build Profiles에서 해당 플랫폼으로 전환해야 합니다. 빌드 후 플랫폼을 전환하면 패키지·에셋을 다시 가져올 수 있습니다.

## Quest가 없을 때와 확보했을 때

지금 할 수 있는 것은 PC 실행, 공통 로직, 입력 시뮬레이션, Android 빌드 검사입니다. APK 생성만으로 실제 헤드셋 추적·컨트롤러·스테레오 렌더링·프레임률을 검증했다고 보고하지 않습니다.

Quest를 확보하면 큰 기능이나 무거운 환경을 추가하기 전에 이 작은 APK부터 확인합니다.

1. 기기의 개발자 모드와 USB 디버깅을 설정하고 PC 연결을 승인합니다.
2. 빌드한 APK를 설치해 **Quest 자체에서** 실행합니다. 예: 로컬 Android SDK의 `adb install -r Artifacts/Builds/Android/AirBridgeDemo.apk`.
3. 앱 실행, 머리 추적, 양안 화면, 스틱 이동·높이·초기화, 안내판 가독성을 확인합니다.
4. 기기와 OS, 사용한 커밋, 결과와 오류를 기록합니다. 추후 기기 성능도 측정합니다.
5. 중요한 패키지·렌더링·XR 상호작용·환경 변경 뒤에 기기 검증을 반복합니다.

Link를 통한 PC 실행이나 Editor 시뮬레이터는 Quest에서 APK를 실행하는 검증을 대신하지 않습니다. 최종 시연은 개발 도구 연결 없이 앱만으로 전체 흐름을 반복합니다.

### 지도 PR을 Quest 3에서 검토할 때

현재 구성한 VR 실행 경로는 **Android APK를 Quest 자체에 설치해 실행**하는 방식입니다. PC Editor에서는 데스크톱 카메라를 쓰고 Standalone XR 로더를 끄므로, Link를 연결하고 Editor의 Play만 눌러서는 같은 VR 검증을 할 수 없습니다.

PR의 최신 커밋을 받은 뒤 `AirBridge/Build/Gangwon Map Quest APK`로 빌드합니다. CLI 실행 방법과 출력 경로는 아래 지도 데모 절에 있습니다. APK는 Git에 들어 있지 않으므로 직접 빌드하거나 해당 커밋의 빌드 파일을 별도로 받아야 합니다. 기본 도형 데모용 APK와 지도 APK를 구분합니다.

- [ ] APK가 Quest에서 VR 앱으로 실행되고 양안 화면과 머리 추적이 동작하는지 확인합니다. 지도는 처음 관측 시점의 **아래쪽**에 있으므로 고개를 내려 봅니다.
- [ ] 왼쪽 스틱으로 수평 이동, 오른쪽 스틱 좌우로 회전·상하로 높이 조절, 오른쪽 A로 초기 위치·방향 복귀를 확인합니다. 머리 추적과 관측 리그의 가상 회전은 별개이며, 이동 방향은 리그의 가상 방향 기준입니다.
- [ ] 스틱을 놓으면 움직임이 멈추는지, 화면의 조작 안내가 Quest용인지, 안내판·지도 가독성이 괜찮은지 확인합니다.
- [ ] 여러 타일 구역을 이동하면서 강제 종료·심한 끊김·화면 깨짐·불편함이 있는지 확인합니다. 상세 타일 표시의 상한은 9개이며, 가능하면 기기에서 프레임 시간과 메모리도 측정합니다.

검증 결과에는 **커밋 SHA, Quest 모델·OS 버전, 사용한 APK/빌드 시점, 항목별 결과와 재현 방법**을 PR에 남깁니다. 오류 로그는 인증정보를 제거해 공유합니다. 위 체크박스는 조원용 확인 양식이며 아직 검증을 마쳤다는 기록이 아닙니다. 확인한 버전과 병합할 버전이 같은지 검토한 뒤 merge합니다.

## 강원도 지도 데모

`Assets/_AirBridge/Scenes/GangwonMap.unity`를 열고 Play합니다. 기존 `WorkflowDemo`는 그대로 사용할 수 있습니다. 지도는 인제읍 주변 2×2km만 포함하는 별도 실험 씬입니다.

- WASD: 바라보는 수평 방향을 기준으로 전후·좌우 이동. ←/→: 제자리에서 좌우 회전(초당 60도). ↑/↓는 사용하지 않습니다. Q/E: 하강/상승. R: 초기 위치와 방향으로 복귀. Game 뷰를 클릭한 뒤 조작합니다.
- Quest: 왼쪽 스틱은 수평 이동, 오른쪽 스틱 좌우는 회전·상하는 높이, 오른쪽 A는 위치·방향 초기화입니다. 작은 회전 입력에는 데드존을 두었습니다. 실제 헤드셋 동작·멀미·UI 가독성은 아직 검증하지 않았습니다.
- 화면의 `Detail tiles`는 최대 9개입니다. 좌우·남북으로 충분히 이동하면 상세 타일이 교체되고, 먼 지역은 간단한 지형으로 남습니다. 지도 밖으로는 이동하지 않습니다.
- 도로·건물은 OSM 데이터가 있는 곳만 표시됩니다. 실사 텍스처나 실제 건물 외형이 아니며, 높이와 도로 폭 일부는 추정값입니다. 높이 데이터에는 나무·건물의 영향이 포함될 수 있습니다.
- 같은 Play 버튼으로 정지합니다. 상세 타일 씬을 모두 수동으로 열면 스트리밍 검증 조건이 달라지므로 시작할 때는 지도 루트 씬만 엽니다.

데모 실행에는 Python이나 재다운로드가 필요하지 않습니다. 재가공은 [데이터 안내](../../data/README.md), 출처·라이선스는 [NOTICE](../../data/NOTICE.md), 구조와 성능 한계는 [기술 문서](geodata.md)에 있습니다. Unity가 거리별 로딩을 자동으로 결정하는 것은 아니며, 현재 코드가 로드 범위를 정하고 씬·미사용 에셋을 해제합니다. 실제 Quest 메모리와 프레임 지연은 기기에서 따로 측정해야 합니다.

지도 전용 APK는 Editor의 `AirBridge/Build/Gangwon Map Quest APK` 또는 다음 명령으로 만듭니다. 별도 배치 실행 전 Editor 저장·종료 절차는 위 안내를 따릅니다.

```bash
unity build . --target Android --execute-method AirBridge.Editor.GangwonMapSetup.BuildAndroid --log-file Artifacts/Logs/build-gangwon-android.log --no-tail --timeout 1200 --allow-dirty-build --args='-job-worker-count 2' --json
```

결과는 `Artifacts/Builds/Gangwon/Android/AirBridgeGangwon.apk`입니다. 지도 APK는 기존 데모와 같은 앱 식별자를 사용하므로 기기에 설치하면 기존 데모 앱을 대체합니다. 두 APK 빌드는 서로 별도 경로에 보관합니다.

## GitHub 협업

각 팀원은 자신의 PC에 받은 작업 사본과 작업 브랜치에서 개발합니다. 사람과 에이전트는 그 작업 사본 안에서 조작 차례를 맞춥니다. 여러 사람이 같은 공유 씬을 동시에 수정할 때는 담당 범위를 먼저 조율합니다.

| 단계 | 의미 |
| --- | --- |
| commit | 선택한 변경을 로컬 Git 이력에 기록합니다. |
| push | 로컬 커밋을 GitHub의 해당 브랜치로 전송합니다. |
| PR (Pull Request) | 브랜치의 변경을 다른 브랜치에 합치기 위한 검토를 요청합니다. |
| merge | 검토한 변경을 `main` 등 통합 대상 브랜치에 실제로 합칩니다. |

1. 작업 전 현재 브랜치와 변경 사항을 확인하고, 기존 작업을 보존한 채 목적에 맞는 브랜치를 만듭니다.
2. 구현·검증 후 diff를 검토하고 공유할 파일을 선택해 커밋합니다. 에셋의 `.meta`, 패키지 고정 파일, 필요한 설정·문서를 함께 확인합니다.
3. 작업 브랜치를 push하고, 로컬과 GitHub에서 브랜치 이름·커밋 SHA(커밋 식별자)가 일치하는지 확인합니다.
4. PR에서 변경 목적·검증 결과·남은 한계를 공유하고, 검토 후 대상 브랜치에 합칩니다. 팀원은 자신의 작업을 보존한 뒤 통합된 변경을 받아 실행합니다.

**push 성공은 PR 생성이나 `main` 병합 완료를 뜻하지 않습니다.** 프로젝트가 어느 브랜치에 있는지 먼저 확인하며, 받은 브랜치에 프로젝트 파일이 없다고 새 Unity 프로젝트를 만들지 않습니다. 최초 공유 기준점과 당시 확인 결과는 [status.md](status.md)에 기록합니다.

원격 추적 참조(`origin/...`)는 로컬에 기록된 원격 브랜치 상태이며, 항상 GitHub의 최신 상태를 뜻하지는 않습니다. `update by push` 기록은 해당 시점의 push 근거입니다. 실시간 원격 조회가 인증 문제로 막히면 에이전트는 확인한 로컬 근거와 미확인 항목을 구분해 안내합니다. 계정 로그인·인증은 각자의 환경에서 처리하고 토큰을 채팅이나 공유 문서에 붙이지 않습니다.

문서 수정이나 상태 확인을 요청하는 것과 commit·push·merge를 요청하는 것은 구분합니다. 이미 공유까지 맡긴 요청이 있다면 그 범위에 따라 진행합니다. 에이전트가 로컬 문서만 수정했다면, 그 변경을 팀에 공유하려면 별도로 커밋·push해야 합니다.

## Git에 공유하는 것과 각자의 환경

| Git으로 공유 | 각자 설정하거나 재생성 |
| --- | --- |
| `Assets/`와 모든 `.meta`, 씬·재질·코드 | Unity Editor·Unity CLI·Android 도구 설치 |
| `Packages/manifest.json`, `packages-lock.json` | 패키지 다운로드 캐시와 `Library/` |
| 공유 `ProjectSettings/`, `Assets/XR/` 설정 | `UserSettings/`, 창 배치, 개인 IDE 설정 |
| 문서, `.gitignore`, `.gitattributes` | 로그인·라이선스·서명키·토큰·장치 승인 |
| 재현 가능한 테스트와 빌드 코드 | `Artifacts/`의 로그·캡처·리포트·빌드 |

`Assets/XR/`는 Unity XR 패키지가 관리하는 공유 설정입니다. 프로젝트 소유 코드와 데모 에셋은 `Assets/_AirBridge/` 아래에 둡니다. 에셋을 옮길 때 `.meta`를 함께 보존하며 가능한 한 Unity Editor에서 이동합니다.

필수 패키지 다운로드와 외부 에셋 다운로드는 구분합니다. 이 데모에는 외부 모델·텍스처·폰트가 없습니다. 나중에 에셋이나 대형 지리 데이터를 추가할 때 라이선스·출처·Quest 성능·Git/LFS 저장 방식을 먼저 확인합니다.

## 문제 해결

- **CLI 연결이 없거나 명령이 시간 초과됨:** Editor의 프로젝트 경로와 컴파일 상태를 확인합니다. Safe Mode에서는 Pipeline이 로드되지 않을 수 있습니다. Console 또는 Editor 로그의 C# 오류부터 해결합니다.
- **제한된 실행 환경에서만 Package Manager/CLI가 실패함:** Unity는 사용자 캐시 쓰기와 로컬 프로세스 통신이 필요합니다. 샌드박스가 이를 막는지 확인하고, 허용된 로컬 실행 방식으로 재검증합니다. 기동 실패를 프로젝트 오류로 단정하거나 개인정보를 저장소로 옮기지 않습니다.
- **키가 반응하지 않음:** Game 뷰에 포커스를 주고 Console을 확인합니다. 씬의 `Demo Controls`와 Input System이 활성화되어 있는지 확인합니다.
- **첫 실행이 오래 걸림:** 패키지 복원·셰이더 컴파일을 기다립니다. `Library/`를 공유하거나 재설치·재초기화부터 하지 않습니다.
- **Android 빌드 실패:** 해당 Editor의 Android SDK·NDK·OpenJDK 설치와 첫 오류를 확인합니다. PC Play 성공은 Android 호환성 증명이 아닙니다.
- **로그에 오류 없이 프로세스가 SIGTERM으로 종료됨:** 메모리 부족 보호 기능도 확인합니다. 최초 검증 PC에서는 `earlyoom`이 Unity를 종료한 기록이 시스템 로그에 남았습니다. 사용하지 않는 앱을 정리하고 다시 검사합니다. 실패한 빌드가 남긴 컴파일러는 해당 빌드의 프로세스임을 확인한 경우에만 정리하며, 다른 Unity 작업이나 모든 `dotnet` 프로세스를 일괄 종료하지 않습니다.
- **여러 Unity 인스턴스 경고:** 이전 실행이나 충돌한 Editor가 프로젝트를 잡고 있는지 확인합니다. 같은 폴더를 계속 새로 열지 말고 기존 창과 프로세스 상태를 먼저 확인합니다. 최초 세션에서는 Editor에서 시작된 Hub와 보조 프로세스가 잠금 핸들을 상속해, Editor가 종료된 뒤에도 `Temp/UnityLockfile`을 붙잡고 있었습니다. Linux에서는 `fuser -v Temp/UnityLockfile` 또는 `lsof Temp/UnityLockfile`로 소유자를 확인할 수 있습니다. 실제 Editor가 없고 Hub만 소유하는 것을 확인한 뒤 Hub를 정상 재시작해 잠금을 해제했습니다. 저장하지 않은 작업을 보호하고 잠금 파일을 강제로 삭제하지 않습니다.
- **OS별 도구 차이:** Unity·Meta 도구의 지원 OS를 확인합니다. 최초 검증 PC는 Ubuntu 26.04이며 Unity 6.3 공식 Linux 지원 목록인 Ubuntu 22.04/24.04 밖입니다. 다른 팀원의 지원 OS에서도 검증해야 합니다.
- **이 노트북의 그래픽·오디오 초기화:** 최초 GUI 실행에서 FMOD 오디오 초기화 충돌을 관찰했습니다. 이 PC에서는 `unity open . --args '-force-glcore -noaudio -job-worker-count 2'` 옵션 조합으로 Editor와 Pipeline 연결 및 화면 캡처에 성공했습니다. 이는 로컬 실행 우회이며 공유 프로젝트의 오디오나 Quest 그래픽 설정을 바꾸지 않습니다. 오디오 출력은 이 검증에 포함되지 않으며, 다른 OS에 이 옵션을 일괄 적용하지 않습니다.
- **도구 버전 차이:** Unity CLI는 현재 베타이며 Pipeline도 프리릴리스입니다. 업데이트 알림만으로 팀의 패키지 고정을 바꾸지 않습니다. 연결 문제가 생겨도 Editor에서 수동 개발·실행하는 경로를 유지합니다.
- **Play 전환 직후 제어 연결 오류:** Pipeline 1.0.0-pre.1에서 도메인 재로드 중 요청이 겹치면 `No Pipeline instance found`, `Invalid response format`, HTTP 응답의 `ObjectDisposedException`을 관찰했습니다. 기존 Editor의 재연결과 실제 Play 상태가 안정된 뒤 명령을 다시 실행합니다. 오류 원문은 로컬 로그에 보존하고 도구 오류와 게임 오류를 구분하며, 같은 프로젝트의 Editor를 추가로 열거나 패키지 버전을 무작정 바꾸지 않습니다.

Editor 실행 로그에는 계정 식별자나 인증 토큰이 포함될 수 있습니다. 원문을 채팅·이슈·공유 문서에 그대로 붙이거나 Git에 추가하지 말고, 관련 오류와 검증 요약만 비밀정보를 제거해 공유합니다.

공식 참고: [Unity CLI](https://docs.unity.com/en-us/unity-cli/reference), [Unity Pipeline](https://docs.unity.com/en-us/unity-cli/unity-pipeline/unity-pipeline-package), [Meta의 실행·테스트 구분](https://developers.meta.com/vr/documentation/unity/unity-deploy-and-test/).
