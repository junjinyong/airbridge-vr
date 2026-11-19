# Asset review / 빠른 비교 데모

도입할 에셋의 외형과 구현 부담을 확인하는 **PC 전용 실험 씬**입니다. 사용자는 이 에셋들을 활용하는 방향을 승인했으며, 현재 별도 `Part2Flight` 씬에 새 드론·주택·환자를 통합했습니다. 기존 `GangwonMap`과 이동·카메라 코드는 유지하며 같은 지도 배경을 재사용합니다. 이 비교 씬 자체에는 임무·물리 비행, XRI 집기, Quest 검증이 없습니다. Part 2 PC/Quest 비행 구현·검증은 [status](status.md)에서 구분합니다.

## 실행과 조작

Unity에서 `Assets/_AirBridge/Scenes/AssetReview.unity`를 열고 **Play → Game 뷰 클릭**합니다. 다운로드나 생성 명령을 다시 실행할 필요가 없습니다.

| 입력 | 동작 |
| --- | --- |
| 1–5 / 왼쪽 버튼 | 드론, AED, 주택, 도로, 캐릭터 선택 |
| 방향키 | 근접 관찰 카메라 회전 |
| + / - | 확대 / 축소 (+는 = 키도 가능) |
| Space | 자동 회전 시작·정지 |
| F | 선택 모델이 화면에 들어오도록 거리 재설정 |
| V | 드론 후보 / 기존 도형 드론 비교; 각각 원래 크기로 표시 |
| G | Kenney 건물·도로의 팩 단위 1배 / 10배 비교 |
| Tab | 근접 관찰 / 기존 맵 비행 전환 |

비행 중에는 WASD 이동, 방향키 시야, Q/E 높이, C 시점, R 초기화를 사용합니다. 관찰 모드를 나가면 진입 전 리그·카메라 위치와 방향으로 돌아갑니다. 비행 중 드론 외형은 기존 도형이며 후보는 관찰대에 있습니다. 1m 격자와 1.8m 높이 막대를 크기 기준으로 사용합니다.

## 빠르게 판단할 항목

각 후보에 **채택 / 수정 후 채택 / 보류** 의견과 이유를 남기면 됩니다.

- 가까이·멀리서 식별 가능한가? 색과 형태가 지도 및 다른 후보와 어울리는가?
- 크기를 조절하면 사람·물품·배송 장소에 어울리는가? Kenney의 팩 단위는 실물 건축 크기가 아닙니다.
- 필수인 인물 의상·누운 자세, AED 거치대 처리 등 추가 작업은 무엇인가? 드론 적재물이 실제로 수납된 모습은 요구하지 않습니다.
- 화면의 삼각형·Renderer·재질 수는 복잡도 참고입니다. FPS·GPU 비용·Quest 적합성 측정이 아닙니다.

## 후보와 한계

아래는 별도 AssetReview 씬의 비교 상태입니다. Part2Flight에 재사용하면서 추가한 물리 제어·환자 의상/자세와 구분합니다.

| 후보 | 선택 자료 / 한계 |
| --- | --- |
| Innerscene | 드론 하나. 원본 GLB를 OBJ/MTL로 오프라인 변환; 노멀 재계산. 적재 상호작용·프로펠러 애니메이션·비행 물리 없음 |
| Grab3D | AED와 벽걸이 거치대. 정적 메시; 실제 사용 절차를 검증한 교육 모델이 아님 |
| Kenney | Suburban building-type-a. 도로는 직선 4개 + 코너 1개 + 교차로 1개 연결 샘플로 갱신. OSM 대체·경사 대응 없음 |
| Quaternius | 무료 Standard Superhero Male. 기존 뼈로 팔을 내린 정적 자세로 갱신. 의상·현장 동작·Humanoid 리타게팅 검증 없음 |

URP Lit 미리보기 재질과 최대 1024px 텍스처 설정을 사용합니다. 원본 PBR 재질의 완전한 재현을 검증하지 않았습니다. 기본 Android 빌드 목록에는 이 씬을 추가하지 않았고 이 비교 씬의 Quest 성능·스테레오·조작·편안함을 검증하지 않았습니다. Sketchfab 물품은 접근·라이선스 확인이 미완료라 제외했습니다. 이 비교 씬에는 비행 물리 제어를 연결하지 않았지만, 별도 Part2Flight에는 `unity-drone-control`의 Kontrola3 소스를 적응한 `QuadcopterPid`가 사용됩니다. 출처는 [제어기 고지](../../Assets/_AirBridge/Drone/ThirdParty/UnityDroneControl/NOTICE.md)를 확인하세요. XRI 패키지는 도입하지 않았습니다.

