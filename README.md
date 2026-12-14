# AirBridge

가상의 솔개마을에 응급 물자가 필요하다는 신고가 119에 접수됩니다. 여러분은 **119 드론 오퍼레이터**가 되어 상황실 지령을 듣고, 상황에 맞는 키트를 드론에 실어 산 너머 마을에 배송합니다.

AirBridge는 드론 조작과 함께 **지령을 이해하고, 비행 중 위험에 대응하고, 현장 단서로 착륙지를 판단하는 과정**을 연습하도록 만든 VR 교육 프로토타입입니다. Quest 3에서는 고개를 돌려 주변을 살피면서 손으로 물체를 가리켜 선택할 수 있습니다. 노트북에서도 같은 배송 임무를 체험할 수 있습니다.

서울대학교 *VR/AR의 개론 및 실습 (001)* · 2026년 2학기 팀 프로젝트

## 한 판의 흐름

운용센터의 **Solgae Village** 패널에서 **Start Mission**을 선택하면 브리핑이 시작됩니다. 처음이라면 **Tutorial**부터 해 보세요. 빈 기체로 이륙하고 주황색 게이트를 통과한 뒤 출발장에 착륙하면 메뉴로 돌아옵니다.

**Settings**에서 선회 감도, 비행 시작 시의 1·3인칭 시점, 자막 크기를 고릅니다. 키보드나 Touch 조작은 두 교육 과정에서 자동으로 표시됩니다. 본 임무도 조작이 보이게 녹화하려면 **Input overlay → Always**를 선택하세요.

1. **지령을 듣고 두 키트를 싣습니다.** 전화기 옆 상태등이 켜지면 수화기를 듭니다. 첫 주민에게 무엇이 필요한지 듣고 선반의 용도 카드를 읽어 고릅니다. 물품을 선택한 뒤 기체를 선택해야 실립니다. 두 번째 키트까지 싣고 조종석에 앉습니다.
2. **산길을 비행하고 첫 배송을 마칩니다.** 조종석 모니터에서 **Pre-flight Check**을 마치거나 지상에서 건너뜁니다. 전체화면에서 직접 이륙하면 **240초**가 시작됩니다. 빨간 선을 따라 횡풍을 보정하고 새떼 아래의 첫 표식을 통과합니다. 두 번째 표식은 송전 시설 오른쪽 우회로를 알려줍니다. 마을에서 안내선이 사라지면 붉은 지붕 농기구 창고 남동쪽 공터에 착륙합니다. 담요를 내린 뒤 주민이 가져가면 다시 이륙합니다.
3. **두 번째 집을 찾고 수령을 확인합니다.** 윗길의 빨간 지붕과 주민의 손짓을 찾습니다. 헷갈리면 비행 중 119에 단서를 요청하세요. 안정적으로 착륙하면 시간이 멈추고, 주민이 의약품을 가져가면 배송 결과와 두 번의 접지 속도를 확인할 수 있습니다.

훈련 목표와 시연에서 보여줄 행동은 시나리오에 정리되어 있습니다. [솔개마을 시나리오](docs/project/scenarios/mountain-dispatch.md) · [수업 과제 안내](docs/course/project.pdf)

## 데모 실행과 조작

- **Quest 3** — 솔개마을 APK 설치가 확인되면 USB 케이블을 뺍니다. 헤드셋 라이브러리의 **알 수 없는 출처 → AirBridge Workflow Demo**를 열고 **Solgae Village** 패널을 오른손으로 가리킨 뒤 트리거로 선택합니다. 왼쪽 **X**로 임무를 바로 시작할 수 있습니다. [APK 빌드](docs/project/development.md#자동-테스트와-빌드) · [Quest 설치](docs/project/development.md#quest-검증-시점과-연결) · [화면 공유와 녹화](docs/project/development.md#quest-시연-화면과-녹화)
- **노트북** — 저장소를 내려받고 Unity Hub에서 **6000.3.24f1 LTS**를 설치합니다. **Add project from disk**로 저장소 루트를 엽니다. 임포트가 끝나면 **AirBridge → Rescue Mission → Open Full Demo**를 선택하고 **Play**를 누릅니다. **Game** 화면에서 우클릭을 누른 채 주변을 둘러볼 수 있습니다. 왼쪽 클릭으로 메뉴를 선택하거나 **Enter**로 임무를 바로 시작합니다. [개발 환경 설정](docs/project/development.md#프로젝트를-처음-받았을-때)

빌드한 실행 파일은 각자 PC의 `Artifacts/Builds/`에 있습니다. 저장소에는 소스와 실행에 필요한 에셋을 공유합니다. [PC 빌드와 전체화면 실행](docs/project/development.md#pc-데모-실행) · [PC·Quest 전체 조작과 착륙 기준](docs/project/development.md#구조-임무-데모)

## 함께 개발할 때

**개발용 씬** — `RescuePractice`에서는 인제 배경의 신고·비행·인계를 조합해 연습하고, `Part2Flight`에서는 비행만 따로 시험합니다. [다른 씬과 실행 방법](docs/project/development.md#씬과-조작) · [디렉터리와 코드 역할](docs/project/architecture.md#runtime-files)

**현재 진행 상황** — [세 단계 개발 계획](docs/project/requirements-review.md#솔개마을-후속-작업) 중 1단계 조작·화면과 2단계 조종 교육을 구현했습니다. 다음은 산지 숲 개선과 PC·Quest 통합 검증입니다.

**검증 범위** — 팀원이 최신 Linux 전체화면 데모를 플레이했습니다. Unity에서 키보드와 가상 Touch로 두 교육 과정을 검사했고 Quest용 APK도 빌드했습니다. 최신 버전의 Quest 3 착용 검증은 남아 있습니다. [버전별 검증 결과](docs/project/status.md#validation)

1. 최신 `main`에서 짧은 작업 브랜치를 만들고 저장된 씬에서 시작합니다. 팀원은 Unity Editor에서 직접 작업하거나, Codex에 자연어로 요청해 공식 Unity CLI와 Pipeline으로 같은 Editor를 조작할 수 있습니다. 누군가 플레이 중이면 편집·재실행 전에 조작 순서를 맞춥니다.
2. 노트북에서 변경을 확인하고, 큰 변경이나 최종 시연 전에는 Quest에서도 확인합니다. 코드·씬·필수 에셋과 `.meta`를 함께 공유합니다. SDK·계정과 `Artifacts/`의 APK·영상·로그는 각자 관리합니다.
3. PR에 확인한 씬과 결과를 적고, Quest에서 확인했다면 사용한 APK 버전도 적습니다. 병합을 확인한 뒤 완료된 브랜치를 정리합니다. [개발 흐름과 Git 공유 기준](docs/project/development.md#github-협업)

기능을 고칠 파일을 찾을 때는 구조 문서, 시나리오를 바꿀 때는 시나리오 모음, 에이전트와 작업할 때는 팀 지침부터 확인하세요. [씬과 코드 구조](docs/project/architecture.md) · [시나리오 모음](docs/project/scenarios/README.md) · [에이전트 지침](AGENTS.md)
