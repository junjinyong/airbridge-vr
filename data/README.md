# 지도 데이터 / Geographic data

| 씬 | 어떤 지도를 쓰나 |
| --- | --- |
| `RescueMission` | **솔개마을**은 1.2 km × 1.2 km의 가상 산간 코스입니다. 인제 고도 표본 일부를 변형했고 도로와 집은 훈련용으로 배치했습니다. 지형과 등고선은 한 씬에 들어 있습니다. [솔개마을 재생성 방법](../docs/project/geodata.md#solgae-mountain-exhibition-course) |
| `GangwonMap`, `Part2Flight`, `RescuePractice` | **인제읍** 중심 38.069°N, 128.170°E 주변 2×2 km를 OSM과 Copernicus GLO-30으로 표현합니다. 병원과 착륙 지점은 가상의 훈련 시설입니다. 아래 재가공 절차는 이 데이터에 적용됩니다. |

두 지도 모두 일상적인 실행과 빌드에는 저장소의 에셋을 사용합니다.

## 인제읍 지도 원본과 재가공

| 위치 | 역할 | Git |
| --- | --- | --- |
| `data/raw/inje-demo/` | 다운로드한 OSM·DEM 원본과 다운로드 영수증 | 제외 |
| `data/processed/inje-demo/` | 잘라낸 높이·지도 입력과 출처·해시 | 공유 |
| `tools/geodata/` | 다운로드·변환 코드와 Python 의존성·테스트 | 공유 |
| `Assets/_AirBridge/Environment/Geography/InjeDemo/` | Unity가 생성한 작은 런타임 에셋 | `.meta`와 함께 공유 |

가공 파일은 다음 역할로 구분됩니다. 원본·가공 입력은 Unity 런타임이 직접 읽지 않고 Editor가 공유 에셋으로 굽습니다.

| 가공 파일 | 역할 |
| --- | --- |
| `heightmap.json` | 129×129 표고와 원점·크기·수직 offset·샘플링 정보 |
| `features.json` | 잘라내고 로컬 좌표로 바꾼 OSM 도로·수로·건물 입력 |
| `provenance.json` | 원본 URL·취득 시각·해시, 범위·개수·라이선스와 출력 해시 |

팀원은 저장소의 **생성된 씬과 에셋을 그대로 열어 실행**하면 됩니다. Python 설치나 원본 재다운로드는 데이터를 다시 가공할 때만 필요합니다. 원본은 DEM 약 19MB와 OSM 약 1.4MB이며, 가공 입력은 약 255KB입니다. 원본을 일반 Git 이력에 추가하지 않습니다.

재가공에는 Python 3.11 이상을 사용하며, 설치 경로는 각자의 환경에 맞춥니다.

```bash
python3 -m venv Artifacts/Tools/geo-venv
Artifacts/Tools/geo-venv/bin/python -m pip install -r tools/geodata/requirements.txt
Artifacts/Tools/geo-venv/bin/python tools/geodata/prepare_map.py
Artifacts/Tools/geo-venv/bin/python tools/geodata/prepare_map.py --offline
Artifacts/Tools/geo-venv/bin/python -m unittest discover -s tools/geodata -p 'test_*.py' -v
```

위 경로는 macOS/Linux 예시입니다. Windows에서는 가상 환경의 `Scripts/python.exe`를 사용합니다. 첫 가공만 다운로드하며, 이후에는 해시로 확인한 캐시를 재사용합니다. `--offline`은 원본 캐시가 있어야 하며 네트워크 요청을 하지 않습니다. `--refresh`는 명시적으로 원본을 새로 받을 때만 사용합니다. 이후 공개 데이터가 바뀌면 최초 결과와 같지 않을 수 있으므로 `provenance.json` 변경을 검토합니다.

기본 OSM 소스는 공식 API의 작은 bbox 조회(`--osm-source osm-api`)이며, 선택적으로 Overpass를 사용할 수 있습니다. 지역·크기·높이 그리드는 `prepare_map.py`의 상수로 정해져 있고 일반 실행 인자로 지역을 바꾸는 도구는 아닙니다. 대규모·반복 수집이나 실행 중 요청에 사용하지 않습니다. 다른 지역·범위로 확장할 때에는 지역 추출본, 좌표계, GIS 처리와 Quest 예산을 먼저 검토합니다.

**JSON 재가공과 Unity 에셋 생성은 별도 단계**입니다. 변환 결과의 최초 Unity 에셋 생성은 `AirBridge/Maps/Create Gangwon Prototype (once)` 메뉴를 사용합니다. 기존 지도 씬이 있으면 덮어쓰지 않습니다. 재다운로드·재가공만으로 기존 Unity 씬이 자동 갱신되지는 않습니다. 현재는 기존 지도를 안전하게 증분 재생성하는 명령이 없으므로, 지도 변경 시 GUID를 보존하는 갱신이나 새 출력 경로를 먼저 설계합니다. 기존 씬·`.meta`를 지워서 생성 제한을 우회하지 않습니다. 이 작업은 별도 브랜치에서 팀원과 조율하며 관련 코드·생성 에셋·씬·`.meta`·provenance 변경을 함께 검토합니다.

[출처·라이선스](NOTICE.md), [기술 설계와 제한](../docs/project/geodata.md), [팀원용 실행 방법](../docs/project/development.md#강원도-지도-데모)을 함께 확인하세요.

## 에셋 비교용 소스

지리데이터와 별도로 `data/processed/asset-preview/`에는 작은 원본 드론 GLB와 출처·크기·해시 기록이 있습니다. 전체 원본 팩은 Git 제외 `data/raw/asset-preview/`에 보관합니다. 실제 실행 모델·텍스처·재질은 `Assets/_AirBridge/Environment/AssetPreview/`에 있으며, [에셋 안내](../docs/project/asset-review.md)와 [제작자별 고지](../Assets/_AirBridge/Environment/AssetPreview/ThirdParty/NOTICE.md)를 참고하세요.