## 파일과 재현

- 공유 모델·텍스처·재질·라이선스: `Assets/_AirBridge/Environment/AssetPreview/`. 그 안의 `ThirdParty/NOTICE.md`에 출처가 있습니다.
- 원본 팩의 크기·해시·출처: `data/processed/asset-preview/source-receipts.json`. 작은 드론 원본 GLB도 같은 폴더에 보관합니다.
- 나머지 원본 팩은 Git 제외 `data/raw/asset-preview/`에 보관합니다. 122MB 캐릭터 팩 전체를 Git에 넣지 않습니다.
- 제한적인 변환기는 `tools/assets/glb_to_obj.py`; 명시적인 일회 생성 도구는 `tools/assets/BuildAssetReview.cs`입니다. 공식 CLI/Pipeline의 `script run --file tools/assets/BuildAssetReview.cs --entry AirBridgeAssetReview.Build`로 생성하며 기존 비교 씬을 덮어쓰지 않습니다. 일반 실행은 저장된 씬을 엽니다.
- 실행 증거·캡처·profiling은 Git 제외 `Artifacts/Diagnostics/asset-preview-20261119T070153Z/`, `Artifacts/Captures/asset-review-*.png`에 있습니다. 다른 clone에 없어도 데모는 실행됩니다.

## 사용자 검토와 후속 확인 (2026-11-19)

- 비교 기능은 모두 정상 동작하며 개발용 UI도 적절하다는 사용자 확인을 받았습니다.
- 드론 외형은 채택됐으며 정상 비행 경로에서 기존 도형을 대체하기로 했습니다. 새 드론은 Part2Flight에 연결됐으며, 비교 씬의 관측 비행 모드는 개발용 기존 도형을 유지합니다. 실제 수납 모습은 필수가 아니며, 컨트롤러 선택·상호작용으로 적재하고 별도 인벤토리 GUI에 목록을 표시할 예정입니다. 이 적재·GUI 기능은 아직 구현하지 않았습니다.
- AED는 형태는 괜찮지만 장난감 같은 외형과 벽걸이 거치대가 과제입니다. 현재 본체 메시에는 거치대가 합쳐져 있어 단순한 자식 숨김으로 제거할 수 없습니다. 공간적으로 분리된 메시 조각이 있어 편집은 가능하지만, 휴대 가방으로 바뀌는 것은 아닙니다.
- 주택은 크기 확대를 전제로 긍정 평가입니다. 512px 팔레트 텍스처와 1,174 삼각형이며, 10배 확대·1280×720 근접 렌더에서 심한 텍스처 뭉개짐은 관찰하지 않았습니다. 저폴리곤 실루엣과 화면 가장자리 계단 현상은 남고 Quest 확인은 별도입니다.
- 도로는 전용 코너·교차로를 연결한 평면 샘플에서 5개 접합을 검사했습니다. 6 Renderer, 552 삼각형, 공통 재질 1개입니다. 렌더 비용은 Renderer/드로콜·그림자·충돌·총 배치량에도 좌우되므로 이 수치만으로 Quest 성능을 보장하지 않습니다.
- 캐릭터는 외형은 괜찮으나 의상과 자연스러운 동작이 필요합니다. 임시로 팔을 내린 자세를 저장했으며 실제 idle 애니메이션은 아닙니다. 의상이 포함된 대안으로 제작자의 [Ultimate Modular Men Pack](https://quaternius.com/packs/ultimatemodularcharacters.html)을 확인했습니다. 현재 모델에 바로 호환되는 의상을 확보했다는 의미는 아닙니다.

도로/자세 후속 적용 도구는 `tools/assets/ApplyAssetReviewFeedback.cs`이며 `AirBridgeAssetReviewFeedback.Apply`를 명시적으로 호출합니다. 기존 저장된 비교 씬에만 작용합니다. 검증 증거는 Git 제외 `Artifacts/Diagnostics/asset-followup-20261119T073859Z/`에 남깁니다.

Part 2의 실제 연결 상태와 기기 검증은 [status](status.md)가 관리합니다. 기존 개발용 에셋은 참조 확인 후 유지·격리·제거할 수 있으며, 선택적 정리가 다음 비행 기능의 선행 조건은 아닙니다.
