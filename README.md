# AirBridge

가상의 솔개마을에 응급 물자가 필요하다는 신고가 119에 접수됩니다. 여러분은 **119 드론 오퍼레이터**가 되어 상황실 지령을 듣고, 지정된 키트를 드론에 실어 산 너머 마을에 배송합니다.

AirBridge는 드론 조작과 함께 **지령을 이해하고, 비행 중 위험에 대응하고, 현장 단서로 착륙지를 판단하는 과정**을 연습하도록 만든 VR 교육 프로토타입입니다. Quest 3에서는 고개를 돌려 주변을 살피면서 손으로 물체를 가리켜 선택할 수 있습니다. 노트북에서도 같은 배송 임무를 체험할 수 있습니다.

서울대학교 *VR/AR의 개론 및 실습 (001)* · 2026년 2학기 팀 프로젝트

## 한 판의 흐름

1. **지령을 듣고 출격을 준비합니다.** 남색 119 / AIR OPERATIONS 현수막을 마주 보고 시작합니다. 시작 버튼을 누르면 브리핑이 재생됩니다. 전화가 울리면 `DISPATCH` 책상의 수화기를 들어 두 배송지의 단서를 확인합니다. `119 MEDICAL SUPPLIES` 선반에서 담요와 밀봉 의약품 키트를 골라 싣고, `PILOT CONSOLE`에서 기체 영상을 확인한 뒤 시동합니다.
2. **산길을 비행하고 첫 배송을 마칩니다.** 도로 위의 빨간 선을 따라 능선을 넘고, 횡풍을 보정하면서 새떼 아래의 호박색 표식을 통과합니다. 넓은 두 번째 표식을 따라 송전 시설 오른쪽으로 돌아갑니다. 마을에 들어가면 붉은 지붕 농기구 창고 남동쪽 공터에 착륙합니다. 주민이 담요 키트를 받아 창고 쪽으로 걸으면 다시 이륙할 수 있습니다.
3. **두 번째 집을 찾고 수령을 확인합니다.** 빨간 지붕 후보들 사이에서 윗길과 주민의 손짓을 찾습니다. 안전하게 내린 뒤 주민이 의약품을 가지고 집에 들어가면 완료됩니다. 헷갈리면 비행 중 119에 단서를 요청할 수 있습니다.

훈련 목표와 시연에서 보여줄 행동은 시나리오에 정리되어 있습니다. [솔개마을 시나리오](docs/project/scenarios/mountain-dispatch.md) · [수업 과제 안내](docs/course/project.pdf)

## 데모 실행과 조작

- **Quest 3** — 솔개마을 APK 설치가 확인되면 USB 케이블을 뺍니다. 헤드셋 라이브러리의 **알 수 없는 출처 → AirBridge Workflow Demo**를 열고 **Emergency Drone Center**에서 왼쪽 **X**로 시작합니다. [APK 빌드](docs/project/development.md#자동-테스트와-빌드) · [Quest 설치](docs/project/development.md#quest-검증-시점과-연결) · [화면 공유와 녹화](docs/project/development.md#quest-시연-화면과-녹화)
- **노트북** — 저장소를 내려받고 Unity Hub에서 **6000.3.24f1 LTS**를 설치합니다. **Add project from disk**로 저장소 루트를 엽니다. 임포트가 끝나면 **AirBridge → Rescue Mission → Open Full Demo**를 선택하고 **Play**를 누릅니다. **Game** 화면을 클릭하고 **Enter**로 시작합니다. [개발 환경 설정](docs/project/development.md#프로젝트를-처음-받았을-때)

조작키와 착륙 기준은 개발 가이드에서 확인할 수 있습니다. [PC·Quest 전체 조작과 착륙 기준](docs/project/development.md#구조-임무-데모)

## 함께 개발할 때

**개발용 씬** — `RescuePractice`에서는 인제 배경의 신고·비행·인계를 조합해 연습하고, `Part2Flight`에서는 비행만 따로 시험합니다. [다른 씬과 실행 방법](docs/project/development.md#씬과-조작) · [디렉터리와 코드 역할](docs/project/architecture.md#runtime-files)

**검증 상태** — PC 자동 테스트로 솔개마을 두 건 배송을 완주했고, 팀원이 Quest 3에서 임무를 플레이했습니다. 최종 시연 APK에서는 경고 가독성, 추락 뒤 양손 컨트롤러 표시와 재시도를 확인합니다. [APK별 검증](docs/project/status.md#device-artifact-provenance) · [요구사항과 남은 기능](docs/project/requirements-review.md#남아-있는-일)

1. 최신 `main`에서 짧은 작업 브랜치를 만들고 저장된 씬에서 시작합니다. 팀원은 Unity Editor에서 직접 작업하거나, Codex에 자연어로 요청해 공식 Unity CLI와 Pipeline으로 같은 Editor를 조작할 수 있습니다. 누군가 플레이 중이면 편집·재실행 전에 조작 순서를 맞춥니다.
2. 노트북에서 변경을 확인하고, 큰 변경이나 최종 시연 전에는 Quest에서도 확인합니다. 코드·씬·필수 에셋과 `.meta`를 함께 공유합니다. SDK·계정과 `Artifacts/`의 APK·영상·로그는 각자 관리합니다.
3. PR에 확인한 씬과 결과를 적고, Quest에서 확인했다면 사용한 APK 버전도 적습니다. 병합을 확인한 뒤 완료된 브랜치를 정리합니다. [개발 흐름과 Git 공유 기준](docs/project/development.md#github-협업)

기능을 고칠 파일을 찾을 때는 구조 문서, 시나리오를 바꿀 때는 시나리오 모음, 에이전트와 작업할 때는 팀 지침부터 확인하세요. [씬과 코드 구조](docs/project/architecture.md) · [시나리오 모음](docs/project/scenarios/README.md) · [에이전트 지침](AGENTS.md)
