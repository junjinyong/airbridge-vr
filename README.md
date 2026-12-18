# AirBridge VR

**한국어** · [English](README.en.md) ｜ [데모 실행 방법](#데모-실행-방법) · [Flight Challenge](#flight-challenge로-비행해-보기) · [조작법](#조작법) · [개발 방법](#개발-방법)

## 개요

AirBridge는 **119 드론 조종사를 위한 VR 훈련 시뮬레이터**입니다. 조종사는 출동 지령을 받는 순간부터 산간 마을 주민에게 응급 물자를 인계할 때까지 배송 전 과정을 연습합니다. 같은 조건에서 비행을 반복하며 경로와 제동 시점에 따라 배송 시간과 착륙 속도가 어떻게 달라지는지 비교할 수 있습니다.

서울대학교 2026년 2학기 **「VR/AR의 개론 및 실습」(001)** 수업에서 [5조](#공로)가 만든 기말 프로젝트입니다. 저희는 이 프로젝트를 통해 초보 조종사를 위한 훈련 과제와 피드백을 설계하고, 이를 Unity 기반 VR 앱으로 구현해 실제 헤드셋에서 검증하는 법을 배웠습니다.

**Meta Quest 3**에서는 전용 컨트롤러로, **PC**에서는 키보드와 마우스로 같은 임무를 플레이할 수 있습니다.

[짧은 데모 (2분 55초)](https://youtu.be/M8v242bW-lM) · [튜토리얼과 재시도를 포함한 전체 데모](https://youtu.be/PWIDThU6NdQ) · [기말 발표](https://youtu.be/XOGXkT_6Yiw)

<p>
  <img src="docs/images/solgae-supplies.jpg" width="32%" alt="운용센터에서 물품을 가리켜 용도를 확인하는 모습">
  <img src="docs/images/solgae-pass.jpg" width="32%" alt="산길에서 송전선을 피해 오른쪽으로 비행하는 모습">
  <img src="docs/images/solgae-delivery.jpg" width="32%" alt="첫 번째 마당에 착륙한 드론으로 다가오는 주민">
</p>

## 프로젝트 설명

### 주요 기능

- **물자 선택과 적재** — 조종사가 음성 지령과 물품별 용도를 대조해 짐을 고르도록 했습니다. 잘못 고르면 상황실에서 주민에게 필요한 것이 무엇인지 다시 알려주고 재선택할 기회를 줍니다.
- **조종 훈련과 적재 중량** — 튜토리얼과 본 임무에 같은 비행 모델을 적용했습니다. 빈 기체로 연습한 동작을 물자를 싣고 반복하면 가속과 상승이 얼마나 느려지는지 체감할 수 있습니다.
- **기상 변화와 장애물** — 비와 안개로 시야가 좁아지고 옆바람에 기체가 밀리는 상황을 구현했습니다. 날씨가 바뀌는 구간과 장애물의 위치를 고정해 같은 위험에 여러 방식으로 대응해 볼 수 있게 했습니다.
- **비행 결과와 피드백** — 배송에 성공하면 소요 시간과 두 번의 착륙 속도를 보여줍니다. 실패하면 원인과 다음 시도에서 취할 행동을 안내합니다.

### 기술 선택과 설계

PC와 Quest 3는 [비행 모델과 임무 진행 로직](docs/project/architecture.md)을 공유합니다. 두 기기에서 같은 조건으로 훈련할 수 있도록 조작 방식과 화면 배치만 각 기기에 맞췄습니다.

| 기술 | 선택한 이유 |
| --- | --- |
| Unity 6.3 LTS · C# · Universal Render Pipeline(URP) | 하나의 프로젝트에서 PC와 Quest용 앱을 빌드하고, 헤드셋의 성능에 맞춰 숲과 지형의 렌더링 비용을 조절합니다. |
| OpenXR · Unity Input System | 헤드셋과 양손 컨트롤러의 움직임을 추적하고, 컨트롤러와 키보드 입력을 같은 조종 명령으로 변환합니다. |
| Unity Rigidbody · PID 제어 | 목표 속도와 실제 속도의 차이에 따라 네 프로펠러의 추력을 조절해 기체의 질량과 관성이 가속과 제동에 반영되도록 했습니다. |

VR에서 특히 어려웠던 점은 **조종사가 고개를 돌려도 기체의 방향을 놓치지 않게 하는 것**이었습니다. 시야 중앙에 기수 표식을 고정하면 고개를 돌릴 때 드론도 함께 선회한 것처럼 보입니다. 그래서 [비행 화면](#비행-화면-읽기)의 표식이 드론의 앞쪽을 가리키도록 했습니다. 옆바람에 기체가 밀릴 때는 실제 이동 방향도 따로 표시합니다.

### 남은 과제

- **배터리 모델** — 현재는 비행 시간과 상승량으로 배터리 소모량을 추정합니다. 적재 중량에 따른 전력 소모와 배터리가 소진됐을 때의 기체 동작은 아직 구현하지 않았습니다.
- **응급처치 안내** — 현재 임무는 주민이 물자를 수령하면 끝납니다. [물품 사용법 안내](docs/project/requirements-review.md#남아-있는-일)를 추가하려면 먼저 전문가에게 내용을 검토받아야 합니다.

## 전체 시나리오

여러분은 119 드론 조종사로서 **한 번의 출동으로 두 집에 응급 물자를 전달해야 합니다.** 목적지는 강원도 산속의 가상 마을인 솔개마을입니다. 두 주민에게 필요한 물품을 싣고 악천후 속에서 산을 넘은 뒤, 무전으로 받은 단서를 바탕으로 두 집을 찾아 차례로 착륙합니다.

### 운용센터에서 출동 준비하기

첫 번째 주민에게 보낼 물품은 여러분이 직접 골라야 합니다. 119 상황실에서 걸려 온 전화를 받아 보니 주민이 비에 흠뻑 젖어 몸을 떨고 있다고 합니다. 선반에 놓인 물품의 용도를 살펴보고 무엇이 도움이 될지 판단하세요. 두 번째 집에 보낼 의약품은 상황실에서 지정해 줍니다. 두 물품을 모두 드론에 싣고 조종석으로 이동하세요.

### 산을 넘어 솔개마을로 가기

산길에서는 **바람에 밀리는 기체를 제어하며 골짜기의 장애물을 피해야 합니다.** 첫 능선을 넘으면 비와 안개로 시야가 좁아지고, 비가 잦아들 무렵에는 옆바람이 붑니다. 기수를 도로와 나란히 맞춰도 드론이 길에서 벗어날 수 있으니 지상의 도로를 기준으로 경로를 바로잡으세요.

새 떼 아래의 첫 번째 주황색 사각형을 통과해야 마을에서 배송을 시작할 수 있습니다. 그 너머의 송전선까지 내다보며 다시 상승할 시점을 정하세요. 두 번째 사각형은 송전탑 오른쪽으로 우회하는 경로를 보여줍니다.

### 두 집을 찾아 물자 전달하기

마을에서는 **무전으로 들은 설명과 눈앞의 풍경을 대조해 착륙할 마당을 찾으세요.** 빨간 안내선은 마을 입구에서 끝납니다. 비슷한 지붕이 여럿 보이니 주변 건물과 도로의 위치, 주민의 손짓까지 살펴야 합니다. 집을 구분하기 어렵다면 상황실에 추가 단서를 요청할 수 있습니다.

첫 번째 마당에서는 착륙 후 물품을 내려놓고 주민이 가져가는 것을 확인한 뒤 다시 이륙하세요. 두 번째 마당에서는 안전하게 착륙하면 주민이 직접 남은 물품을 가져가며 임무가 끝납니다.

## 데모 실행 방법

**PC에서는 Unity Editor로 바로 플레이할 수 있습니다.** Quest 3에서는 같은 씬을 Android 앱으로 빌드해 헤드셋에 설치합니다. 저장소에는 실행에 필요한 모델과 지형, 영어 음성과 자막이 들어 있습니다. 독립 실행 파일과 Android 설치 파일(APK)은 저장소에 포함하지 않았습니다.

### 요구 사항과 테스트 환경

- **공통 개발 환경**은 Unity Hub와 [Unity 6000.3.24f1 LTS](ProjectSettings/ProjectVersion.txt)입니다. 처음 열 때 [패키지](Packages/manifest.json)를 내려받을 인터넷 연결이 필요합니다.
- **PC**에서는 키보드와 마우스를 사용합니다. 팀은 Ubuntu에서 개발하고 Linux용 Editor와 x86-64 독립 실행 파일로 플레이했습니다. [Windows 빌드 절차](docs/project/development.md#windows-보관본)도 정리했지만 Windows에서의 실행은 확인하지 못했습니다.
- **Quest 3**에서는 Touch 컨트롤러 두 개를 사용합니다. 두 데모 영상 모두 헤드셋에서 단독 실행한 Android 앱(ARM64, IL2CPP, Vulkan, OpenXR)을 녹화했습니다. 직접 빌드하려면 Unity Hub에서 같은 Editor에 **Android Build Support**, **Android SDK & NDK Tools**, **OpenJDK**를 추가하세요. 처음 설치할 때는 개발자 모드와 데이터 전송용 USB 케이블이 필요합니다.

### 프로젝트 설치와 PC 실행

1. [저장소](https://github.com/junjinyong/airbridge-vr)를 복제하거나 **Code → Download ZIP**으로 내려받아 압축을 풉니다.

   ```bash
   git clone https://github.com/junjinyong/airbridge-vr.git
   cd airbridge-vr
   ```

2. Unity Hub에서 위 버전의 Editor를 설치하고 **Add project from disk**로 `Assets`, `Packages`, `ProjectSettings`가 함께 있는 폴더를 엽니다. 패키지 설치와 에셋 임포트가 끝날 때까지 기다리세요.
3. Unity 상단의 **AirBridge → Rescue Mission → Open Full Demo**를 선택합니다. 전체 임무가 담긴 [`RescueMission` 씬](Assets/_AirBridge/Scenes/RescueMission.unity)이 열립니다.
4. **Play**를 누르고 **Game** 창을 클릭합니다. **Solgae Village** 메뉴가 보이면 준비가 끝났습니다. 종료할 때는 **Play**를 다시 누르세요.

Linux에서 Editor 없이 실행하려면 Play를 끄고 **AirBridge → Rescue Mission → Build Flight Challenge Linux demo**를 선택합니다. 빌드가 끝나면 저장소 루트에서 [전체화면으로 실행](docs/project/development.md#pc-데모-실행)할 수 있습니다.

```bash
./Artifacts/Builds/RescueMission/FlightChallenge/Linux/AirBridge.x86_64 -screen-fullscreen 1
```

### Quest 3에 설치하고 실행하기

Quest 3는 **설치할 때만 PC에 연결**합니다. 앱이 설치돼 있다면 4번부터 진행하세요. 아래 명령은 첫 설치용입니다. 기존 버전과 앱 데이터를 삭제하고 다시 설치하려면 [교체 절차](docs/project/development.md#quest-검증-시점과-연결)를 확인하세요.

1. 프로젝트를 열고 Play가 꺼진 상태에서 **AirBridge → Rescue Mission → Build Quest APK**를 선택합니다. 이미 APK가 있으면 빌드를 건너뛰고 아래 명령에서 해당 파일의 경로를 사용하세요.
2. 개발자 모드를 켠 Quest 3를 USB로 연결하고 헤드셋 안에서 **USB 디버깅**을 허용합니다. Android SDK의 `platform-tools` 폴더를 PATH에 추가하면 저장소 루트에서 `adb`를 실행할 수 있습니다. 첫 명령에서 기기 상태가 `device`로 표시되면 두 번째 명령으로 설치합니다.

   ```bash
   adb devices -l
   adb -d install Artifacts/Builds/RescueMission/Android/AirBridgeRescueMission.apk
   ```

3. `Success`가 뜨면 USB 케이블을 분리합니다.
4. 헤드셋의 **라이브러리 → 알 수 없는 출처 → AirBridge Workflow Demo**에서 시작합니다. 관람용 모니터가 필요하다면 [화면 공유와 녹화 방법](docs/project/development.md#quest-시연-화면과-녹화)을 참고하세요.

### 첫 플레이

처음이라면 **Start Mission**을 선택하세요. PC에서는 왼쪽 클릭으로, Quest에서는 오른손 컨트롤러로 가리킨 뒤 트리거를 당겨 선택합니다. 조종석에 앉으면 물자를 실은 채 시간 제한 없이 연습합니다. 조작에 익숙하다면 연습 이륙 전에 PC의 `Space` 또는 Quest의 오른쪽 그립을 1.5초 동안 눌러 건너뛸 수 있습니다.

**배송 제한 시간은 4분입니다.** 연습을 마치고 본 비행을 위해 이륙할 때부터 두 번째 마당에 안정적으로 착륙할 때까지 시간을 잽니다. 첫 번째 주민이 물품을 받아 가는 시간도 포함됩니다.

### Flight Challenge로 비행해 보기

**Flight Challenge**에서는 빈 드론으로 조종을 익힌 뒤 산길을 날아 마을 과녁에 착륙합니다. 수업 제출 후 추가한 게임이라 위 영상과 제출 APK에는 없습니다. 현재 소스로 빌드하고 시작 메뉴에서 **Flight Challenge**를 선택하세요.

1. **Tutorial**에서 기본 조작을 익힙니다. 이륙 전에 `Space` 또는 오른쪽 그립을 1.5초 누르면 건너뜁니다.
2. **Free Flight**에서는 시간 제한 없이 날아 보세요. 주황색 게이트는 어느 쪽에서든 통과할 수 있고, 동전으로 정밀 조종을 연습할 수 있습니다. 연습 기록은 점수에 포함되지 않습니다. 출발 패드에 다시 착륙하거나 `Enter` 또는 왼쪽 `X`를 1.5초 누르면 다음 단계로 넘어갑니다.
3. **Score Challenge**는 1인칭으로 시작합니다. `E`를 누르거나 오른쪽 스틱을 위로 밀고 있으면 카운트다운 후 이륙합니다. 동전 100개 중 모은 개수, 비행 시간, 과녁 중심까지의 착륙 오차로 최대 1,000점을 받습니다. 추락하면 조작을 놓으세요. 50점이 감점되고 직전 체크포인트에서 이어갑니다.

바로 점수에 도전하려면 Tutorial을 건너뛴 뒤 **버튼을 놓았다가** 자유비행 첫 이륙 전에 다시 1.5초 누르세요. 이륙 후에는 `Space`와 오른쪽 그립으로 제동합니다.

시작 메뉴의 **Leaderboard**에는 기기별 상위 5개 기록과 총 완주 횟수가 표시됩니다. 동점은 공동 순위로 표시하되, 마지막 자리는 먼저 세운 기록에 돌아갑니다. [점수와 기록 관리](docs/project/development.md#flight-challenge)

- **이름 등록** 창이 뜨면 영문과 숫자로 최대 8자를 입력하고 PC에서는 `Enter`, Quest에서는 가상 키보드의 **Save**로 저장하세요. 건너뛰면 `PILOT`으로 남습니다.
- **결과 화면**에서 재도전, 자유비행, 메인 메뉴 중 하나를 고르세요. PC에서는 클릭하거나 `A`·`D`로 이동한 뒤 `Enter`를 누릅니다. Quest에서는 오른손으로 가리키고 트리거를 누르거나 왼쪽 스틱으로 이동한 뒤 왼쪽 `X`를 누릅니다.

## 조작법

### 운용센터에서 걷고 물건 집기

PC에서는 `WASD`로 걷고 마우스로 둘러봅니다. 가까이 다가가 화면 중앙의 십자선을 물체에 맞추고 왼쪽 버튼을 누르세요. Quest에서는 왼쪽 스틱으로 걷고 오른쪽 스틱으로 몸을 돌립니다. 오른손 컨트롤러로 물체를 가리키고 검지로 트리거를 당겨 선택합니다.

주황색 테두리는 지금 선택할 수 있는 물체를, 녹색 테두리는 그중 내가 가리킨 물체를 뜻합니다. 물품을 선택한 다음 드론을 선택하면 짐이 실립니다. 물품을 고르다가 지령을 다시 듣고 싶을 때는 수화기를 집으세요. 두 물품을 모두 실은 뒤 조종석을 선택하고 `Enter` 또는 왼쪽 컨트롤러의 `X`를 눌러 연습을 시작합니다.

연습 중 **LISTEN**이 뜨면 교관의 설명이 끝날 때까지 비행 조작이 잠깁니다. **RELEASE**가 뜨면 누르던 키나 스틱을 놓으세요.

### 기체를 이동하고 방향 바꾸기

드론은 기수가 향한 쪽을 기준으로 움직입니다. 창고를 계속 정면에 두고 오른쪽 마당으로 옮겨 가려면 기수를 돌리지 않고 옆으로 이동하면 됩니다.

- **수평으로 이동할 때** PC에서는 `W`로 전진하고 `S`로 후진합니다. `A`와 `D`로 각각 왼쪽과 오른쪽으로 움직입니다. Quest에서는 왼쪽 스틱을 원하는 방향으로 밉니다.
- **선회**할 때는 PC의 `←` 또는 `→`를 누르거나 Quest의 오른쪽 스틱을 좌우로 움직입니다. 기수를 돌리면 이후에 전진할 방향도 바뀝니다.
- **이륙과 고도 조절**에는 PC의 `E`(상승)와 `Q`(하강)를 씁니다. Quest에서는 오른쪽 스틱을 위로 밀면 올라가고 아래로 당기면 내려갑니다.

### 주변을 둘러보고 무전 듣기

Quest에서는 고개를 돌려도 기체가 따라 돌지 않습니다. PC에서는 마우스 오른쪽 버튼을 누른 채 둘러보고 `V`로 시선을 정면에 맞춥니다. `C` 또는 오른쪽 컨트롤러의 `B`로 1인칭과 3인칭을 전환합니다.

PC의 `↑`와 `↓`는 1인칭에서 시선을 위아래로 움직이고, 3인칭에서는 드론을 중심으로 카메라 높이를 바꿉니다. Quest의 3인칭 시점에서는 왼쪽 트리거를 누른 채 오른쪽 스틱을 위아래로 움직이면 카메라 높이가 바뀝니다.

본 비행 중 `T`를 누르거나 오른쪽 트리거를 짧게 당기면 지령을 다시 듣습니다. 집을 찾기 어렵다면 `G`를 누르거나 오른쪽 트리거를 0.7초 이상 당겨 추가 단서를 요청하세요.

### 비행 화면 읽기

[짧은 데모의 1분 47초](https://youtu.be/M8v242bW-lM?t=107), 송전선을 오른쪽으로 돌아 마을로 진입하는 장면입니다. 큰 주황색 사각형이 우회할 길을 안내합니다. 화면에 겹쳐 보이는 비행 계기(HUD)에서 **기수와 실제 이동 방향이 얼마나 다른지** 확인해 보세요.

![Quest 3에서 녹화한 비행 화면. 방위 018도 오른쪽에 하늘색 마름모가 있고 왼쪽에 속도와 지상고, 오른쪽에 마을 지도가 보인다.](docs/images/solgae-hud.jpg)

- **상단**의 `HDG 018°`는 기수가 북쪽에서 동쪽으로 18° 돌아가 있다는 뜻입니다. 하늘색 마름모가 30°와 45° 사이에 있으니 실제로는 기수보다 오른쪽으로 이동 중입니다. `3:12`는 남은 시간입니다.
- **중앙**의 굵은 녹색 선이 수평입니다. 기수 방향과 기체의 기울기를 보여주는 흰 날개 표식이 화면을 벗어나면 화살표가 나타납니다. 이 장면에서는 화살표를 따라 왼쪽 아래로 시선을 옮기면 기수를 다시 찾을 수 있습니다.
- **왼쪽**에는 다음 목표와 배송 건수가 보입니다. 아래의 `SPEED`는 수평 속도(8.3 m/s), `HEIGHT`는 바로 아래 지면에서 잰 높이(18.2 m)입니다. 착륙할 때는 속도 자리에 `VERTICAL`이 뜹니다. 음수이면 하강 중입니다.
- **오른쪽** 지도는 북쪽이 위입니다. 흰 삼각형은 드론, 녹색 원은 마을 수색 범위입니다. `LINK WEAK 1s`는 신호가 약해 지도에 1초 전 위치가 표시된다는 뜻입니다.

아래쪽 조종기는 현재 입력을 보여줍니다. 왼쪽 아래의 작은 버튼 그림은 기본적으로 연습 중에만 보입니다. 영상처럼 Quest에서 본 비행 중에도 보려면 **Settings → Input overlay → Auto**를 선택하세요. 설정에서 선회 감도, 자막 크기, 이륙할 때의 카메라 시점도 바꿀 수 있습니다.

### 제동하고 착륙하기

드론은 조작을 멈춰도 관성으로 조금 더 나아갑니다. 마당에 접근할 때는 **먼저 멈춘 뒤 천천히 내려갑니다.**

1. 붉은 착륙 원 위에서 멈출 수 있도록 미리 `Space` 또는 오른쪽 그립을 길게 눌러 제동합니다. 연습에서 출발장으로 돌아올 때는 점선 원이 예상 정지 위치를 보여줍니다. 제동을 시작하면 원이 지면에 고정됩니다.
2. **제동을 풀고** 하강합니다. 지면에 가까워지면 PC에서는 왼쪽 `Shift`를 누른 채 `Q`로 내려갑니다. Quest에서는 왼쪽 그립을 쥐고 오른쪽 스틱을 아래로 당깁니다. 오른쪽 그립을 계속 쥐고 있으면 하강할 수 없습니다.
3. 첫 마당에서 착륙이 확인되면 `Enter` 또는 왼쪽 `X`로 물품을 내립니다. 주민이 가져가면 `E`를 누르거나 오른쪽 스틱을 위로 밀어 다시 이륙합니다. 두 번째 마당에서는 착륙이 확인되면 주민이 직접 물품을 가져갑니다.

비행에 실패하면 화면에서 원인과 다음 시도에 대한 안내를 확인하세요. `R` 또는 오른쪽 `A`를 짧게 눌렀다 떼면 물자를 실은 채 본 비행부터 다시 시작합니다. 1.2초 동안 누르면 첫 메뉴로 돌아갑니다. [전체 조작법과 설정](docs/project/development.md#구조-임무-데모)

## 개발 방법

기말 프로젝트를 끝으로 정기 개발은 마쳤습니다. 이후 버그를 고치거나 기능을 추가할 팀원을 위해 저희가 코딩 에이전트와 협업한 방법을 남깁니다.

### 팀원과 에이전트의 작업 순서

1. 최신 `main`에서 작업 브랜치를 만들고 [시나리오](docs/project/scenarios/mountain-dispatch.md)와 [검증 기록](docs/project/status.md)을 확인합니다. 전체 임무는 `RescueMission`, 비행만 따로 시험할 때는 `Part2Flight`, 인제에서 지령과 배송 조건을 조합할 때는 `RescuePractice`를 엽니다.
2. Unity에서 직접 작업하거나 Codex CLI에 **어느 씬에서 어떤 조작을 했을 때 무엇이 달라져야 하는지** 설명합니다. 예를 들어 “연습에서 착륙장으로 돌아올 때 제동을 시작하면 점선 원이 지면에 고정되는지 확인해 줘”처럼 요청합니다.
3. 에이전트는 [AGENTS.md](AGENTS.md)를 읽고 [공식 Unity 플러그인과 Unity CLI, Pipeline](docs/project/development.md#codex-cli와-unity-cli의-역할)으로 열린 Editor에서 재현과 검증을 진행합니다. 사람이 플레이 중이면 조작을 넘겨받은 뒤 씬을 바꾸거나 코드를 수정합니다. 팀원은 같은 절차로 다시 플레이하고 실제 착용감이나 가독성을 판단합니다.

### 풀 리퀘스트 전 체크리스트

- [ ] 관련 [자동 테스트](docs/project/development.md#솔개마을-pr-검증)를 실행하고 PC에서 변경 전후를 같은 순서로 확인했습니다.
- [ ] 주요 기능이나 머리 추적, 컨트롤러, 화면 배치가 바뀌었다면 Quest 3에서 확인했습니다. 확인하지 못한 항목은 따로 적었습니다.
- [ ] 코드와 씬, 필요한 에셋과 `.meta` 파일을 함께 포함했습니다. SDK, 계정 정보, 캐시, `Artifacts/`의 빌드와 로그는 제외했습니다.
- [ ] 동작이 달라졌다면 [요구사항 점검표](docs/project/requirements-review.md)와 한국어·영어 README에 같은 내용을 반영했습니다.

[풀 리퀘스트](docs/project/development.md#github-협업)에는 변경 이유, 재현 순서, 확인한 씬과 기기를 적습니다. 병합 후에는 공유하지 않은 작업이 없는지 확인하고 로컬과 원격의 작업 브랜치를 정리합니다.

### 외부 기여와 행동 강령

버그를 발견했다면 [이슈](https://github.com/junjinyong/airbridge-vr/issues)에 실행 환경, 재현 순서, 기대한 동작과 실제 결과를 남겨 주세요. 직접 수정하려면 저장소를 포크하고 변경한 브랜치에서 `main`으로 풀 리퀘스트를 보내 주세요. 여러 씬이나 공용 설정을 바꾸는 제안은 먼저 이슈에서 범위를 논의하면 좋습니다.

기여자의 경험과 배경을 존중하고, 리뷰에서는 코드와 재현 결과를 근거로 의견을 나눕니다. 모욕이나 차별적 표현을 삼가고, 로그와 영상에서 계정 정보와 기기 식별자를 지운 뒤 공유해 주세요.

## 공로

서울대학교 공과대학 5조

[수행계획서](docs/project/proposal.pdf) · [최종 결과보고서](docs/project/report.pdf) · [기말 발표자료](docs/project/slides.pdf) · [제출 기록과 평가 기준](docs/project/evaluation.md)

| 이름 | 학번 | 소속 |
| --- | --- | --- |
| 고현수 (팀장) | 2021-16746 | 기계공학부 |
| 전진용 | 2021-11566 | 컴퓨터공학부 |
| 김기웅 | 2022-18165 | 컴퓨터공학부 |
| 이윤서 | 2024-13731 | 항공우주공학과 |

## 라이선스

AirBridge에 사용한 외부 코드와 자료에는 아래 조건이 적용됩니다. 팀이 직접 작성한 코드와 콘텐츠에는 별도의 오픈소스 라이선스를 부여하지 않습니다.

| 사용한 자료 | 출처와 이용 조건 |
| --- | --- |
| Unity 엔진과 패키지 | 엔진은 [Unity Editor 및 Runtime 약관](https://unity.com/legal/editor-terms-of-service/software)을 따릅니다. URP와 Input System에는 [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license)가 적용됩니다. OpenXR 플러그인은 소스에 같은 라이선스를, 그 외 부분에 [Unity Package Distribution License](https://unity.com/legal/licenses/unity-package-distribution-license)를 명시합니다. 개발 도구인 Pipeline에는 [Unity 이용 약관](https://unity.com/legal/terms-of-service)이 적용됩니다. |
| 비행 제어와 Quest 컨트롤러 | [mihasm의 Unity Drone Control](Assets/_AirBridge/Drone/ThirdParty/UnityDroneControl/NOTICE.md)과 [WebXR 컨트롤러 모델·아이콘](Assets/StreamingAssets/AirBridgeLicenses/RuralFlight.txt)을 수정했습니다. [MIT](https://opensource.org/license/mit) 조건에 따라 해당 코드를 복사하거나 자료를 배포할 때 저작권 및 이용 허락 고지를 유지하세요. |
| 나무, 지표 텍스처와 소 모델 일부 | [Wildfire Games](https://www.wildfiregames.com/)의 0 A.D. 자료와 [이를 가공한 에셋](Assets/StreamingAssets/AirBridgeLicenses/RuralFlight.txt)은 [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/)입니다. 배포할 때는 원작자와 변경 사항을 밝히고 가공한 에셋에도 같은 조건을 적용합니다. |
| 드론, 인물, 건물, 의료 물품과 배경 | Innerscene, Grab3D, Kenney, Quaternius의 [모델](Assets/_AirBridge/Environment/AssetPreview/ThirdParty/NOTICE.md)과 Poly Haven의 배경·텍스처, Mint의 [솔개마을 소 모델](Assets/StreamingAssets/AirBridgeLicenses/MountainDispatch.txt)은 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)입니다. |
| 지형과 지도 | 솔개마을 지형에는 [Copernicus WorldDEM-30](data/NOTICE.md#copernicus-worlddem-30) 고도 데이터를 가공해 사용했습니다. 인제 연습 맵의 도로와 건물은 [ODbL 1.0](data/NOTICE.md#openstreetmap)이 적용되는 OpenStreetMap 데이터(© OpenStreetMap contributors)를 바탕으로 만들었습니다. |
| 음성 합성 | 솔개마을 지령과 튜토리얼은 [Kokoro-82M](https://huggingface.co/hexgrad/Kokoro-82M)(모델 라이선스 Apache 2.0), [인제 연습](docs/project/scenarios/README.md)은 [Flite](https://github.com/festvox/flite/blob/master/COPYING)의 `slt` 음성으로 제작했습니다. 앱에는 합성한 음성 파일을 넣었습니다. |

[Unity 패키지별 버전](Packages/packages-lock.json)과 각 패키지의 `LICENSE.md`, 별도로 제공되는 `Third Party Notices.md`를 확인하세요. 예를 들어 OpenXR 패키지는 Khronos SDK(Apache 2.0)와 Oculus OpenXR Mobile SDK(Oculus SDK License Agreement)의 조건을 따로 안내합니다.

앱을 재배포할 때는 [빌드에 포함된 고지](Assets/StreamingAssets/AirBridgeLicenses/)와 함께 [지형 데이터의 출처 및 면책 문구](data/NOTICE.md)를 제공하세요. 수업에 제출한 APK에는 Copernicus 출처만 들어 있어 면책 문구는 별도로 첨부해야 합니다.

### 이용 시 유의 사항 및 면책

AirBridge는 대학 수업을 위해 만든 교육용 시뮬레이터입니다. 교육 목적이라고 해서 외부 자료의 이용 조건이 일괄 면제되는 것은 아닙니다.

이 문서의 라이선스 정보는 참고용이며, 제작팀은 그 정확성과 완전성을 보장하지 않습니다. 프로젝트나 개별 자료를 사용·수정·재배포하기 전에 상업적 이용 여부와 배포 방식에 따라 어떤 조건이 적용되는지 원문에서 직접 확인하고 필요한 허락을 받으세요.

AirBridge는 있는 그대로 제공됩니다. 관련 법령이 허용하는 범위에서 이용에 따른 위험은 이용자가 부담합니다.
