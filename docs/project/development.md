# 개발 환경과 작업 절차

## 프로젝트를 처음 받았을 때

1. [저장소](https://github.com/junjinyong/airbridge-vr)를 clone합니다. PR을 검토할 때는 해당 작업 브랜치를 먼저 선택합니다.
2. Unity Hub에서 **6000.3.24f1 LTS**를 설치하고 **Add project from disk**로 `Assets`, `Packages`, `ProjectSettings`가 있는 저장소 루트를 엽니다. 팀이 사용하는 버전은 [ProjectVersion.txt](../../ProjectSettings/ProjectVersion.txt), 패키지는 [manifest](../../Packages/manifest.json)와 [lockfile](../../Packages/packages-lock.json)에 있습니다.
3. 임포트와 컴파일이 끝나면 **AirBridge → Rescue Mission → Open Full Demo**를 선택하고 **Play**를 누릅니다. Game 뷰에서 [기말 프로젝트](evaluation.md#프로젝트-자료)를 체험하려면 **Start Mission**, 자유비행과 점수 도전을 하려면 **Flight Challenge**를 선택합니다. 종료하려면 Editor 상단의 Play 버튼을 다시 누릅니다.
4. Quest용 APK를 빌드할 때는 같은 Editor 설치에 **Android Build Support**, **Android SDK & NDK Tools**, **OpenJDK**를 추가합니다. 노트북에서 Play만 할 때에는 이 모듈과 헤드셋, Python, CLI 없이도 진행할 수 있습니다.

처음 열 때 Unity가 패키지를 내려받고 `Library/`를 생성합니다. 원본 지도나 음성 합성 도구는 데이터를 다시 만들 때만 쓰입니다.

일상 작업은 저장된 씬을 엽니다. `Create Workflow Demo (once)`와 `Create Gangwon Prototype (once)`는 최초 생성 도구입니다. `Rebuild Mountain Course`는 시연 씬을 다시 작성하므로 지형 제작을 의도할 때만 사용합니다.

## 구조 임무 데모

기본 시연 `RescueMission`은 운용센터 메뉴에서 시작해 담요와 밀봉 의약품을 두 곳에 배송합니다. 배송지 단서와 주민 인계 순서는 [솔개마을 시나리오](scenarios/mountain-dispatch.md)에서 확인하세요.

**Solgae Village** 패널은 운용센터 벽 앞에 고정돼 있습니다. 노트북은 마우스 왼쪽 클릭, Quest는 오른손 조준과 트리거로 선택합니다.

- **Start Mission**을 선택하거나 첫 메뉴에서 `Enter` / 왼쪽 `X`를 누르면 브리핑이 시작됩니다. 조종석에서 전체화면 Tutorial을 마치거나 건너뛴 뒤 실제 출격할 때부터 240초를 셉니다.
- **Flight Challenge**는 빈 기체로 Tutorial을 마치면 [자유비행과 점수 도전](#flight-challenge)으로 이어집니다. 임무 중에는 두 키트를 싣고 같은 21단계를 연습합니다. 연습 중에는 시간과 배터리가 줄지 않습니다. 회색 LISTEN 표시 중에는 비행 입력이 잠기고 기체가 감속합니다. RELEASE가 뜨면 누르던 조작을 놓으세요. 카메라와 머리 추적은 계속 작동합니다.
- **시야 확인**은 3인칭에서 시작합니다. PC에서는 ↑와 ↓로 카메라를 올렸다 내리고 처음 각도 근처에서 잠시 멈추세요. 시점을 잃었으면 V로 복구할 수 있습니다. Quest에서는 고개를 옆으로 돌렸다가 흰 기수 표시를 다시 봅니다. 고개를 돌려도 드론은 회전하지 않습니다. 왼쪽 트리거와 오른쪽 스틱으로 카메라 높이를 조절하는 기능은 선택 사항입니다.
- **기본 조작**으로 5 m까지 이륙하고 전후좌우로 각 5초씩 이동한 뒤 양쪽으로 180°씩 선회합니다. 확인음이 들리면 손을 놓고 관성을 살펴보세요. 제동 연습에서는 W 또는 왼쪽 스틱 전진으로 5 m/s까지 가속합니다. **BRAKE NOW** 신호가 나오면 전진을 놓고 Space 또는 오른쪽 그립을 기체가 멈출 때까지 유지하세요.
- **Tutorial 게이트 연습**은 C 또는 오른쪽 B로 1인칭으로 전환해 시작합니다. 세 게이트를 순서대로 통과하세요. 연습 중에는 반대편에서 통과해도 됩니다. 주황색 화살표는 현재 화면 밖의 게이트를, 흰색 표시는 기수를 가리킵니다. 고개를 돌려 게이트가 보이면 주황색 화살표는 사라져도 기체를 돌릴 각도는 남습니다. T 또는 오른쪽 트리거를 한 번 짧게 눌러 복귀 무전을 들으세요. **Return order received**가 뜨면 다시 누를 필요가 없습니다. 다음 안내에 맞춰 3인칭으로 돌아오세요.
- **복귀와 착륙**은 ←/→ 또는 오른쪽 스틱으로 기수를 착륙장 쪽으로 돌려 시작합니다. 바닥의 H는 착륙장, 작은 점은 기체 바로 아래, 이동 중 보이는 **점선 원**은 지금부터 제동을 유지하면 멈출 것으로 예상되는 곳입니다. 제동을 시작하면 점선 원은 지면에 고정됩니다. 멈춘 뒤 잠시 작은 점과 비교할 수 있습니다. 이동 중 제동을 풀면 다시 예측합니다. 약 6 m 높이에서 점선 원이 착륙장에 들어오면 **Space 또는 오른쪽 그립**을 눌러 감속하고 원 안에서 1초 정도 정지하세요.
- **제동을 푼 뒤** Q 또는 오른쪽 스틱 아래로 하강합니다. 4 m 부근부터 **왼쪽 Shift 또는 왼쪽 그립**을 함께 유지하면 천천히 내려갑니다. 이미 낮다면 바로 정밀 하강하세요. 착륙장을 벗어나면 다시 정렬하고, 복귀 중 먼저 안전하게 착륙해도 수료합니다.
- **막힐 때** 반대로 움직여도 이전에 쌓은 이동 시간은 남습니다. 반대로 돌면 실제로 돌아온 각도만큼 선회 진행률이 줄어듭니다. 기본 조작을 약 2초간 잘못하면 올바른 입력이 강조됩니다. 진전이 없으면 10초 뒤 추가 안내가 나오고 20초 뒤 Enter 또는 왼쪽 X로 해당 구간을 다시 해 볼 수 있습니다. 기다려도 강제로 이동하지 않습니다. 연습 범위는 출발점에서 수평 105 m, 위로 58 m입니다. 추락하거나 이 범위를 벗어나면 R 또는 오른쪽 A로 해당 구간에 복귀합니다. 제동은 가속부터, 정밀 착륙은 하강부터 다시 연습합니다.
- **임무 내 Tutorial**은 수료하거나 건너뛰면 본 비행 출발장에서 대기합니다. 연습 이륙 전에만 Space 또는 오른쪽 그립을 1.5초 눌러 건너뛸 수 있습니다. 흰 원이 차기 전에 놓으면 취소됩니다. 연습 비행 중에는 같은 조작으로 제동합니다.

**Settings**

항목을 누르면 값이 바뀝니다. **Back**으로 메뉴에 돌아갑니다. 재시도하거나 메뉴로 돌아와도 설정은 유지되고, 앱을 다시 켜면 기본값으로 돌아갑니다.

| 항목 | 기본값 | 다른 선택 |
| --- | --- | --- |
| Input overlay | Training only | Always · Off · Auto(Quest 전용) |
| Turn sensitivity | Standard · PC는 즉시 최대 회전 속도를 요청하고 Touch는 스틱 입력에 비례 | Gentle · PC는 0.24초에 걸쳐 가속, Touch는 작은 입력을 완화 |
| Starting view | First person · 본 비행과 비행 재시도 | Third person · Tutorial은 설정에 관계없이 3인칭으로 시작 |
| Ground turning (Quest 전용) | Smooth · 오른쪽 스틱 좌우 20% 이내는 정지, 최대 75°/s | Snap 30° · 한 번 꺾을 때마다 30° 회전. 다음 회전 전에 스틱을 중앙으로 |
| Captions | Standard · 기본 크기 | Large · 긴 문장은 두 줄에 맞춰 기본 크기까지 줄어들 수 있습니다 |

**Input overlay**는 2D 키보드·Touch 도식만 바꿉니다. **Off**에서도 음성·자막·추천 조작과 3D 손 모델, 비행 조종기를 쓸 수 있습니다.

- **Training only**는 두 모드의 Tutorial에서만 표시합니다. **Auto**는 Quest에서 자유비행·점수 도전과 본 비행까지 표시합니다. 두 모드 모두 3D Touch가 필요한 동안에는 도식을 숨깁니다. 추적이 잠시 끊겨도 도식이 다시 켜지지 않습니다.
- **Always**는 지상 조작과 비행을 녹화할 때 씁니다. 3D Touch와 동시에 보일 수 있지만 메뉴, 하역·수령 연출과 결과 화면에서는 숨깁니다. Quest의 하단 두 조종기는 연습과 본 비행에서 같은 자리에 있습니다. PC 키보드는 본 비행에서 더 왼쪽 아래로 이동합니다.

입력 표시에서 주황색 윤곽은 다음 조작, 청록색은 실제 입력, 녹색은 성공, 붉은색은 교정을 뜻합니다. 예외로 Quest의 그립 입력(LG·RG)은 항상 하늘색입니다. 키 입력은 파일에 저장하지 않습니다. 두 선회 모드의 최대 목표 각속도는 45°/s이며 정밀 모드에서는 9°/s입니다.

### Flight Challenge

수업 제출 후 추가한 게임입니다. 현재 소스의 [Linux·Quest 빌드](#자동-테스트와-빌드)에서는 같은 시작 메뉴에서 배송 임무와 비행 게임을 선택할 수 있습니다.

- **Tutorial**과 **Free Flight**는 각각 첫 이륙 전에 Space 또는 오른쪽 그립을 1.5초 누르면 건너뜁니다. 두 단계 모두 건너뛰려면 버튼을 한번 놓고 다시 누르세요.
- **Free Flight**는 3인칭으로 시작합니다. 게이트 통과와 동전 수집은 선택 사항입니다. 연습 동전은 [기체의 접근과 실제 카메라 시야](part2-plan.md#flight-challenge)를 고려해 보충합니다. 추락해도 게이트 통과 횟수와 획득 개수는 유지됩니다. 패드에서 2 m 넘게 상승한 뒤 반경 3.8 m 안에 안정적으로 내리거나, 언제든 Enter 또는 왼쪽 X를 1.5초 유지하면 점수 비행으로 넘어갑니다. 첫 이륙 뒤에는 추락으로 패드에 돌아와도 Space와 오른쪽 그립은 제동 전용입니다.
- **Score Challenge**에서 E 또는 오른쪽 스틱을 위로 유지하면 3초 뒤 GO부터 비행 시간을 잽니다. 동전 100개는 각 5점, 80초 이내 완주는 200점이며 이후 초당 2점씩 줄어듭니다. 과녁 중심에서 2·5·8·12 m 이내 착륙 시 각각 300·230·150·70점입니다. 바깥에 안전하게 내리면 시계가 계속 돌아가며 다시 이륙할 수 있습니다.
- 추락하면 조작을 놓으세요. 횟수 제한 없이 직전 체크포인트에서 복구합니다. 모은 동전은 유지하고 복구 시간은 빼며 회당 50점을 감점합니다. 완주하면 별 하나, 600점부터 둘, 850점부터 셋입니다.
- 결과 연출은 4.5초입니다. 상위 5개 기록에 들면 영문 대문자와 숫자를 합쳐 최대 8자로 이름을 입력합니다. PC는 Backspace로 수정하고 Enter로 저장합니다. Quest는 오른손으로 가리켜 트리거로 선택하고 Save 또는 왼쪽 X로 저장합니다. 이름을 비워 확정하거나 Quest에서 Skip을 누르면 PILOT으로 남습니다. 동점은 같은 순위로 표시하며 먼저 세운 기록부터 다섯 자리까지 채웁니다. 동점 때문에 자리가 없으면 이름 입력 대신 공동 순위와 이유가 표시됩니다.
- 결과 버튼은 마우스로 클릭하거나 오른손으로 가리킨 뒤 트리거를 누릅니다. A·D 또는 왼쪽 스틱으로 고른 뒤 Enter 또는 왼쪽 X로 확정할 수도 있습니다. 재도전하면 1인칭 출발 대기로 돌아갑니다.
- 시작 메뉴의 **Leaderboard**에 기기별 상위 5개 기록과 전체 완주 횟수가 표시됩니다. **Clear**를 누르면 삭제용 PIN을 요구합니다. PC는 숫자 키·Backspace·Enter 또는 마우스를, Quest는 오른손 트리거를 사용합니다. PIN 입력 뒤 **Keep scores**는 취소, **Erase all**은 이름·점수·완주 횟수만 초기화합니다. 앱 삭제 시에도 기록이 사라집니다.
- 전시용 기본 PIN은 `1190`입니다. [LeaderboardPanel.ExhibitionPin](../../Assets/_AirBridge/UI/LeaderboardPanel.cs)을 변경하고 다시 빌드할 수 있습니다. 공개된 코드로 실수에 의한 삭제를 줄이는 기능입니다. 검증할 때는 실제 기록을 지우지 않도록 임시 저장 키를 쓰는 Play Mode 검사를 사용하세요.

### 임무 조작

- 메뉴에서는 제자리에서 주변을 살필 수 있습니다. 노트북은 우클릭을 놓으면 다시 메뉴를 선택할 수 있습니다. 임무를 시작한 뒤에는 마우스로 시선을 돌리고 흰 십자선으로 겨냥합니다. 첫 클릭은 Game 뷰에 포커스를 주거나 커서를 고정할 수 있습니다. Editor에서 Esc로 커서를 돌려받습니다.
- Quest에서는 고개와 독립적으로 오른손으로 겨냥합니다. 수화기가 오른손 모델을 대신하고 귀에 가까울수록 크게 들립니다. 잠시 추적이 끊겨도 수화기 위치와 음량을 유지합니다.
- 일반 비행 중에는 드론 조종기가 보입니다. Quest에서는 Tutorial의 무전·시점 전환·구간 재시도, 하역·재이륙 대기, 실패, 재시작 안내 때 양손 Touch가 나타나 필요한 버튼을 강조합니다. 본 임무에서 손이 시야 밖에 있으면 목표 옆에 하역은 X, 재이륙은 ↑처럼 기호가 뜹니다. Tutorial에서는 교관 안내를 따르세요.

| 동작 | 노트북 | Quest 3 |
| --- | --- | --- |
| 운용센터 메뉴 선택 | 왼쪽 클릭으로 선택, 우클릭을 누른 채 둘러보기 | 오른손 조준 + 트리거, 고개로 둘러보기 |
| 임무 시작 또는 조종석에서 Tutorial 시작 | Enter | 왼쪽 X |
| 운용센터 이동·둘러보기 | WASD·마우스 | 왼쪽 스틱 이동, 오른쪽 스틱 좌우로 머리 위치를 중심으로 회전 |
| 수화기·키트·기체·조종석 선택 | 가까이 가서 마우스로 겨냥하고 왼쪽 클릭 | 오른손 컨트롤러로 가리켜 오른쪽 트리거 |
| 119 통화·재청취 건너뛰기 | 수화기를 든 뒤 Space 1.5초 | 수화기를 든 뒤 오른쪽 그립 1.5초 |
| 119 통화 처음부터 다시 듣기 | 물품 선택 중 전화기 클릭 | 물품 선택 중 전화기를 가리키고 오른쪽 트리거 |
| 두 모드에서 Tutorial 건너뛰기 (연습 이륙 전) | Space를 새로 1.5초 누르기 | 오른쪽 그립을 새로 1.5초 누르기 |
| 자유비행에서 점수 도전으로 이동 (비행 중에도 가능) | Enter 1.5초 | 왼쪽 X 1.5초 |
| 자유비행·점수 비행에서 현재 구간 처음부터 | R 짧게 | 오른쪽 A 짧게 |
| 연습 중 교관 설명 다시 듣기 (조작 가능 시, 연속 제동·착륙 단계 제외) | G | 오른쪽 트리거 0.7초 이상 |
| 연습 중 복귀 무전 듣기 (세 번째 게이트 통과 후) | T | 오른쪽 트리거 짧게 |
| 연습에서 RETRY STEP 표시 중 해당 구간 재시도 | Enter | 왼쪽 X |
| 무적재 Tutorial 종료 / 임무 내 연습 처음부터 (추락·이탈 전) | R 짧게 | 오른쪽 A 짧게 |
| 연습 중 추락·이탈 후 체크포인트 재시도 | R 짧게 | 오른쪽 A 짧게 |
| 비행 이동·회전·높이 | WASD 이동, ←/→ 회전, E/Q 상승·하강 | 왼쪽 스틱 이동, 오른쪽 스틱 좌우 회전·상하 높이 |
| 시야·시점 | 우클릭을 누른 채 마우스로 둘러보기, 1인칭 ↑/↓ 상하 시야, Z/X 시야 기울기, V 기본 시야, C 1·3인칭 전환 | 고개를 돌리거나 기울여 보기, 오른쪽 B 1·3인칭 전환 |
| 3인칭 카메라 높이 조절 | ↑ 카메라 올리기, ↓ 내리기 | 왼쪽 트리거를 누른 채 오른쪽 스틱을 위로 밀어 카메라를 올리거나 아래로 당겨 내립니다. 트리거를 놓고 스틱을 중앙으로 돌리면 비행 입력 복귀 |
| 능동 제동 · 누르는 동안 수평·수직 이동을 감속하고 선회는 허용 | Space | 오른쪽 그립 |
| 정밀 조작 · 입력을 20%로 줄여 천천히 하강 | 왼쪽 Shift + Q | 왼쪽 그립 + 오른쪽 스틱 아래 |
| 본 비행 중 지령 다시 듣기 / 추가 단서 | T / G | 비행 중 오른쪽 트리거 짧게 / 0.7초 이상 |
| 첫 마당에 안정 착륙한 뒤 하역 | Enter | 왼쪽 X |
| 첫 수령 후 재이륙 | E | 오른쪽 스틱 위 |
| 본 임무 비행 중 또는 실패 후 Tutorial 없이 출발장에서 재시도 | R 짧게 눌렀다 떼기 | 오른쪽 A 짧게 눌렀다 떼기 |
| 어느 단계에서든 임무 시작 화면으로 돌아가기 | R 1.2초 누르기 | 오른쪽 A 1.2초 누르기 |
| 완료 후 지령부터 다시 시작 / 시작 화면으로 돌아가기 | R 짧게 / Enter | 오른쪽 A 짧게 / 왼쪽 X |

트리거는 검지로, 그립은 중지로 누릅니다. 양손 3D Touch에서 그립을 살짝 쥐면 옆 버튼이 하늘색으로 변하고, 누름이 인식되면 더 밝아집니다. 손가락을 얹기만 하면 켜지지 않습니다. 솔개마을 데모에서는 오른쪽 트리거를 지상 선택과 비행 무전에 쓰며, 왼쪽 트리거는 3인칭 카메라 조절에 씁니다. 비행 중 왼쪽 그립은 스틱 입력을 평소의 20%로 줄이고, 오른쪽 그립은 누르는 동안 이동·상승·하강 입력을 막고 제동합니다. 별도 호버 토글은 없습니다. 정밀 착륙할 때는 오른쪽 그립을 놓고 왼쪽 그립을 유지하세요.

**임무 진행과 HUD 읽기**

1. **적재** — 통화 중 Space나 오른쪽 그립을 새로 누르면 자막 아래에 흰색 원과 `SKIP`이 나타납니다. 원이 차기 전에 놓으면 통화가 이어집니다. 수화기, 선반의 모든 후보, 드론 기체, 조종석 순으로 지금 선택할 수 있는 물체에 주황색 윤곽이 생깁니다. 가리키면 밝은 녹색으로 바뀌고 선반에서는 용도 카드도 뜹니다. 재청취용 수화기는 옅은 주황색입니다. 첫 물품을 잘못 골라도 다시 선택할 수 있습니다. 물품을 고르고 드론을 선택하는 순서로 두 키트를 실으면 모니터에 `CARGO LOADED | AIRCRAFT READY`가 뜹니다.
2. **연습과 출격** — 조종석에서 Enter 또는 왼쪽 X를 누르면 모니터 미리보기가 꺼지고 전체화면 Tutorial이 시작됩니다. 수료하거나 건너뛰면 선택한 시점과 두 키트가 복원됩니다. E 또는 오른쪽 스틱을 놓았다가 새로 상승 입력을 주세요. Quest는 방위만 맞추고 고개의 상하 각도와 기울기를 유지합니다.
3. **기수와 진행 방향** — 두 시점에서 `HDG`는 기수 방위입니다. 아래를 보면 녹색 수평선이 올라가고, 고개를 기울이면 선도 기울어집니다. 기체를 수평으로 유지한 채 카메라만 움직여 보면 구분하기 쉽습니다.
   - **녹색 눈금**은 기수 방위에 놓입니다. 가장 굵은 0° 선이 실제 수평이고 나머지는 5° 간격입니다. 수평이 시야 밖이면 0° 선도 사라집니다.
   - **흰 날개 표식**은 기수가 향하는 곳과 기체 기울기를 보여 줍니다. 기수가 표시 범위를 벗어나면 흰 화살표가 그쪽을 가리킵니다. 상단 `P`와 `R`은 기체의 피치와 롤입니다. 1인칭에서는 기수가 범위를 벗어나면 이 숫자도 숨습니다.
   - **하늘색 빈 마름모**는 지면 기준 진행 방향입니다. 속도가 충분하고 기수와 진행 방향이 다를 때 보입니다. 방위 눈금 밖이면 `TRK 090° →`처럼 표시됩니다.
4. **산길** — 비가 잦아들 무렵 횡풍이 불면 바람이 불어오는 쪽으로 움직이거나 제동합니다. 새떼·전선 경고가 횡풍 문구보다 우선합니다. 새떼 위로 지나쳤다면 첫 표식 앞까지 돌아와 낮게 통과합니다. 두 번째 표식은 송전 시설 오른쪽 우회를 안내합니다.
5. **착륙** — 반투명 붉은 원에 기체 중심을 맞춥니다. 첫 공터는 지름 19.5 m, 두 번째 마당은 13.3 m입니다. 미리 제동해 관성을 줄이고 **제동을 놓은 뒤** 정밀 하강을 착륙 확정까지 유지하세요. 점선 원은 Tutorial 복귀 구간에서만 보입니다. 지면 근처에서 추가로 감속하지 않으므로 하강 속도를 직접 확인하세요. 가까이 가면 원 안쪽이 옅어지고 경계가 남습니다. 착륙 확정 전에는 다시 상승할 수 있고, 확정되면 원이 사라집니다. 접지 충격 속도가 1.95 m/s를 넘으면 실패합니다. 접촉 후 속도 0.65 m/s 이하, 기울기 15° 이하를 1.5초 유지합니다. 첫 수령 연출이 끝나면 착륙 때 쓰던 시점과 방위계·수평계가 돌아옵니다. 첫 하역 뒤에는 한 키트만 남아 상승과 가속이 빨라집니다.
6. **시간과 결과** — 무전과 첫 수령 중에도 시계가 흐르며 30초 이하에서 색이 바뀝니다. 마지막 안정 착륙 때 시간과 배터리가 확정됩니다. 두 번째 수령 후 배송 건수, 시간, 잔량과 각 마당의 접지 속도를 확인합니다. 실패 시 `CAUSE`와 `NEXT TRY`를 읽고 짧게 재시도하면 두 키트를 실은 기체로 출발장에서 다시 이륙할 수 있습니다.

### 조합형 연습

Project 창에서 `Assets/_AirBridge/Scenes/RescuePractice.unity`를 열어 Play합니다. `PRESET`에서 추천 임무를 고르거나 신고·경로·인계를 개별로 조합합니다. `PLAY MODE`에서 전체 임무 또는 한 단계만 연습할 수 있습니다. 노트북에서는 ↑/↓로 행, ←/→로 값을 고르고 **Enter**로 시작합니다. Quest용 연습 버전에서는 오른쪽 스틱으로 선택하고 **왼쪽 X**로 시작합니다. 선택형 연습의 지상 상호작용은 시야 중앙으로 겨냥해 클릭하거나 오른쪽 트리거를 누릅니다.

이 연습에서는 착륙 후 플레이어가 드론에서 물자를 꺼내 지정 수령인이나 탁자에 직접 전달합니다. 표준 APK 메뉴는 솔개마을과 독립 비행을 각각 빌드합니다. 조합형 연습의 기본 실행 경로는 위의 Editor Play입니다. [세 가지 추천 조합](scenarios/README.md) · [빌드 대상](#자동-테스트와-빌드)

## Part 2 비행 데모

Play를 멈추고 현재 씬을 저장한 뒤 **AirBridge → Part 2 → Open Flight Demo**를 선택하고 Play합니다. 병원 지상 패드에서 AED 적재 상태로 시작합니다. 브리핑에서 **Enter / 왼쪽 X**로 시동한 뒤 **E / 오른쪽 스틱 위**로 이륙합니다. 이동·회전·고도·카메라·정밀 비행·제동은 위 표의 비행 입력을 사용합니다. 824 m 기본 농가 코스의 나침반과 농로 단서를 따르세요. 120 m 안에 들면 방향과 거리가 표시됩니다.

420초 안에 반지름 3.5 m인 링 안에서 실제 접촉을 유지해야 합니다. 속도 0.8 m/s 이하, 기울기 15° 이하로 1.5초를 유지하면 성공합니다. 중간에 부드럽게 착지하면 **E / 오른쪽 스틱 위**로 이륙을 이어갈 수 있습니다. `R` 또는 오른쪽 A로 같은 Play 안에서 초기화합니다. 강한 지면 충돌, 150 m 높이 초과, 범위 이탈은 비행 실패 조건입니다. [씬별 착륙 기준](part2-plan.md#acceptance-checks)

### 출발지·도착지 지형 맞춤

인제 독립 비행의 병원 발착장은 X/Z `(-300, -650)`, 기본 농가 착륙장은 `(180, 20)`입니다. 나머지 연습 도착지와 솔개마을은 별도 제작 경로를 씁니다.

1. Play를 멈추고 `Part2Flight`만 엽니다. **Hospital site** 또는 **Destination site** 그룹을 옮겨 패드·충돌체·표식과 해당 `launch` 또는 `destination` 앵커를 함께 이동합니다.
2. 패드만 옮길 때도 그룹을 이동한 뒤 건물 등 고정할 물체의 월드 위치를 복원합니다. 앵커의 그룹 내 X/Z는 `(0, 0)`으로 유지하세요. [보정 도구](../../Assets/_AirBridge/Editor/FlightSitePlacement.cs)가 그룹 원점을 앵커의 X/Z로 옮기므로 둘이 어긋나면 패드도 밀릴 수 있습니다.
3. 씬을 저장하고 **AirBridge → Part 2 → Fit Sites To Terrain**을 실행합니다. 도구가 지형에 맞춰 높이·기울기와 기초를 조정하고 씬을 저장합니다. X/Z와 실제 이착륙을 확인하세요. 노출 기초가 1 m를 넘으면 더 평평한 위치나 지형을 검토합니다. [지형 배치 규칙](geodata.md#flight-site-grounding)

## 씬과 조작

| 개발용 씬 | 실행과 조작 |
| --- | --- |
| `WorkflowDemo` | 기본 도형을 월드 좌표 기준으로 이동합니다. PC는 WASD/방향키, Q/E 높이, R 초기화. Quest는 양 스틱 이동·높이, 오른쪽 A 초기화. `LIVE` 시각으로 동작을 확인합니다. |
| `GangwonMap` | 관측 리그의 수평 방향이 이동 기준입니다. PC는 WASD, ←/→ 회전, ↑/↓ 위아래 보기, Q/E 높이, C 시점, R 초기화. Quest는 왼쪽 스틱 이동, 오른쪽 스틱 회전·높이, B 시점, A 초기화. |
| `AssetReview` | PC에서 후보 모델을 선택해 실물 크기·회전·접합을 비교합니다. [조작표와 채택 결과](asset-review.md) |

## 강원도 지도 데모

`GangwonMap.unity` 루트만 열면 인제읍 주변을 관찰할 수 있습니다. 시작 위치에서 지도는 아래에 있습니다. `Detail tiles`는 이동에 따라 교체되며 최대 9개입니다. 멀리 있는 지형은 간단한 배경으로 남습니다. 관측 속도는 최대 80 m/s, yaw는 60°/s이고 표면 위 20 m를 유지합니다. C/B로 관측용 도형 드론의 1·3인칭을 전환합니다. 실제 비행 훈련은 `Part2Flight`나 `RescueMission`을 사용하세요. [데이터 안내](../../data/README.md) · [표현·메모리 한계](geodata.md#rendering-and-memory-ownership)

## Codex CLI와 Unity CLI의 역할

사람은 Codex CLI에서 원하는 동작을 설명하고 Unity에서 결과를 판단합니다. 에이전트는 공식 Unity CLI를 호출하고 프로젝트의 `com.unity.pipeline` 패키지가 CLI와 열린 Editor를 연결합니다. 같은 저장소를 Unity에서 직접 열어 편집할 수도 있습니다. 게임은 에이전트 연결 없이 실행됩니다. [Unity Pipeline](https://docs.unity.com/en-us/unity-cli/unity-pipeline/unity-pipeline-package)

CLI는 각자 설치합니다. `unity --version`이 실패하면 운영체제에 맞는 설치 안내를 따릅니다. Pipeline 패키지는 프로젝트의 manifest에 포함되어 Editor가 복원합니다. 아래는 저장소 루트에서 쓰는 macOS/Linux 예시입니다. Editor가 닫혀 있을 때만 `unity open .`을 호출합니다. 처음 실행하거나 도구 버전이 바뀌면 설치된 CLI 도움말과 연결된 프로젝트의 명령 목록을 확인합니다. [공식 Unity CLI 설치 안내](https://docs.unity.com/en-us/unity-cli/use-unity-cli#install-the-unity-cli)

```bash
unity --version
unity status --project-path "$PWD" --json
unity command --project-path "$PWD" --detail compact --json
```

### Agent plugins and skills

팀은 **공식 Unity 플러그인**을 사용합니다. 일반 터미널에서 설치한 뒤 `codex plugin list`로 설치 상태를 확인합니다. `unity:using-unity` 하나만 보여도 그 안에 Unity CLI와 Pipeline 안내가 함께 있을 수 있습니다. 플러그인 설치 직후 스킬이 보이지 않으면 같은 프로젝트의 새 세션에서 확인하세요. Editor 연결은 위의 `unity status`로 따로 확인합니다. [공식 설치 안내](https://docs.unity.com/en-us/ai/unity-plugin/codex)

```bash
codex plugin marketplace add Unity-Technologies/unity-agent-plugin
codex plugin add unity@unity-agent-plugin
codex plugin list
```

팀은 Quest 전용 작업을 위해 **Meta VR Agentic Tools와 `metavr` CLI** 도입을 계획하고 있습니다. 현재 검증 경로는 Unity Android SDK의 ADB입니다. Meta 도구가 필요해지면 공식 안내에 따라 CLI와 plugin을 설치하고 `metavr --version` 및 실제 기기 연결을 확인합니다. 기존 OpenXR 구성을 유지합니다. [Meta 설치 안내](https://github.com/meta-quest/agentic-tools#install-the-metavr-cli)

같은 Editor를 조작하는 커뮤니티 plugin이나 동명 Skill의 중복 설치는 피합니다. 추가 도구가 꼭 필요한 경우 자동 hook, 서버와 공유 설정을 확인합니다. 개인 설치 경로나 인증은 커밋하지 않습니다.

## 사람과 에이전트의 조작 차례

- 사람이 테스트·편집 중이면 “지금 테스트 중”이라고 알리고, 마치면 “끝났으니 수정해 줘”라고 넘깁니다. 그 사이 에이전트는 문서처럼 실행을 방해하지 않는 작업을 할 수 있습니다.
- 에이전트는 Play·Stop, 씬 전환, 재시작, 소스 변경으로 인한 재로드 전에 이유를 알립니다. 열린 Editor를 우선 사용하고, 저장하지 않은 편집이 있으면 먼저 인계받습니다. Play 중에만 바꾼 값은 정지할 때 사라질 수 있습니다.
- 인계 전에 에이전트가 열어 둔 검증용 창을 닫고 요청받은 데모나 관람 화면만 띄웁니다. 열린 씬, 저장·Play 상태, 눌러 볼 버튼과 기대 결과를 알려줍니다. 그 뒤 사람은 직접 조작해 어느 단계에서 어떤 모습이나 소리가 달랐는지 전달합니다.

## 반복 작업과 Editor 검증

변경에 맞춰 컴파일 → 관련 테스트 → 실제 Play 또는 화면 확인 순으로 진행합니다. 임포트나 도메인 재로드가 끝난 뒤 같은 프로젝트에 다시 연결합니다. 시각·음향·착용감은 해당 환경에서 직접 확인합니다. 상당한 Unity 작업은 [시간 측정 절차](workflow-profiling.md)를 따릅니다.

열린 Editor에서 Play를 자동 확인하는 예시입니다. `scene list_open`으로 현재 씬의 저장 상태를 확인하고, 다른 씬이면 저장과 조작 차례를 맞춘 뒤 전환합니다. 배경 ticking을 임시로 켤 때는 원래 값을 기록합니다. 아래 예시는 시작할 때 꺼져 있던 경우입니다.

```bash
unity command 'scene open' --project-path "$PWD" -- --path Assets/_AirBridge/Scenes/RescueMission.unity
unity command 'editor set_auto_tick' --project-path "$PWD" -- --enabled true
unity command 'editor.playmode start' --project-path "$PWD"
unity status --until-ready --project-path "$PWD" --timeout 45 --json
unity command 'script eval' --project-path "$PWD" -- --code 'return new { playing = UnityEngine.Application.isPlaying, frames = UnityEngine.Time.frameCount, mission = UnityEngine.Object.FindFirstObjectByType<AirBridge.Mission.MountainCourse>()?.GetInstanceID() };'
```

같은 `script eval`을 잠시 뒤 한 번 더 실행합니다. 두 번 모두 `playing=true`이고 `mission`에 같은 숫자 ID가 나오며 `frames`가 증가해야 합니다. 재로드로 ID가 바뀌면 두 번 다시 측정합니다. 화면이 필요하면 `capture game_view`로 캡처합니다. Game 뷰 포커스와 프레임 진행은 따로 확인합니다. 검증이 끝나면 Play를 정지하고 재연결 후 ticking과 테스트용 입력 라우팅을 원래대로 돌립니다.

```bash
unity command 'editor.playmode stop' --project-path "$PWD"
unity status --until-ready --project-path "$PWD" --timeout 45 --json
unity command 'editor set_auto_tick' --project-path "$PWD" -- --enabled false
```

## 자동 테스트와 빌드

열린 Editor에서 Pipeline으로 Play Mode 검사를 실행합니다. 컴파일을 요청했다면 먼저 `script recompile_status`에서 완료와 오류 여부를 봅니다. 아래 첫 명령은 솔개마을 임무 검사를 제출합니다. 재연결 후 `test status`를 반복해 완료 여부, 실행된 검사와 실패 내역을 확인합니다. 다음 검사를 시작하기 전에 필요하면 `Temp/pipeline_test_status.json`을 로컬 `Artifacts/Diagnostics/`에 복사합니다.

```bash
unity command 'test run' --project-path "$PWD" -- --mode playmode --filter AirBridge.Tests.MountainMissionTests --async-tests true
unity command 'test status' --project-path "$PWD"
```

`--filter`에 `AirBridge.Tests.`와 아래 [검사 클래스명](../../Assets/_AirBridge/Tests/PlayMode)을 이어 씁니다. 한 항목만 확인하려면 메서드명까지 붙입니다. 예를 들어 정지 후 역방향 표류는 `AirBridge.Tests.MountainMissionTests.NeutralStopPreservesCoastWithoutReversing`으로 확인합니다.

| 검사 클래스 | 확인 범위 |
| --- | --- |
| `ChallengeTests`, `ChallengeScoreTests` | 튜토리얼과 자유비행 스킵, 연습 배치와 복구, 점수 코스, 결과 조작, 임시 저장 키로 순위·이름·초기화 검사 |
| `MountainMissionTests` | 솔개마을 지령·적재, 비행·위험, 두 배송과 재시도 |
| `TrainingNavigationTests` | 두 자막 크기의 21단계 배치, 입력 도식·추적 중단·본 비행 전환, 게이트와 화살표, 무전 중복 입력, 정지점 예측과 조기 착륙 |
| `SolgaePresentationTests` | 보행 회전 중심, 비행 계기 간격, 주민 손 자세 |
| `PreflightTests` | 메뉴·설정, 실시간 Tutorial 네 가지, 숲과 빗방울 |
| `RescueMissionTests` | 인제 조합형 연습 `RescuePractice` |
| `FlightMissionTests`, `FlightQuestTests` | 독립 비행, 가상 Touch 입력과 헤드셋 자세 |
| `MapStreamingTests`, `WorkflowDemoInputTests` | 관측 지도·타일 교체, 기본 도형 입력 |

실시간 Tutorial은 `PreflightTests` 뒤에 빈 기체는 `.DesktopTutorial` 또는 `.TouchTutorial`, 두 키트 적재 시에는 `.DesktopMissionTutorial` 또는 `.TouchMissionTutorial`을 붙여 하나씩 실행할 수 있습니다. 음성 시간과 비행 거리를 함께 확인하므로 시간을 가속하지 마세요. [최근 결과](status.md#shared-project-check)

| 빌드 대상 | Editor 메뉴 | 실행 메서드 | `Artifacts/Builds/` 아래 출력 |
| --- | --- | --- | --- |
| 솔개마을 전시용 Linux PC (두 모드) | `AirBridge/Rescue Mission/Build Flight Challenge Linux demo` | `AirBridge.Editor.FlightBuild.BuildChallengeLinux` | `RescueMission/FlightChallenge/Linux/AirBridge.x86_64` |
| 솔개마을 Linux PC | `AirBridge/Rescue Mission/Build Linux demo` | `AirBridge.Editor.FlightBuild.BuildRescueLinux` | `RescueMission/Linux/AirBridge.x86_64` |
| 솔개마을 Quest | `AirBridge/Rescue Mission/Build Quest APK` | `AirBridge.Editor.FlightBuild.BuildRescueAndroid` | `RescueMission/Android/AirBridgeRescueMission.apk` |
| 독립 비행 Quest | `AirBridge/Part 2/Build Quest APK` | `AirBridge.Editor.FlightBuild.BuildAndroid` | `Part2/Android/AirBridgePart2.apk` |
| 관측 지도 Quest | `AirBridge/Build/Gangwon Map Quest APK` | `AirBridge.Editor.GangwonMapSetup.BuildAndroid` | `Gangwon/Android/AirBridgeGangwon.apk` |
| 기본 도형 Android / Linux | `AirBridge/Build/Android Quest APK` / `AirBridge/Build/Linux Desktop` | `AirBridge.Editor.WorkflowDemoSetup.BuildAndroid` / `BuildLinux` | `Android/AirBridgeDemo.apk` / `Linux/AirBridgeDemo.x86_64` |

솔개마을 빌드는 `RescueMission` 한 씬을 포함합니다. 독립 비행과 관측 지도는 각 루트와 인제 타일 16개, 기본 도형은 `WorkflowDemo`만 포함합니다. 저장된 씬의 Play를 끄고 기존 Editor 메뉴에서 빌드합니다. 플랫폼 전환이 필요하면 재임포트를 기다립니다. 에이전트는 열린 Editor에서 같은 빌드 메서드를 실행하고, 빌드 성공과 APK 해시를 확인한 뒤 설치합니다.

다음 배치 명령은 **저장하고 닫은 프로젝트** 또는 **독립된 작업 사본**에서 사용합니다. 같은 폴더에 두 번째 Editor를 띄우지 않습니다. 전체 Play Mode 검사는 실시간 Tutorial 네 개를 포함하므로 제한 시간을 넉넉히 둡니다. 미커밋 변경을 시험할 때만 빌드 명령에 `--allow-dirty-build`를 추가합니다. 이전 Linux 데모를 보관하려면 Unity CLI의 `--output`으로 별도 폴더의 실행 파일 경로를 지정하세요. 다음은 `-buildOutput`을 전달하는 CLI에서 사용하는 예시입니다.

```bash
unity build . --target StandaloneLinux64 --execute-method AirBridge.Editor.FlightBuild.BuildChallengeLinux --output "$PWD/Artifacts/Builds/RescueMission/LocalReview/Linux/AirBridge.x86_64" --timeout 1200 --no-tail --json
```

```bash
mkdir -p Artifacts/TestResults Artifacts/Logs
unity test . --mode PlayMode --output Artifacts/TestResults/playmode.xml --timeout 3600 --json
unity build . --target Android --execute-method AirBridge.Editor.FlightBuild.BuildRescueAndroid --log-file Artifacts/Logs/build-rescue-android.log --no-tail --timeout 1200 --json
```

### 솔개마을 PR 검증

새 사본에서 조작·비행·두 배송과 양쪽 HUD를 대조하려면 변경 사항을 저장하고 해당 사본의 Editor를 닫은 뒤 저장소 루트에서 실행합니다. Quest 입력은 모의 입력입니다. 이 필터는 21단계의 UI 배치를 검사하며 처음부터 끝까지 실시간으로 조종하는 Tutorial 네 개는 제외합니다.

```bash
mkdir -p Artifacts/TestResults
unity test . --mode PlayMode --filter 'AirBridge.Tests.Challenge;AirBridge.Tests.MountainMissionTests;AirBridge.Tests.TrainingNavigationTests;AirBridge.Tests.SolgaePresentationTests;AirBridge.Tests.PreflightTests.WoodlandRespectsSolgaeFlightAndVillage;AirBridge.Tests.PreflightTests.LensSamplesOnceForBothEyesAndClearsAfterRain' --output Artifacts/TestResults/solgae.xml --timeout 1800 --json
```

비행 게임만 검사하려면 위 필터를 `AirBridge.Tests.Challenge`로 바꿉니다. `--json` 뒤에 `-- -challengeCapture`를 추가하면 PC와 모의 Touch의 주요 장면을 `Artifacts/Diagnostics/challenge/`에 1920×1080 JPEG로 저장합니다. 환경 변수 `AIRBRIDGE_CAPTURE_DIR`로 저장 폴더를 바꿀 수 있습니다. 모의 Touch의 녹화 구도는 기존 영상에서 추정한 값이며 양안 가독성과 착용감은 별도로 확인합니다. 테스트는 임시 기록 키를 사용합니다.

### Quest 반복 빌드

같은 Android 작업 경로와 출력 폴더를 재사용하면 Unity가 이전 빌드와 비교해 바뀐 부분을 처리합니다. 원본 Editor를 계속 쓰면서 배치 빌드가 필요할 때는 별도 Android 작업 사본 하나를 유지합니다.

- 사본의 Editor를 닫고 `Assets/`와 모든 `.meta`, `Packages/`, `ProjectSettings/`를 검토할 버전과 맞춥니다. 옮기거나 삭제한 파일도 대조하고, 사본에만 있는 작업은 먼저 보존합니다.
- 사본의 `Library/`는 해당 경로에서 Unity가 생성한 상태로 유지합니다. 다른 프로젝트의 캐시를 덮어쓰거나 원본과 공유하지 않습니다. 새 팀원 환경을 검증할 때는 별도의 깨끗한 사본을 사용합니다.
- 소스 일부만 바뀌어도 기기에서 시험하려면 새 APK가 필요합니다. 설치 시 앱 데이터를 지우는 절차와 빌드 캐시는 독립적입니다. [빌드 시간 비교](workflow-profiling.md#quest-빌드-비교) · [Unity 6.3 캐시 안내](https://docs.unity3d.com/6000.3/Documentation/Manual/build-cache-location-reference.html)

Linux에서는 Bash와 `rsync`가 있으면 [작업 사본 동기화 도구](../../tools/workflow/sync_quest.sh)를 저장소 루트에서 실행할 수 있습니다. 이미 Android 빌드에 쓴 사본이 있다면 그 경로를 유지합니다. 아래 경로는 새로 시작할 때의 예시입니다. PC와 Android 빌드를 같은 사본에서 번갈아 실행하면 플랫폼 재임포트가 발생할 수 있습니다.

```bash
QUEST_COPY=Artifacts/Quest/project
bash tools/workflow/sync_quest.sh "$QUEST_COPY"
```

삭제·덮어쓰기 목록을 확인한 뒤 같은 셸에서 적용합니다. 동기화에 성공해야 빌드를 시작합니다.

```bash
bash tools/workflow/sync_quest.sh "$QUEST_COPY" --apply &&
  unity build "$QUEST_COPY" --target Android --execute-method AirBridge.Editor.FlightBuild.BuildRescueAndroid --allow-dirty-build --no-tail --timeout 1800 --json
```

- 전용 사본은 `Artifacts/…/project`에 둡니다. Git 작업 트리, 잠긴 사본, 입력 트리 안의 링크는 허용하지 않습니다. 적용 시 세 폴더의 파일 내용을 체크섬으로 비교하고 사본에서 교체·삭제한 파일은 `Artifacts/Diagnostics/quest-backup-*/`에 보관합니다. 사본에만 둔 Editor 스크립트도 대상입니다. 필요한 경우 별도로 검토해 복원하고 빌드 기록에 명시합니다.
- 빌드에 성공한 뒤 **사본 안의** `Artifacts/Builds/RescueMission/Android/AirBridgeRescueMission.apk`를 사용합니다. 실제 설치할 파일을 버전별로 보관하고 아래 절차에 따라 해시와 실행 씬을 확인합니다. 이전 출력이 남아 있을 수 있으니 빌드 실패 시에는 설치하지 않습니다.

### Windows 보관본

[수업에서 요청한 보관본](evaluation.md#두-실행본의-용도)은 헤드셋 없이 실행하는 Windows 빌드입니다. [프로젝트 빌드 메뉴](../../Assets/_AirBridge/Editor/FlightBuild.cs)는 Linux와 Android를 지원하므로 Windows에서는 아래 절차를 사용합니다. **Windows에서의 실행은 아직 검증하지 않았습니다.**

1. 팀에서 정한 APK와 같은 버전의 소스·에셋으로 시작합니다. [빌드 기록](status.md#device-artifact-provenance)에서 검증한 대상을 확인하고, APK를 만든 뒤 추가된 변경이 있다면 두 플랫폼에서 다시 확인할 범위를 기록합니다.
2. Unity **6000.3.24f1**에서 **File → Build Profiles**를 열고 Windows용 프로필을 만듭니다. 일반 PC용으로는 x86-64를 권장합니다. 이 프로필에서 **Add Settings → Scene List**를 추가하고 [RescueMission.unity](../../Assets/_AirBridge/Scenes/RescueMission.unity)만 활성화합니다. [공용 씬 목록](../../ProjectSettings/EditorBuildSettings.asset)의 첫 씬은 초기 실험용 `WorkflowDemo`입니다. 공용 순서는 유지하세요. [Unity의 프로필별 씬 목록](https://docs.unity.com/en-us/engine/6000.3/manual/building-and-publishing/build-settings/build-profile-scene-list)
3. 프로필을 활성화하고 빈 출력 폴더에 **Build**합니다. 예를 들어 `Artifacts/Builds/RescueMission/Windows/`에 만든 `AirBridge.exe`, `AirBridge_Data/`, `UnityPlayer.dll`과 함께 생성된 런타임 파일을 원래 구조대로 USB에 복사합니다. `DoNotShip` 디버그 자료는 제외합니다. [Unity Windows 실행 파일 구성](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/windows/standalone-binaries)
4. 다른 Windows PC에서 USB 사본을 로컬로 복사한 뒤 헤드셋 없이 실행합니다. **Solgae Village** 메뉴, 마우스 선택, 전화 음성, 적재, 이륙·제동·착륙과 재시도를 확인합니다. 버전·실행 환경·결과를 기록합니다. 예비 프로젝트에는 `Assets/`와 모든 `.meta`, `Packages/`, `ProjectSettings/`를 포함하고 캐시·계정·서명 키는 제외합니다.

### PC 데모 실행

PC 데모를 인계할 때는 독립 실행 빌드를 전체화면으로 엽니다. 아래는 [Flight Challenge Linux 빌드](#자동-테스트와-빌드)를 저장소 루트에서 실행하는 예시입니다. 검증용 빌드를 따로 보관했다면 [Flight Challenge 검증 기록](status.md#flight-challenge)에서 해당 실행 파일을 선택합니다. 새로 clone한 환경에서는 먼저 Linux 빌드를 만듭니다.

```bash
./Artifacts/Builds/RescueMission/FlightChallenge/Linux/AirBridge.x86_64 -screen-fullscreen 1
```

Ubuntu에서 에이전트가 실행을 맡으면 터미널이 닫혀도 데모가 유지되도록 로그인한 사용자의 세션에서 `systemd-run --user --collect --property=Type=exec` 뒤에 실행 파일의 절대 경로와 옵션을 붙입니다. 사용자 서비스에서 데스크톱에 접근할 수 있는지 확인하고, 기존 데모를 플레이 중이면 종료를 기다립니다.

전체화면을 사용할 수 없으면 `-screen-fullscreen 0 -screen-width 1920 -screen-height 1080`으로 FHD 창을 엽니다. 인계 전에는 실제 화면 모드와 시작 화면을 확인합니다. Linux에서는 `Alt+F4`로 데모를 닫을 수 있습니다.

다른 Linux 노트북에 전달할 때는 실행 파일, `AirBridge_Data/`와 같은 폴더의 라이브러리를 함께 복사합니다. 이름이 `_DoNotShip`으로 끝나는 폴더는 로컬 진단 자료입니다.

## Quest 검증 시점과 연결

일상 개발은 노트북에서 진행합니다. 주요 XR·입력·그래픽·임무 통합 변경, 최종 시연 전에는 실제 Quest로 검증합니다. AirBridge는 Quest에서 직접 실행되는 Android/OpenXR 앱입니다. **착용자가 자유롭게 고개를 돌릴 수 있도록 플레이 전에 USB 케이블을 분리합니다.**

1. **새 빌드를 설치할 때 연결합니다.** 에이전트가 연결을 요청하면 팀원이 데이터 USB 케이블을 꽂고, 헤드셋에 안내가 뜨면 **USB 디버깅**을 허용합니다. 개발자 모드는 휴대폰의 Meta Horizon 앱에서 확인합니다. 휴대폰 페어링이나 파일 접근은 별도 절차입니다. 검토할 버전이 이미 설치되어 있고 점검할 항목이 없다면 헤드셋에서 앱을 바로 열면 됩니다.
2. **설치와 확인이 끝날 때까지 기다립니다.** 에이전트는 `adb devices -l`에서 대상 헤드셋이 `device`인지 확인하고 APK 해시를 [빌드별 기록](status.md#device-artifact-provenance)과 대조합니다. 업로드 요청 시 기존 AirBridge 앱이 있으면 종료하고 앱 데이터와 함께 제거합니다. 이어 새 APK를 설치하고 설치본의 해시를 확인한 뒤 실행합니다. Android 데모들은 앱 ID와 표시 이름을 공유합니다.
3. **시연 전에 케이블을 뺍니다.** 에이전트의 설치 확인 안내를 받은 뒤 케이블을 분리합니다. Quest의 **Solgae Village** 패널에서 오른손 트리거로 선택하거나 왼쪽 **X**로 임무를 시작합니다. 다시 열려면 **라이브러리 → 알 수 없는 출처 → AirBridge Workflow Demo**로 이동합니다. 플레이는 오프라인에서도 가능하며 노트북 관람에는 [브라우저 캐스트](#노트북에서-무선으로-관람하기)를 사용합니다.
4. **시연 뒤에는 헤드셋에서 앱을 종료합니다.** 로그 수집이나 다음 APK 설치가 필요해 에이전트가 다시 요청할 때 케이블을 연결합니다.

터미널에서 `adb`를 찾을 수 없으면 Unity Preferences의 **External Tools → Android SDK** 경로 아래 `platform-tools/adb`를 사용합니다. Windows 실행 파일은 `adb.exe`입니다. 상태가 `unauthorized`이면 팀원이 헤드셋 안에서 USB 디버깅을 승인합니다.

예시의 APK 경로는 기본 빌드 출력입니다. 설치 과정은 기존 AirBridge 앱과 앱 데이터를 제거하므로 대상 기기와 파일을 먼저 확인하세요. 팀에서 특정 빌드를 검토할 때는 받은 APK의 경로를 `AIRBRIDGE_APK`에 넣고, Linux의 `sha256sum` 또는 macOS의 `shasum -a 256`으로 [빌드별 기록](status.md#device-artifact-provenance)의 해시와 비교한 뒤 실행합니다.

```bash
AIRBRIDGE_ADB="/path/to/Android/SDK/platform-tools/adb"
AIRBRIDGE_APK="Artifacts/Builds/RescueMission/Android/AirBridgeRescueMission.apk"
AIRBRIDGE_PACKAGE="edu.snu.airbridge.workflowdemo"
"$AIRBRIDGE_ADB" devices -l
if command -v sha256sum >/dev/null; then
  local_hash=$(sha256sum "$AIRBRIDGE_APK" | awk '{print $1}')
else
  local_hash=$(shasum -a 256 "$AIRBRIDGE_APK" | awk '{print $1}')
fi
printf '%s\n' "$local_hash"
```

대상 헤드셋과 해시를 확인한 뒤 같은 셸에서 **기존 앱과 데이터를 지우고 교체**합니다. 새로 만든 APK는 이번에 계산한 해시를 검증 기록에 남깁니다.

```bash
(
  set -e
  test -f "$AIRBRIDGE_APK"
  test -n "$local_hash"
  if "$AIRBRIDGE_ADB" -d shell pm path "$AIRBRIDGE_PACKAGE" | grep -q '^package:'; then
    "$AIRBRIDGE_ADB" -d shell am force-stop "$AIRBRIDGE_PACKAGE"
    "$AIRBRIDGE_ADB" -d uninstall "$AIRBRIDGE_PACKAGE"
  fi
  "$AIRBRIDGE_ADB" -d install "$AIRBRIDGE_APK"
  installed=$("$AIRBRIDGE_ADB" -d shell pm path "$AIRBRIDGE_PACKAGE" | tr -d '\r' | sed -n 's/^package:\(.*\/base\.apk\)$/\1/p')
  test -n "$installed"
  device_hash=$("$AIRBRIDGE_ADB" -d shell sha256sum "$installed" | awk '{print $1}')
  test "$local_hash" = "$device_hash"
  "$AIRBRIDGE_ADB" -d shell am start -W -n "$AIRBRIDGE_PACKAGE/com.unity3d.player.UnityPlayerGameActivity"
)
```

`-d`는 USB 기기 한 대를 선택합니다. 여러 대면 대상 기기의 로컬 식별자로 `-s`를 사용합니다. 설치도 무선으로 하려면 같은 네트워크에서 Wi‑Fi ADB를 연결할 수 있습니다. [Meta Wi‑Fi ADB 안내](https://developers.meta.com/vr/documentation/native/android/ts-adb/#connect-adb-via-wi-fi)

디버깅 연결이 있는 상태에서 앱을 종료할 때는 다음 명령을 사용합니다.

```bash
"$AIRBRIDGE_ADB" -d shell am force-stop edu.snu.airbridge.workflowdemo
```

연결 상태가 `device`이면 절전 중에도 ADB가 응답할 수 있습니다. 팀 기기에서는 이 상태에서 APK를 설치하고 앱을 실행해 OpenXR 포커스까지 확인했습니다. 화면이 계속 꺼져 있으면 착용하거나 전원 버튼을 짧게 누르고, 경계·잠금·USB 승인 메시지가 뜨면 헤드셋에서 처리합니다. 오래 벗어 두어야 하는 시연에서는 **설정 → 전원 → 자동 절전** 시간을 조정할 수 있습니다. [Meta의 앱 일시정지·복귀 설명](https://developers.meta.com/vr/documentation/unity/unity-lifecycle/)

**다음 Quest 3 시연 시 사용자에게 피드백을 요청할 항목**

- 운용센터에서 한 걸음 옆으로 이동한 뒤 Smooth로 약하게·강하게 돌려 봅니다. 머리가 옆으로 끌리거나 어지럽지 않은지, Snap 30°가 더 편한지 묻습니다.
- 두 마당에서 수령을 기다리며 손을 높였다 낮춥니다. 흙에 가려진 부분만 반투명해지는지, 양쪽 눈에서 버튼과 지면 경계가 편안하게 보이는지 묻습니다. 첫 재이륙 전 HUD와 양손도 확인합니다.
- 기본값으로 연습을 끝내거나 건너뛰면 도식이 사라지는지 확인합니다. **Auto**에서 3D Touch와 도식이 교대하는지, 그립을 가볍게 쥘 때와 누를 때 밝기가 다른지 확인합니다. 정면을 보며 연습·본 비행의 HDG와 남은 시간을 읽어 봅니다.
- **Input overlay → Always**로 녹화한 가로 16:9 파일을 재생합니다. Tutorial과 본 비행에서 좌하단 도식이 잘리거나 자막·중앙 조종기를 가리는지 묻습니다. 헤드셋 안에서 본 위치와 실제 녹화 구도를 구분합니다.

검토자는 바뀐 동작부터 확인하고 지령·적재·조종석·비행·수령이 이어지는지 확인합니다. 조작을 바꿨다면 PC와 Quest의 대응 입력, 1·3인칭, 실패 후 재시도와 완료 후 재시작을 비교합니다. 독립 비행은 병원 출발·양 스틱·정밀 비행과 제동·링 접촉, 관측 지도는 고개 추적·타일 교체를 확인합니다. 사용한 커밋이나 APK 해시와 기기 모델을 기록하고 **자동 시작 확인과 직접 플레이한 범위**를 구분합니다. 프레임 시간과 메모리는 측정값으로 남깁니다. [검증 기록](status.md#validation)

### Quest에서 실제 방이 보일 때

헤드셋에도 실제 방이 보이면 Quest의 패스스루 상태를 확인합니다. 안전 경계 가까이 가거나 공간을 다시 인식할 때 패스스루가 나올 수 있습니다. 켜 둔 두 번 탭 제스처도 패스스루를 전환합니다. [Meta 패스스루 안내](https://www.meta.com/help/quest/617966963105359/) · [경계 설정](https://www.meta.com/help/quest/463504908043519/)

시연할 위치에서 헤드셋을 착용하고 **빠른 설정 → 경계(Boundary)**에서 바닥과 안전 구역을 확인합니다. 움직일 공간이 충분하면 Roomscale을, 제자리에서 조종하면 그 위치를 중심으로 Stationary를 설정합니다. 경계 안내를 마치고 AirBridge로 돌아갑니다. 다시 나타나면 시각, 임무 단계, 전체 전환인지 일부 겹침인지, 당시 경계나 추적 안내를 기록합니다.

### Quest 시연 화면과 녹화

#### 노트북에서 무선으로 관람하기

공식 브라우저 캐스트는 별도 프로그램 설치 없이 쓸 수 있습니다. 팀의 Linux 노트북에서는 Quest가 **1280 × 720, 30fps**로 송신했고 팀원이 브라우저에서 영상을 확인했습니다. 이 값은 한 세션의 실측값입니다. Meta의 웹 캐스트 안내에는 1080p 고정 설정이 명시되어 있지 않습니다. [팀 검증 기록](status.md#validation) · [Meta 웹 캐스트 안내](https://www.meta.com/help/quest/192719842695017/)

1. **노트북 담당자**는 Quest와 같은 Wi‑Fi에 연결하고 헤드셋과 같은 Meta 계정으로 로그인합니다. [공식 캐스트 페이지](https://horizon.meta.com/casting)
2. **헤드셋 착용자**는 오른쪽 Meta 버튼 → 상단 상태 표시줄 → **Cast → Web → Next → Computer → Next**로 연결한 뒤 AirBridge로 돌아갑니다. 노트북에 게임 화면이 보이면 시연을 시작합니다. 관람을 끝낼 때는 헤드셋의 빠른 설정에서 **Stop casting**을 선택합니다. [Meta 연결 안내](https://www.meta.com/help/quest/192719842695017/)

발표 전에는 실제 강의실 Wi‑Fi에서 뒷자리 관람자가 고도와 남은 비행 시간을 읽을 수 있는지, 고개를 돌릴 때 화면이 끊기거나 늦는지 확인합니다. 영상 영역이 검으면 헤드셋이 깨어 있는지와 전송 대상을 먼저 확인하고, 다른 화면 캡처나 녹화가 실행 중이면 종료한 뒤 다시 연결합니다. [Meta 캐스트 문제 해결](https://www.meta.com/help/quest/214966974548157/)

#### Windows·macOS에서 무선 시연 화질 조정하기

큰 발표 화면에서 HUD가 흐리면 **Meta VR Developer Hub(MVDH, 구 MQDH)**로 1080p 무선 시연을 리허설할 수 있습니다. 공식 데스크톱 앱은 Windows와 macOS를 지원합니다. 이 방법은 AirBridge에서 아직 실측하지 않았습니다. [MVDH 설치와 지원 환경](https://developers.meta.com/vr/documentation/unity/ts-mqdh-getting-started/)

1. 발표 컴퓨터에 MVDH를 설치합니다. 개발자 모드인 Quest를 USB로 처음 등록하고, 착용자가 헤드셋에서 USB 디버깅을 허용합니다.
2. 컴퓨터와 Quest를 같은 Wi‑Fi에 연결합니다. **Device Manager → Device Actions → ADB over Wi-Fi**를 켜고 무선 연결을 확인합니다. 케이블을 분리한 뒤 **Cast**를 선택합니다.
3. 캐스트 창의 톱니바퀴에서 **Maximum Resolution** 상한과 **Target Bitrate**를 조정합니다. 비트레이트를 높이면 압축 흔적이 줄지만 지연이 커질 수 있습니다. **Cropped (16:9)**는 화면 위아래를 잘라내므로, 실제 발표 화면에서 비행 HUD가 모두 보이는지 확인합니다. [Meta 무선 캐스트와 화질 설정](https://developers.meta.com/vr/documentation/native/android/ts-mqdh-media/)

#### 다른 관람 장비

아래 두 방법은 Meta가 지원하며, 팀의 AirBridge 시연 기록은 아직 없습니다.

| 발표 환경 | 연결 방법과 제약 |
| --- | --- |
| 영상 입력이 있는 모니터·프로젝터 | Quest 3를 DisplayPort 지원 USB‑C 케이블로 직접 연결합니다. HDMI 입력에는 액티브 DisplayPort→HDMI 어댑터나 케이블이 필요합니다. 왼쪽 눈의 평면 영상을 최대 1920 × 1080, 60fps로 출력하며 소리는 헤드셋에서 재생됩니다. [Meta 유선 디스플레이 사양](https://www.meta.com/en-gb/help/quest/1561768654489777/) |
| 휴대폰으로 소규모 검토 | 같은 Wi‑Fi와 Meta 계정으로 접속하고 휴대폰의 Bluetooth를 켭니다. Meta Horizon 앱 기기 목록에서 Quest를 선택한 뒤 **Cast**를 누릅니다. [Meta 모바일 캐스트 안내](https://www.meta.com/help/quest/192719842695017/) |

#### 제출용 영상 녹화하기

[과제 안내 4쪽](../course/project.pdf#page=4)은 Quest 자체 녹화와 Oculus Link를 이용한 Unity Game 뷰 녹화를 제시합니다. 팀은 Quest에서 시연 영상을 녹화했습니다. [발표·시연 영상](evaluation.md#프로젝트-자료)과 [분량 기준](evaluation.md#수업-기준과-일정)을 참고하세요.

제출용 권장값은 **가로 1920 × 1080, 20 Mbps**입니다. 헤드셋의 **Camera → 카메라 설정 → 동영상 화면 비율 → 가로(16:9)**를 선택합니다. **설정 더 보기 → 동영상 압축 품질**에서 **20 Mbps**를 고른 뒤 **Camera → Record video**로 녹화합니다. 파일을 옮길 때는 USB로 연결해 헤드셋에서 파일 접근을 승인하고, 노트북의 파일 탐색기에서 `Oculus/Videoshots/`를 엽니다. macOS에서는 MVDH의 File Manager를 사용할 수 있습니다. [Quest 카메라 설정](https://www.meta.com/ko-kr/help/quest/2514032915451395/) · [Meta 녹화·전송 가이드](https://developers.meta.com/vr/resources/video-capture-mr-vr/)

20 Mbps는 저장 파일에 쓰는 초당 데이터량입니다. 숲이나 빗속을 빠르게 비행할 때 압축으로 뭉개지는 부분이 줄고 파일 크기는 커집니다. 이 값을 올려도 웹 캐스트가 FHD나 20 Mbps로 바뀐다고 볼 수 없습니다. 제출 전에는 짧은 비행 구간을 녹화하고 파일을 노트북에서 재생해 HUD와 움직임을 확인합니다.

## GitHub 협업

1. 현재 작업을 보존하고 `git fetch origin`으로 최신 `main`을 확인한 뒤 한 목적의 작업 브랜치를 만듭니다. 같은 Unity 씬을 편집할 팀원끼리는 담당 범위를 먼저 맞춥니다.
2. 구현, 관련 에셋·`.meta`, 검사와 문서를 검토하고 commit한 뒤 작업 브랜치를 push합니다. **commit**은 내 작업 사본의 기록, **push**는 그 커밋을 GitHub에 공유하는 단계입니다.
3. **PR**에는 무엇을 검토할지, 어느 씬·APK에서 어떻게 확인했는지 적습니다. **merge**를 하면 변경이 `main`에 합쳐집니다. 병합 담당자가 정해져 있으면 그 사람에게 인계합니다.
4. 병합 뒤 원격 반영과 고유한 미공유 작업 유무를 확인해 완료된 원격·로컬 브랜치를 정리합니다. squash/rebase는 커밋 ID가 달라질 수 있어 실제 변경도 확인합니다. 안전 삭제가 거부되거나 다른 사람이 작업 중이면 원인을 먼저 확인합니다.

현재 PR·브랜치 상태는 Git/GitHub에서 조회합니다. `status.md`에는 다시 확인할 가치가 있는 동작·테스트와 해당 버전을 남깁니다. 각 push를 설명하는 새 커밋을 만들 필요는 없습니다.

## Git에 공유하는 것과 각자의 환경

| Git에 공유 | 로컬 또는 따로 배포 |
| --- | --- |
| 코드, 씬·프리팹, 필수 생성 에셋과 `.meta`, 공유 XR 설정 | `Library/`, `Temp/`, `Logs/`, `UserSettings/`, 개인 IDE 설정 |
| 패키지 manifest/lockfile, 필요한 `ProjectSettings/` | 개인 설치 경로·SDK, 로그인·라이선스·토큰·서명키·USB 장치 식별자 |
| 작은 가공 지도 입력, 도구, 출처·라이선스, 팀 문서 | `data/raw/`, `Artifacts/` 아래 APK·녹화·로그·측정 결과 |

파일 성격으로 판단합니다. 예를 들어 생성된 지형 메시와 `.meta`는 다른 팀원이 실행하는 데 필요하고, 로컬의 대형 원자료는 재가공할 때만 필요합니다. 큰 파일을 추가할 때는 크기·재현성·라이선스에 맞춰 Git, LFS나 외부 저장 방식을 정합니다. `.gitignore`는 이미 추적 중인 파일에 소급 적용되지 않으므로 staging 내용을 확인합니다.

## 문제 해결

| 증상 | 확인할 지점 |
| --- | --- |
| Editor 연결 없음·시간 초과 | 프로젝트 경로, Safe Mode·컴파일·재로드, 실제 잠금 소유자를 확인합니다. 루프백 서버가 열려도 CLI 연결에 실패하면 로컬 프록시·샌드박스 적용을 확인합니다. 프록시가 원인이면 해당 로컬 CLI 호출에 `--proxy-disable`을 붙입니다. |
| Play는 켜졌는데 화면·입력이 멈춤 | 같은 씬 인스턴스에서 두 번 frame 진행을 확인한 다음 Game 뷰 포커스와 대상 거리·조준을 봅니다. 임시 입력 라우팅은 복구합니다. 음성이 안 들리면 헤드셋의 미디어 볼륨도 확인합니다. |
| 같은 프로젝트가 이미 열렸다는 경고 | 기존 Editor를 사용합니다. `fuser -v Temp/UnityLockfile` 또는 `lsof Temp/UnityLockfile`로 소유자를 확인하고, 저장 여부를 확인한 뒤 필요한 Editor만 정상 종료합니다. |
| 첫 임포트·배치 빌드가 느리거나 종료 | SDK 모듈과 첫 오류, 디스크·메모리를 확인합니다. RAM 디스크 위의 새 Android 캐시는 수 GiB가 될 수 있습니다. worktree는 별도 디스크 캐시를 쓰고 다른 프로젝트의 `Library/`를 공유하지 않습니다. 그래픽·오디오를 끈 배치 성공은 렌더·음향 검증과 구분합니다. |
| USB 장치는 보이는데 ADB는 비어 있음 | 헤드셋을 깨운 뒤 디버깅 인터페이스·승인·서버 백엔드를 확인합니다. 이 팀의 Linux 호스트에서는 ADB 36.0.0의 `ADB_LIBUSB=0` native 백엔드로 해결했습니다. 서버 재시작은 다른 기기·전송 상태를 확인한 뒤 로컬에서만 적용합니다. |
| 자동화 도구와 pinned Pipeline 응답이 다름 | 설치된 명령·버전과 실제 응답을 확인하고 지원되는 `unity command`를 사용합니다. 팀 공통 핀 변경이나 프로젝트 재생성은 별도 변경으로 논의합니다. |

오류 보고에는 실패 단계와 관련 메시지만 담습니다. 계정이나 기기 정보가 포함될 수 있는 원본 로그는 로컬에 보관합니다.
