# 개발 feedback loop 시간 측정

이 문서는 Unity FPS가 아니라 **요청 → 구현·검증 → 데모 인계**의 개발 시간을 다룹니다. [profile_feedback.py](../../tools/workflow/profile_feedback.py)는 명령 타이밍·활동 경계·로컬 세션 요약 도구입니다. 현재 기능·기기 검증 결과는 [status](status.md), Editor 절차는 [development](development.md)가 관리합니다.

## 측정 기준과 한계

- 작업 범위, 시작/종료 경계, 캐시·기기 대기·중단/재개 조건을 함께 적습니다. 요청→응답과 첫 계측→인계는 다른 값입니다. 작은 입력 기능, 새 씬/에셋 도입, 새 캐시 Android 빌드를 같은 속도 benchmark로 비교하지 않습니다.
- 활동 라벨은 그때 수행한 일의 맥락입니다. 모델 작성·판단, 도구·권한 검토·전송·대기가 섞이며 순수 추론/CPU/서버 대기 비용을 분리한 계측이 아닙니다. 미분류 시간을 숨기거나 임의로 원인에 배정하지 않습니다.
- 겹친 구간은 합산하지 않습니다. 권한 검토가 이미 도구 구간 안에 있으면 다시 더하지 않습니다. 타임스탬프/파일 수정 시각만으로 원인을 확정하지 않습니다.
- async 테스트 명령은 **제출 시간**, 결과의 duration은 **검사 실행 시간**입니다. `unity open` 명령 종료는 Editor 준비 완료가 아닙니다. 연결·컴파일·실제 Play를 별도로 확인합니다.
- 첫 렌더·native XR 시작과 사용 가능한 데모를 구분합니다. 주요 동작·성공/실패·재시작 확인 범위, 최초 사용 가능 시점과 최종 인계를 기록합니다. 인계 뒤 인간 테스트 대기 시간도 따로 둡니다.

## 명령 실행 시간 기록

작업별 경로를 정하고 단계 전환 시 `mark`, 주요 명령에 `run`을 사용합니다. 계측만을 위한 매 호출 추가는 피하고 필요한 명령과 묶습니다. UTC 경계와 단조 시계 소요 시간을 저장하며 짧고 비밀정보 없는 라벨을 씁니다.

```bash
AIRBRIDGE_TIMING_DIR="Artifacts/Diagnostics/my-cycle"
python3 tools/workflow/profile_feedback.py mark --phase implementation --event start \
  --events "$AIRBRIDGE_TIMING_DIR/phases.jsonl"
python3 tools/workflow/profile_feedback.py run --phase compile-check \
  --events "$AIRBRIDGE_TIMING_DIR/commands.jsonl" -- \
  unity command 'script recompile_status' --project-path "$PWD"
python3 tools/workflow/profile_feedback.py mark --phase input-check --event retry \
  --reason invalid-binding-path --events "$AIRBRIDGE_TIMING_DIR/phases.jsonl"
python3 tools/workflow/profile_feedback.py mark --phase first-usable-demo --event milestone \
  --events "$AIRBRIDGE_TIMING_DIR/phases.jsonl"
python3 tools/workflow/profile_feedback.py mark --phase handoff --event end \
  --events "$AIRBRIDGE_TIMING_DIR/phases.jsonl"
```

`my-cycle`은 실제 작업 이름으로 바꿉니다. 문서/API 확인, 설계·구현, 임포트/컴파일/재연결, 진단·수정, 테스트/렌더/빌드, 문서·인계를 필요에 맞게 구분합니다. 실패→원인→수정→재검사를 연결하고 첫 렌더, 마지막 코드 수정, 사용 가능 데모, 최종 인계를 구별합니다. 호환성/검증 실패가 없고 소스가 같으면 성공한 검사를 반복하지 않습니다.

`mark`와 `run`의 기본 경로는 `Artifacts/Diagnostics/feedback-timing.jsonl`입니다. `run`은 자식 명령이 끝날 때까지를 재고 명령 인자·출력을 타이밍 파일에 복사하지 않습니다. 자식 명령의 화면 출력은 가리지 않으며 권한과 Editor 조율 의무도 같습니다. 강제 종료라면 종료 이벤트가 없을 수 있습니다. 종료 보고에는 측정 경계·총 소요·가장 긴 관찰 구간·재시도·미분류/압축·최초 데모와 인계 차이를 적습니다.

## 다시 분석하기

