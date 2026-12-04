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

| 작업과 측정 경계 | 관찰 결과 | 다음 작업에서 쓸 교훈 |
| --- | --- | --- |
| 상하 시야 추가, 요청부터 응답까지 | 10분 41초 중 도구 실행 합집합 38초, 컨텍스트 압축 약 2분 9초, 미분류 약 7분 55초 | Unity 테스트 시간만으로 설명되지 않은 부분은 미분류로 남깁니다. |
| 지형·착륙면 맞춤, 첫 계측부터 인계까지 | 41.6분 중 충돌 진단·재검사 16.6분. 패드와 지면의 접촉 순서를 추정한 수정이 실패했습니다. | 실제 패드 접촉을 작은 물리 검사로 재현한 뒤 전체 비행을 확인합니다. |
| 나무 방향·착륙 표시, 요청부터 응답까지 | 47분 34초 중 당시 클라이언트 로그로 설명된 모델 응답 대기 약 37분 10초(78%). 용량 부족 재시도와 스트림 타임아웃을 포함합니다. | 느린 작업에서는 보존 기간 안에 클라이언트 재시도를 확인합니다. 이 비율을 다른 요청에 적용할 수는 없습니다. |
| 솔개마을 안내선·주민 수령, 첫 계측부터 인계까지 | 첫 PC 동작 확인 9분 46초, 최종 인계 24분 21초. 가장 긴 기록 구간은 첫 성공 뒤 자세·안내선 보정과 검사 4분 55초였습니다. 최종 4개 Play 검사는 81.38초, 최종 Android 빌드는 64.15초였습니다. | 3D 선의 각도가 매끄러워도 조종석에서 꺾여 보일 수 있습니다. 같은 카메라에서 캡처하고 수령 순간의 손·키트 위치를 확인합니다. |

각 숫자는 해당 작업 범위와 측정 경계에서 해석합니다. 단계별 시간 안에 포함된 테스트·권한 검토·빌드 시간을 다시 더하지 않습니다. Skill 설치 전후의 속도 비교에는 같은 조건의 작업이 필요합니다. 위 표본의 로컬 근거는 `Artifacts/Diagnostics/` 아래 `workflow-bottleneck-review-20261119T090132Z/`, `terrain-site-placement/`, `rural-feedback-profile/` 및 `solgae-route-resident/timing-summary.json`에 있습니다.

## 다음 cycle에서 적용할 개선

- 시작할 때 확인 범위를 정합니다. 문서만 고치면 링크·메뉴·기존 증거를 확인하고, 사용 동작이 달라졌으면 해당 경로를 Play에서 검증합니다.
- 설치된 API와 실제 모델 축, 입력 기기나 충돌 형상을 작은 관찰로 확인해 재작업을 줄입니다. 재로드와 컴파일이 끝난 뒤 같은 Editor에서 계속합니다.
- 첫 데모 시점과 최종 인계 시점을 따로 남깁니다. 그 사이에 발견한 증상, 수정 이유와 재검사를 기록하고, 코드가 같은 상태에서 통과한 검사를 습관적으로 반복하지 않습니다.
