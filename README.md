# airbridge-vr
A Unity-based VR simulator for drone-powered emergency supply delivery and first-aid guidance on Meta Quest 3.

**Drone-Based Emergency Supply Delivery & First-Aid Guidance Simulator**

AirBridge is a Unity-based VR educational simulator that integrates emergency supply selection, drone delivery, and on-site first-aid guidance.

This project is being developed as the final team project for **Introduction to VR/AR and Practice (001), Fall 2026**, at **Seoul National University (SNU)**.

## 현재 데모

이 저장소 루트가 Unity 프로젝트입니다. Unity **6000.3.24f1 LTS**와 URP를 사용합니다.
외부 모델·텍스처 없이 기본 도형으로 개발·검증 경로를 확인하는 작은 데모입니다.
실제 드론 물리, 배터리, 응급 시나리오 및 의료 안내는 아직 구현하지 않았습니다.

별도 `Assets/_AirBridge/Scenes/GangwonMap.unity` 씬에는 **강원도 인제읍 2×2km의 OSM + 고도 데이터 지도 실험**이 있습니다. 가까운 상세 타일 최대 9개와 먼 지형을 구분해 로드합니다. [지도 실행 방법](docs/project/development.md#강원도-지도-데모)과 [데이터 출처·라이선스](data/NOTICE.md)를 확인하세요. 최종 임무 장소나 Quest 성능이 확정된 것은 아닙니다.
지도에서는 **WASD 이동 / ←·→ 회전 / Q·E 높이 / R 위치·방향 초기화**로 조작합니다. WASD 이동은 회전한 시점의 수평 방향을 따릅니다.
Quest에서는 **왼쪽 스틱 이동 / 오른쪽 스틱 좌우 회전·상하 높이 / 오른쪽 A 초기화**입니다. [Quest PR 검증 안내](docs/project/development.md#지도-pr을-quest-3에서-검토할-때)에 따라 기기에서 지도 APK를 실행해 확인합니다.

## 처음 실행하기

1. 저장소를 clone하고 프로젝트가 포함된 브랜치를 선택합니다. 초기 공유 커밋·브랜치는 [구현 현황](docs/project/status.md)에 기록되어 있습니다. Unity Hub에서 **6000.3.24f1**을 설치합니다. 이미 설치되어 있다면 그대로 사용합니다.
2. Unity Hub의 **Add project from disk**에서 이 저장소 폴더를 선택합니다. 새 프로젝트를 만들거나 초기화 도구를 다시 실행하지 않습니다.
3. 첫 패키지 복원과 컴파일이 끝날 때까지 기다립니다.
4. `Assets/_AirBridge/Scenes/WorkflowDemo.unity`를 열고 **Play**를 누릅니다.
5. **Game 뷰를 클릭**한 뒤 **WASD 또는 방향키**로 파란 드론을 움직입니다. **Q/E**는 높이, **R**은 초기 위치로 복귀입니다.

Quest용 빌드에서는 XR 시점과 컨트롤러 입력을 사용하도록 구성되어 있습니다.
Quest 조작은 왼쪽 스틱으로 수평 이동, 오른쪽 스틱으로 높이 조절, 오른쪽 A 버튼으로 초기화입니다.
**APK 빌드 성공과 실제 Quest 실행 검증은 별개입니다.** 현재 검증 결과는 [구현 현황](docs/project/status.md)을 확인하세요.

## 에이전트와 함께 개발하기

사용자는 Codex CLI에서 자연어로 요청하고 Unity Editor에서 결과를 확인합니다.
에이전트는 공식 Unity CLI와 프로젝트에 포함된 Unity Pipeline 패키지로 실행 중인 Editor를 제어합니다.
에이전트 없이 Unity Editor만으로도 데모를 실행하고 수정할 수 있습니다.

- [개발 환경 설정·작업 절차·문제 해결](docs/project/development.md)
- [구현 현황과 검증 범위](docs/project/status.md)
- [초기 기술 결정](docs/project/decisions.md)
- [데모 구조](docs/project/architecture.md)
- [에이전트 작업 지침](AGENTS.md)

## GitHub 협업과 문서

공유 저장소는 [junjinyong/airbridge-vr](https://github.com/junjinyong/airbridge-vr)입니다.
각자 받은 작업 사본에서 작업 브랜치를 만들고, 변경 검토·검증 후 **commit → push → PR → merge** 순서로 통합합니다. 브랜치에 push한 것과 `main`에 합쳐진 것은 별개입니다. 각 단계의 의미와 확인 방법은 [개발 안내](docs/project/development.md#github-협업)를 참고하세요.

Git으로 공유하는 것은 `Assets/`와 `.meta`, `Packages/`, `ProjectSettings/`, 문서입니다.
개인 설치 경로·로그인·라이선스·장치 연결 정보는 각자의 환경에서 설정합니다.
캐시·빌드·테스트 결과·캡처는 공유하지 않으며 검증 산출물은 무시되는 `Artifacts/`에 저장합니다.

`AGENTS.md`와 LLM용 지침·내부 참조 문서는 **영어**로 작성합니다. 이 README와 팀원용 개발 안내는 이해하기 쉽게 **한국어·영어를 혼용**할 수 있습니다. 문서별 주 독자와 언어 원칙은 [AGENTS.md](AGENTS.md)에 명시합니다.
