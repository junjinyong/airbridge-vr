# AssetReview 모델 비교

`Assets/_AirBridge/Scenes/AssetReview.unity`는 팀이 드론·AED·주택·도로·캐릭터를 같은 축척에서 비교하는 PC 전용 씬입니다. 저장된 씬을 열고 **Play → Game 뷰 클릭**으로 시작합니다. 실제 배송을 시연할 때는 `RescueMission`을 엽니다. [씬 안내](development.md#씬과-조작)

## 실행과 조작

| 입력 | 동작 |
| --- | --- |
| 1–5 / 화면 왼쪽 선택 버튼 | 드론, AED, 주택, 도로, 캐릭터 선택 |
| 방향키, `=` / `-`, F | 카메라 회전, 확대·축소, 선택 모델에 맞추기. 확대는 숫자열의 `+`와 `=`가 함께 표시된 키를 씁니다. |
| Space | 자동 회전 켜기·끄기 |
| V | 후보 드론과 관측용 도형 드론을 각각 원래 크기로 비교 |
| G | Kenney 건물·도로를 팩 단위 1배와 10배로 비교 |
| Tab | 근접 관찰과 관측 지도 비행 전환 |

1 m 격자와 1.8 m 막대로 크기를 가늠할 수 있습니다. 관측 비행은 WASD 이동, 방향키 시야, Q/E 높이, C 시점, R 초기화입니다. 삼각형·Renderer·재질 수는 모델 간 비교용입니다. Quest의 프레임 시간과 메모리는 기기에서 별도로 측정합니다.

## 채택 결과와 적용 범위

| 에셋 | 팀이 채택한 용도와 남은 제약 |
| --- | --- |
| Innerscene 드론 | 비행 훈련의 1·3인칭 기체입니다. 원본 GLB를 OBJ/MTL로 변환했습니다. 비교 씬에서 형상·크기를 보고, 조종감과 두 키트 적재 모습은 솔개마을 비행에서 확인합니다. |
| Grab3D AED | 인제 조합형 연습에서는 배송 물품입니다. 솔개마을에서는 첫 물품을 고를 때 선반에 보이지만, 지령에 맞는 담요를 골라야 적재할 수 있습니다. 거치대와 본체가 단일 메시라 분리하려면 메시 편집이 필요합니다. |
| Kenney 주택 | 인제의 건물 배치와 충돌 범위를 잡는 데 사용합니다. [농촌 미술 작업](geodata.md#training-landscape-presentation)을 적용한 집은 농가 모델로 보입니다. 비교 씬의 주택은 512 px 팔레트와 삼각형 1,174개를 쓰며, 10배 확대·1280×720 근접 화면에서도 심한 텍스처 뭉개짐이 없었습니다. 가까이에서는 저폴리곤 윤곽이 보입니다. |
| Kenney 도로 | 직선 4개·코너 1개·교차로 1개로 이은 평면 샘플에서 접합부 5곳을 확인했습니다. 6 Renderer, 552개 삼각형, 공통 재질 1개입니다. 인제 OSM 도로에 넓게 적용하려면 경사·곡선 맞춤과 드로콜을 확인해야 합니다. [도로 설계](geodata.md#proposed-visual-road-integration) |
| Quaternius 캐릭터 | 비교 씬에는 팔을 내린 정적 자세가 있습니다. 인제 환자는 옷을 입고 누운 자세, 솔개마을 주민은 같은 원본 리그로 손짓·보행·키트 수령을 수행합니다. 수령 동작은 프로젝트에서 구현했습니다. |

리뷰할 때는 비행 높이에서의 식별과 착륙 후 근거리 외형을 각각 확인하고, 어느 씬과 크기에서 관찰했는지 남겨주세요. PC 비교 결과와 실제 기기 검증은 [status](status.md#validation)에서 구분합니다.

솔개마을의 Jersey 소와 인쇄 간판은 전시 씬에서 확인할 수 있습니다. 목장에서 근거리와 원거리 모습을 비교하고, 운용센터에서는 명판이 표면에 붙어 읽히고 앞의 물체에 가려지는지 봅니다. [솔개마을 에셋과 재생성](geodata.md#solgae-mountain-exhibition-course)

## 파일과 재현

- Unity 모델·재질과 원문 고지는 [AssetPreview](../../Assets/_AirBridge/Environment/AssetPreview/)에 있습니다. 선택한 원본의 출처·크기·해시 및 작은 드론 GLB는 [가공 입력](../../data/processed/asset-preview/)에 보관합니다. 원본 팩과 로컬 캡처는 Git에서 제외합니다.
- `tools/assets/glb_to_obj.py`는 프로젝트에서 사용한 GLB 변환기입니다. `tools/assets/BuildAssetReview.cs`는 최초 비교 씬을 만들며, `ApplyAssetReviewFeedback.cs`는 그 씬의 도로 샘플과 자세를 수정합니다. 평소에는 공유된 씬을 열면 됩니다.
- 시각 자료와 물리 컨트롤러는 서로 다른 출처입니다. [시각 에셋 고지](../../Assets/_AirBridge/Environment/AssetPreview/ThirdParty/NOTICE.md) · [물리 컨트롤러 고지](../../Assets/_AirBridge/Drone/ThirdParty/UnityDroneControl/NOTICE.md)