Python 표준 라이브러리로 선택한 **주 세션 JSONL 하나**를 분석할 수 있습니다. Editor를 실행하지 않습니다. 로컬 로그 형식은 안정적인 공개 API로 가정하지 않으며, 형식이 달라지면 지원 여부부터 확인합니다.

```bash
AIRBRIDGE_SESSION_LOG="/path/to/selected-session.jsonl"
python3 tools/workflow/profile_feedback.py analyse "$AIRBRIDGE_SESSION_LOG" \
  --since 2026-11-19T19:00:00Z --until 2026-11-19T19:22:00Z \
  --output Artifacts/Diagnostics/feedback-profile.json
```

날짜는 예시이며 UTC **작업 시작 시각** 기준 필터입니다. 실제 세션과 범위를 지정합니다. 완료 이벤트가 있는 작업과 관찰된 도구/압축 구간의 합집합을 사용하고, 누락 경계·실행 중인 기록은 한계로 표시합니다. 하위 에이전트 세션을 자동 합산하지 않습니다. 원시 대화·reasoning·명령 인자/출력·인증정보·전체 개인 설정 폴더는 공유하지 않습니다. 집계에는 시각·기간·고정된 분류만 남기고 원문은 로컬에 둡니다. OpenTelemetry 추가 수집은 아직 설정하지 않았습니다.

### Codex 응답 재시도 기록

프로파일링 중 모델 응답 지연이 있었다면 인계 전에 해당 작업의 재시도 기록을 `Artifacts/Diagnostics/<작업>/`에 저장합니다. 로컬 진단 로그는 보관 한도 때문에 이후 조회에서 사라질 수 있습니다. 작업 시작 시각을 사용하며 실행 중인 턴에서도 저장할 수 있습니다.

```bash
python3 tools/workflow/profile_feedback.py snapshot-retries "$AIRBRIDGE_SESSION_LOG" \
  --client-log ~/.codex/logs_2.sqlite --since 2026-11-26T11:26:06Z \
  --output Artifacts/Diagnostics/my-cycle/client-retries.json
```

세션과 SQLite 파일은 해당 환경의 실제 경로를 사용합니다. 도구는 SQLite를 읽기 전용으로 열고 선택한 세션의 시각·정해진 사유·예정 대기만 저장합니다. 로그 앞부분이 사라졌으면 기록 0건으로 재시도가 없었다고 판단할 수 없습니다. 스트림 타임아웃까지 걸린 시간은 예정 대기 집계에 포함되지 않습니다. 가능한 경우 요청·타임아웃 시각을 맞춰 측정합니다. 도구·재시도 구간이 겹치는 부분은 한 번만 셉니다.

## 판단에 유용한 측정 결과

서로 다른 범위/경계의 **관찰 표본**입니다. 과거 상세 타임라인·중복 요약은 Git 이력과 ignored 진단 자료에 두고, 비교에 필요한 수치와 교훈만 남깁니다.

| 작업 / 경계 | 관찰 결과 | 현재 해석 |
| --- | --- | --- |
| 상하 시야 추가, 요청→응답 (2026-11-19 재분석) | 10분 41초; 도구 합집합 38초, 압축 2분 09초, 미분류 7분 55초 | 짧은 Unity 테스트만 빨라져도 전체 시간이 같은 비율로 줄어든다는 근거는 없음 |
| 에셋 비교 데모, 요청→응답 | 28분 10초; 도구 6분 56초, 미분류 21분 14초 | 다운로드·변환·씬/UI 도입을 포함한 범위. 숫자키 첫 실패→통과 5분 09초, AED 렌더 보정 2분 04초의 재작업이 관찰됨 |
| 에셋 피드백 반영, 요청→응답 | 15분 29초; 도구 1분 17초, 미분류 14분 12초 | 입력 API/FBX 축 확인과 좁은 범위의 수정·검증이 중요. 전부 제거 가능한 낭비로 계산하지 않음 |
| Part 2 첫 PC 루프, 첫 계측→보고 준비 | 32.7분; 선택 명령 최장 28.708초, 당시 10/10 테스트 17.39초 | 물리 적응·임무·씬·HUD·충돌·환자 제작을 포함. Transform/물리 동기화, 컴파일 전 builder 실행, 환자 방향 보정이 재작업 원인 |
| 별도 worktree의 Android 빌드 명령 | 416.518초 실패 → 디스크 캐시에서 259.275초 성공 | 새 캐시가 RAM 디스크에 약 6GiB까지 증가해 복사 실패. 통상 기능 cycle과 다름; 디스크 용량·분리 캐시를 먼저 확인 |
| Part 2 Quest 통합, 첫 계측→인계 준비 | 20.4분; 설치/native XR 시작까지 17.4분 | 최초 요청은 계측보다 앞섰고 컨텍스트 재개 포함. 사용자 기본 동작 확인은 인계 후 별도 기록 |
| Part 2 지형 맞춤·회귀 확인, 첫 계측→인계 기록 | 41.6분; 설계/초기 작성 13.6분, 충돌 진단·재검사 16.6분 | 재사용 배치 도구와 경사 착륙장을 추가. 지면→패드 접촉 순서를 추정한 수정이 실패해 작은 접촉 probe 후 형상 기준 판정으로 해결; XR 테스트의 Rigidbody/카메라 동기화도 보완 |

