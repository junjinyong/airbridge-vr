# 개발 feedback loop 시간 측정

**요청 → 구현·검증 → 데모 인계**에 걸린 시간을 [profile_feedback.py](../../tools/workflow/profile_feedback.py)로 측정합니다. 이 도구는 명령 시간과 작업 단계별 시각을 기록하고 로컬 세션을 요약합니다. [기능·기기 검증 결과](status.md) · [Editor 절차](development.md)

## 측정 기준과 한계

- 작업 범위, 시작/종료 경계, 캐시·기기 대기·중단/재개 조건을 함께 적습니다. 요청→응답과 첫 계측→인계는 다른 값입니다. 작은 입력 기능, 새 씬/에셋 도입, 새 캐시 Android 빌드를 같은 속도 benchmark로 비교하지 않습니다.
- 활동 라벨은 그때 수행한 일의 맥락입니다. 모델 작성·판단, 도구·권한 검토·전송·대기가 섞이며 순수 추론/CPU/서버 대기 비용을 분리한 계측이 아닙니다. 미분류 시간을 숨기거나 임의로 원인에 배정하지 않습니다.
- 겹친 구간은 합산하지 않습니다. 권한 검토가 이미 도구 구간 안에 있으면 다시 더하지 않습니다. 타임스탬프/파일 수정 시각만으로 원인을 확정하지 않습니다.
- async 테스트 명령은 **제출 시간**, 결과의 duration은 **검사 실행 시간**입니다. `unity open` 명령 종료는 Editor 준비 완료가 아닙니다. 연결·컴파일·실제 Play를 별도로 확인합니다.
- 첫 렌더·native XR 시작과 사용 가능한 데모를 구분합니다. 주요 동작·성공/실패·재시작 확인 범위, 최초 사용 가능 시점과 최종 인계를 기록합니다. 인계 뒤 인간 테스트 대기 시간도 따로 둡니다.

## 명령 실행 시간 기록

저장소 루트에서 작업별 경로를 정합니다. `mark`는 단계가 바뀐 UTC 시각을, `run`은 주요 명령의 시작·종료 시각과 단조 시계로 잰 소요 시간, 종료 코드를 기록합니다. 아래 명령은 **각 시점에 따로** 실행합니다. 재시도와 데모 준비 완료는 실제로 해당할 때만 기록하세요.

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

`my-cycle`은 작업마다 바꿉니다. 단계와 재시도 사유는 영문·숫자·점·밑줄·하이픈으로 짧게 쓰고 비밀정보를 넣지 않습니다. `run`의 단계는 최대 60자, `mark`의 단계와 사유는 각각 최대 80자입니다. 문서만 변경했으면 링크·명령·기존 증거를 확인합니다. 소스와 환경이 그대로면 통과한 검사를 재실행할 필요가 없습니다.

`mark`와 `run`의 기본 경로는 `Artifacts/Diagnostics/feedback-timing.jsonl`입니다. `run`은 자식 명령이 끝날 때까지를 재고 명령 인자·출력을 타이밍 파일에 복사하지 않습니다. 자식 명령의 화면 출력은 가리지 않으며 권한과 Editor 조율 의무도 같습니다. 강제 종료라면 종료 이벤트가 없을 수 있습니다. 종료 보고에는 측정 경계·총 소요·가장 긴 관찰 구간·재시도·미분류/압축·최초 데모와 인계 차이를 적습니다.

## 다시 분석하기

`analyse`에는 Codex가 기록한 **주 세션 JSONL 하나**를 지정합니다. 앞에서 직접 만든 `phases.jsonl`과 `commands.jsonl`은 단계별 대조에 사용합니다. 분석에는 Python 표준 라이브러리만 필요합니다. 로컬 로그 형식이 달라지면 지원 여부부터 확인합니다.

```bash
AIRBRIDGE_SESSION_LOG="/path/to/selected-session.jsonl"
python3 tools/workflow/profile_feedback.py analyse "$AIRBRIDGE_SESSION_LOG" \
  --since 2026-11-19T19:00:00Z --until 2026-11-19T19:22:00Z \
  --output Artifacts/Diagnostics/feedback-profile.json
```

