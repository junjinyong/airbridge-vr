# 구조 임무 시나리오

**기본 시연**은 [119 상황실의 솔개마을 배송 지령](mountain-dispatch.md)입니다. `RescueMission`에서 산길을 비행해 담요와 밀봉 의약품을 두 곳에 배송합니다.

솔개마을 **Tutorial**은 **Flight Challenge**에서 빈 기체로 연습하면 자유비행과 점수 도전으로 이어지고, [본 임무](mountain-dispatch.md)에서 두 키트를 싣고 연습하면 실제 출격으로 이어집니다. 둘 다 전체화면입니다. 아래의 인제 연습은 별도 씬입니다.

## 별도 조합형 연습

`RescuePractice`에서는 신고자 통화와 현장 인계를 직접 진행합니다. 신고·비행·인계에서 각각 하나씩 선택하며, 한 단계만 따로 연습할 수도 있습니다.

| 추천 임무 | 신고와 적재 | 비행 | 인계 |
| --- | --- | --- | --- |
| Farmhouse AED delivery | AED 요청 | 논길 끝 농가 | 신고자에게 직접 전달 |
| Roadside supply delivery | 물품 다시 묻기 | 삼거리 옆 집 | 지정 수령인 찾기 |
| Greenhouse blanket delivery | 출발 직전 요청 변경 | 비닐하우스 옆 공터 | 지정 장소에 내려놓기 |

- [신고 접수와 물자 적재](dispatch.md)
- [드론 비행과 착륙](flight.md)
- [현장 인계와 수령 확인](handover.md)
- [조합형 연습 씬 열기와 조작](../development.md#조합형-연습)

## 조합형 연습 변경

조합형 연습의 선택지·대사·추천 임무는 [Unity 데이터 폴더](../../../Assets/_AirBridge/Mission/Resources/RescueScenarios)에 있습니다. 이 폴더의 `Audio/`에는 [솔개마을 시연용 Kokoro 음성](mountain-dispatch.md#구현과-교체)도 있으므로 변경할 연습의 ID를 먼저 확인하세요.

인제 음성은 `flite` 필터가 포함된 FFmpeg로 합성합니다. 예를 들어 AED 신고를 바꿀 때는 `Dispatch/01-aed.json`의 `opening`을 수정하고 같은 영어 대사를 작업 폴더의 `line.txt`에 넣습니다. 그 폴더에서 아래 명령을 실행하고 결과를 들어 본 뒤 `Audio/dispatch-aed.wav`를 교체합니다. 기존 파일 이름과 `.meta`는 유지하세요.

```bash
ffmpeg -f lavfi -i flite=textfile=line.txt:voice=slt \
  -af highpass=f=280,lowpass=f=3100,volume=1.25 -ar 16000 -ac 1 dispatch-aed.wav
```

- **Dispatch/**의 파일 하나는 신고 한 종류입니다. `cargo`는 씬의 물품 ID, `quantity`는 요구 수량입니다. 추가 질문이 있으면 `question`과 `followup`을 함께 넣습니다.
- **Flight/**의 `id`는 `Part2Flight` 씬의 도착지 ID와 같아야 합니다. 비행과 인계에서 `opening`은 전화로 듣는 대사이고 `clue`는 해당 단계의 HUD 안내입니다. 새 지점을 넣을 때는 [지형 맞춤 절차](../geodata.md#flight-site-grounding)와 조종·충돌 검증을 거칩니다.
- **Handover/**는 기존 상호작용 방식 `Caller`, `Receiver`, `Table` 중 하나를 지정합니다. 신고 음성은 선택된 신고 → 경로 → 인계 대사를 순서대로 재생합니다. 경로나 수령인을 신고 대사에 고정하면 다른 조합에서도 같은 장소나 사람이 안내될 수 있습니다.
- **Audio/**의 음성 파일은 `dispatch-ID.wav`, `dispatch-ID-followup.wav`, `flight-ID.wav`, `handover-ID.wav` 규칙을 따릅니다. **Presets.json**은 각 단계의 ID를 조합합니다. 목록의 순서는 각 디렉터리의 파일 이름 순서입니다.

목표는 요청 확인·안전 착륙·수령 확인을 연습하는 것입니다. 의료 처치와 가상 환자의 결과를 추가할 경우 검토된 자료와 팀 승인을 사용합니다.