에셋 두 작업의 자동 권한 검토는 각각 30회/149.541초, 10회/50.427초로 도구 구간에 이미 포함됐습니다. 이것만으로 전체 미분류 시간의 원인이나 개선 가능 비율을 확정할 수 없습니다.

Part 2 Quest 통합의 가장 긴 활동 구간은 `2026-11-19T19:08:01–19:15:09Z`, **427.828초**의 시각 확인·보정입니다. 카메라 초기 local pose, 지면에 가려진 HUD, 관련 테스트·렌더와 Play 재연결이 포함됩니다. Android 빌드 명령은 **134.802초**, 설치·실행 명령은 **13.580초**, 전체 테스트는 **21.91초**, 최종 관련 재검사는 **3.21초**였습니다. async 제출 약 0.8초와 테스트 실행 시간을 혼동하지 않습니다. 겹치는 구간을 더하거나 나머지를 순수 추론 시간으로 부르지 않습니다. Skill 도입 전후의 통제된 속도 비교도 아닙니다.

주요 출처는 ignored `Artifacts/Diagnostics/workflow-bottleneck-review-20261119T090132Z/`, `part2-flight-20261119T092621Z/`, `pr3-quest-20261119T180406Z/`, `part2-quest-d9ee197/`입니다(뒤 세 이름도 같은 Diagnostics 폴더 기준). 다른 clone에는 없을 수 있습니다. 수집 당시 JSON의 사용자 검증 대기 상태와 이후 확인은 [status](status.md)에서 구분합니다.

## 다음 cycle에서 적용할 개선

- 완료 범위를 먼저 정하고 관련 문서/API만 읽습니다. 큰 출력이 잘려 재조회하지 않도록 작은 섹션·요약을 선택합니다.
- 소규모 PC 변경은 영향을 받는 동작을 확인하고 바로 데모를 인계합니다. Android 빌드는 요청됐거나 변경 범위에 필요한 경우에 실행합니다. 첫 데모 전후에 추가 확인이 생기면 어떤 검증을 위해 필요한지 기록합니다.
- 설치된 입력/컴포넌트 API를 작은 probe로 확인하고, 컴파일 완료·재연결 조건을 재사용합니다. Play 직후 실패 응답은 실제 상태를 읽은 뒤 회복하며 새 Editor를 반복해서 띄우지 않습니다.
- `Camera.CopyFrom` 후 추적 카메라 local pose, 바닥 출발 HUD의 깊이 가림처럼 실제 재발 위험을 검증합니다. 임시 ticking/focus 설정은 복구합니다.
- 독립적인 조회는 묶되, 변경·컴파일·테스트 결과에 의존하는 다음 단계는 확인 후 실행합니다. async 제출 뒤에는 결과 완료를 기다립니다.
- 코드가 같으면 이미 성공한 검사나 문서·원격 조회를 반복하지 않습니다. 실질적인 기능/검증 범위 변경을 문서에 반영하고, 모든 명령·commit을 다시 설명하는 로그로 만들지 않습니다.

불명확한 구간은 다음 작업에서 더 세밀한 경계로 측정합니다. 측정 없이 추정 절감 시간을 약속하거나 검증을 생략하는 방식으로 최적화하지 않습니다.

지형 맞춤 cycle의 12/12 최종 검사는 19.08초였습니다. 전체 지연을 Unity 테스트 실행 시간으로 설명할 수 없으며, 큰 활동 구간에는 설계·작성·진단·문서 작업이 함께 있습니다. 당시 남긴 수로 겹침은 이후 [지형 시각 개선](geodata.md#training-landscape-presentation)에서 보정했습니다. 상세 단계/실패 원인/출처는 ignored `Artifacts/Diagnostics/terrain-site-placement/`에 있습니다.