날짜는 예시입니다. UTC **작업 시작 시각**이 `--since` 이상, `--until` 미만인 완료 작업만 집계합니다. 범위 안에서 시작해 종료 시각 이후에 끝난 작업도 전체 시간이 들어갑니다. 진행 중인 작업과 하위 에이전트 세션은 자동으로 합산하지 않습니다. 출력에서 도구 구간(`recorded_tool_active_s`), 도구와 겹치지 않는 문맥 압축(`context_only_s`), 미분류 시간(`unattributed_s`)을 구분합니다. 원시 대화·reasoning·명령 인자와 출력·인증정보·개인 설정은 로컬에 두고 시각·기간·고정된 분류만 공유합니다.

### Codex 응답 재시도 기록

프로파일링 중 모델 응답 지연이 있었다면 인계 전에 해당 작업의 재시도 기록을 `Artifacts/Diagnostics/<작업>/`에 저장합니다. 로컬 진단 로그는 보관 한도 때문에 이후 조회에서 사라질 수 있습니다. 작업 시작 시각을 사용하며 실행 중인 턴에서도 저장할 수 있습니다.

```bash
python3 tools/workflow/profile_feedback.py snapshot-retries "$AIRBRIDGE_SESSION_LOG" \
  --client-log ~/.codex/logs_2.sqlite --since 2026-11-26T11:26:06Z \
  --output Artifacts/Diagnostics/my-cycle/client-retries.json
```

세션과 SQLite 파일은 해당 환경의 실제 경로를 사용합니다. 도구는 SQLite를 읽기 전용으로 열고 선택한 세션의 시각·정해진 사유·예정 대기만 저장합니다. 로그 앞부분이 사라졌으면 기록 0건으로 재시도가 없었다고 판단할 수 없습니다. 스트림 타임아웃까지 걸린 시간은 예정 대기 집계에 포함되지 않습니다. 가능한 경우 요청·타임아웃 시각을 맞춰 측정합니다. 도구·재시도 구간이 겹치는 부분은 한 번만 셉니다.

## Quest 빌드 비교

같은 노트북에서 측정한 Android 빌드 명령 시간입니다. 처음부터 설치까지의 시간과 구분합니다. 재임포트 수는 Editor의 첫 `Asset Pipeline Refresh` 중 실제 임포트 수입니다.

| HUD 변경 | 작업 사본 | 재임포트 | ARM64 컴파일 작업 | 빌드 |
| --- | --- | ---: | ---: | ---: |
| 비행 계기 추가 | 기존 Android 경로 재사용 | 1 | 8 | 61초 |
| 수평계 기수 정렬 | 같은 경로 재사용 | 1 | 38 | 66초 |
| SpacingHud | 새 경로에 일부 캐시 복사 | 3,223 | 270 | 408초 |
| FramingHud | 새 경로에 일부 캐시 복사, 논리 CPU 8개로 제한 | 3,223 | 270 | 551초 |
| TutorialHud 첫 시도 | 기존 Android 경로, 논리 CPU 16개 | 79 | 변환 중 종료 | 56.7초 |
| TutorialHud 재시도 | 같은 경로, .NET 병렬도 3 | 0 | 142 | 61.6초 |

FramingHud의 첫 갱신 131초에는 스크립트 후처리 설정(`ILPP-Configuration`) 60초가 포함됩니다. Android 스크립트 처리에도 같은 단계가 60초 더 걸렸습니다. 마지막 네이티브 빌드 구간은 직전 114초에서 219초로 늘었습니다. 앱 교체·실행은 별도로 약 6초였습니다. 변경 내용과 시스템 부하가 달라 CPU 제한만으로 시간 차이를 설명할 수는 없습니다. 후처리 대기 원인도 확정되지 않았습니다.

