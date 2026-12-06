# AirBridge

가상의 솔개마을에 응급 물자가 필요하다는 신고가 119에 접수됩니다. 여러분은 **119 드론 오퍼레이터**가 되어 상황실 지령을 듣고, 지정된 키트를 드론에 실어 산 너머 마을에 배송합니다.

AirBridge는 드론 조작과 함께 **지령을 이해하고, 비행 중 위험에 대응하고, 현장 단서로 착륙지를 판단하는 과정**을 연습하도록 만든 VR 교육 프로토타입입니다. Quest 3에서는 고개를 돌려 주변을 살피면서 손으로 물체를 가리켜 선택할 수 있습니다. 노트북에서도 같은 배송 임무를 체험할 수 있습니다.

서울대학교 *VR/AR의 개론 및 실습 (001)* · 2026년 2학기 팀 프로젝트

## 한 판의 흐름

1. **지령을 듣고 출격을 준비합니다.** 남색 119 / AIR OPERATIONS 현수막을 마주 보고 시작합니다. 시작 버튼을 누르면 브리핑이 재생됩니다. 전화가 울리면 `DISPATCH` 책상의 수화기를 들어 두 배송지의 단서를 확인합니다. `119 MEDICAL SUPPLIES` 선반에서 담요와 밀봉 의약품 키트를 골라 싣고, `PILOT CONSOLE`에서 기체 영상을 확인한 뒤 시동합니다.
2. **산길을 비행하고 첫 배송을 마칩니다.** 횡풍에 대응하고 새떼와 송전선을 피합니다. 안내선이 마을에서 사라지면 붉은 지붕 농기구 창고 바로 남동쪽 공터를 찾아 착륙합니다. 주민이 담요 키트를 들고 창고 쪽으로 몇 걸음 걸으면 다시 이륙할 수 있습니다.
3. **두 번째 집을 찾고 수령을 확인합니다.** 빨간 지붕 후보들 사이에서 윗길과 주민의 손짓을 찾습니다. 안전하게 내린 뒤 주민이 의약품을 가지고 집에 들어가면 완료됩니다. 헷갈리면 비행 중 119에 단서를 요청할 수 있습니다.

훈련 목표와 시연에서 보여줄 행동은 시나리오에 정리되어 있습니다. [솔개마을 시나리오](docs/project/scenarios/mountain-dispatch.md) · [수업 과제 안내](docs/course/project.pdf)

## 데모 실행과 조작

- **Quest 3** — 설치된 **AirBridge Workflow Demo**를 라이브러리의 **알 수 없는 출처**에서 엽니다. **Emergency Drone Center**에서 왼쪽 **X**로 시작합니다. [APK 빌드·설치](docs/project/development.md#quest-검증-시점과-연결) · [화면 공유와 녹화](docs/project/development.md#quest-시연-화면과-녹화)
- **노트북** — 저장소를 내려받고 Unity Hub에서 **6000.3.24f1 LTS**를 설치합니다. **Add project from disk**로 저장소 루트를 엽니다. 임포트가 끝나면 **AirBridge → Rescue Mission → Open Full Demo**를 선택하고 **Play**를 누릅니다. **Game** 화면을 클릭하고 **Enter**로 시작합니다. [개발 환경 설정](docs/project/development.md#프로젝트를-처음-받았을-때)

조작이 기억나지 않으면 Quest에서 왼쪽 **Y**, 노트북에서 **H**를 누르고 있으면 도움말이 나옵니다. [PC·Quest 전체 조작과 착륙 기준](docs/project/development.md#구조-임무-데모)

## 함께 개발할 때

**현재 범위** — 기본 시연 `RescueMission`은 지령부터 두 배송과 주민 수령까지 한 판으로 이어집니다. `RescuePractice`에서는 인제 배경의 신고·비행·인계를 조합해 연습하고, `Part2Flight`에서는 비행만 따로 시험합니다. [다른 씬과 실행 방법](docs/project/development.md) · [구현과 버전별 검증](docs/project/status.md)

**후속 과제** — 전시 데모에서는 두 언덕의 지형과 장애물 배치·경고 조정이 남았습니다. 자유로운 물품 조합, 무게에 따른 비행 변화, 배터리 고갈 시 대응과 검토된 응급처치 안내는 프로젝트 계획에 포함됩니다. [최근 데모 피드백](docs/project/requirements-review.md#최근-pc-데모-피드백-5개) · [최종 시연 검증 계획](docs/project/status.md#next-work)

1. 최신 `main`에서 짧은 작업 브랜치를 만들고 저장된 씬에서 시작합니다. 팀원은 Unity Editor에서 직접 작업하거나, Codex에 자연어로 요청해 공식 Unity CLI와 Pipeline으로 같은 Editor를 조작할 수 있습니다. 누군가 플레이 중이면 편집·재실행 전에 조작 순서를 맞춥니다.
2. 노트북에서 변경을 확인하고, 큰 변경이나 최종 시연 전에는 Quest에서도 확인합니다. 코드·씬·필수 에셋과 `.meta`를 함께 공유합니다. SDK·계정과 `Artifacts/`의 APK·영상·로그는 각자 관리합니다.
3. PR에 확인한 씬과 결과를 적고, Quest에서 확인했다면 사용한 APK 버전도 적습니다. 병합을 확인한 뒤 완료된 브랜치를 정리합니다. [개발 흐름과 Git 공유 기준](docs/project/development.md#github-협업)

기능을 고칠 파일을 찾을 때는 구조 문서, 시나리오를 바꿀 때는 시나리오 모음, 에이전트와 작업할 때는 팀 지침부터 확인하세요. [씬과 코드 구조](docs/project/architecture.md) · [시나리오 모음](docs/project/scenarios/README.md) · [에이전트 지침](AGENTS.md)