TutorialHud는 `Artifacts/Diagnostics/solgae-two-deliveries/project`와 그 경로의 캐시를 재사용했습니다. 두 시도 모두 Unity 워커 2개, ARM64 개발 빌드, 사본 전용 `SolgaeLocalQuestBuild.Build`의 `OptimizeSize`를 사용했습니다. 동기화 후 해당 Editor 보조 코드와 메타데이터만 복원했습니다. 새 환경에서는 [기본 빌드 메서드](development.md#quest-반복-빌드)를 사용하고 코드 생성 설정 차이를 기록합니다.

- 첫 시도는 4 GiB 스왑이 가득 차 `earlyoom`이 IL2CPP를 종료했습니다. 시스템 기록으로 확인했습니다. 재시도에는 `DOTNET_PROCESSOR_COUNT=3`을 적용했습니다. 시작 시 가용 메모리도 5.1 GiB에서 7.3 GiB로 늘어 병렬도 변경만의 효과는 분리할 수 없습니다.
- 재시도에서 긴 ILPP 대기는 보이지 않았습니다. 로그의 ILPP 완료 행은 초 단위로 0초이며 남은 Bee trace의 한 실행은 26 ms입니다. 마지막 Tundra 단계 23.9초, Gradle 11.3초였습니다. 호스트 CPU 평균 43.8%, 최대 99.9%, 평균 I/O 대기 0.75%, 최소 가용 메모리 2,301 MiB, 최대 스왑 점유 3,492 MiB였습니다.
- 첫 명령부터 성공까지 151초입니다. 실패 56.7초, 원인 확인과 재시도 준비 32.8초, 성공 61.6초를 포함합니다. APK 검증과 기기 작업은 별도입니다. 기존 앱 제거부터 설치본 해시 확인·실행까지 5.1초(설치 3.9초 포함), OpenXR 포커스 확인에 2.2초가 걸렸습니다. 빌드마다 변경 범위와 캐시가 다르므로 이 시간을 고정 예측치로 쓰지 않습니다.

근거는 `Artifacts/Diagnostics/` 아래 `solgae-hud-overlay/`, `solgae-heading-anchored-hud/`, `solgae-spacing-quest/`, `solgae-framing-quest/` 및 `quest-hud-layout/`의 명령 기록과 빌드 로그입니다. 마지막 폴더의 `build.jsonl`과 `incremental.jsonl`이 두 시도의 자원 표본입니다.

### Linux 빌드 자원 측정

[Android 사본 동기화](development.md#quest-반복-빌드)의 `--apply`가 성공한 뒤 같은 셸에서 기본 `unity build` 명령 대신 아래 예시를 실행합니다. [Linux 계측 도구](../../tools/workflow/profile_linux.py)는 약 1초마다 논리 CPU별 사용률, 호스트 전체의 I/O 대기·가용 메모리·사용 중인 Swap·누적 Swap 입출력 페이지 수를 UTC로 남깁니다. 명령 인자나 Unity 로그 내용은 계측 파일에 저장하지 않습니다.

```bash
RUN=$(mktemp -d "$PWD/Artifacts/Diagnostics/quest-run-XXXXXXXX") &&
python3 tools/workflow/profile_feedback.py run --events "$RUN/commands.jsonl" --phase android-build -- \
  env DOTNET_PROCESSOR_COUNT=3 python3 tools/workflow/profile_linux.py "$RUN/host.jsonl" \
  unity build "$QUEST_COPY" --target Android --execute-method AirBridge.Editor.FlightBuild.BuildRescueAndroid \
  --allow-dirty-build --log-file "$RUN/build.log" --no-tail --timeout 1800 --json --args="-job-worker-count 2"
```

- 메모리가 빠듯하면 위 예시처럼 해당 명령에서만 .NET 병렬도와 Unity 워커 수를 각각 조정합니다. 두 값이 네이티브 컴파일이나 Gradle까지 일괄 제한하지는 않습니다. CPU 고정은 걸지 않습니다. 첫 행 `allowed`로 실제 CPU 범위를 확인합니다. CPU별 사용률에는 다른 앱도 포함됩니다. Swap 점유량과 측정 중 실제 전송량을 구분하려면 `pswpin`, `pswpout`의 증가량에 `page_bytes`를 곱합니다.
- Editor 로그의 첫 `Imports` 중 `actual`, 완료된 `C_Android_arm64` 행 수, 마지막 Tundra 경과 시간과 `Building Gradle project` 시간을 읽습니다. `ILPP-Configuration`은 해당 빌드 시각의 `Library/Bee/*.traceevents`에서 같은 시각의 중복 이벤트를 빼고 `dur`(µs)을 확인합니다. 이전 빌드의 trace가 남을 수 있습니다. 로그와 trace는 로컬에서만 다룹니다.

## 병목을 구분할 때

- Unity 명령 사이에 긴 공백이 있으면 클라이언트 재시도와 미분류 시간을 먼저 확인합니다. 한 사례에서는 총 47분 34초 중 응답 대기와 재시도가 약 37분이었습니다.
- 착륙·충돌 같은 회귀는 해당 지점에서 먼저 재현합니다. 판정을 고친 뒤에만 실제 카메라와 두 배송을 포함한 완주 검사를 다시 실행합니다.
