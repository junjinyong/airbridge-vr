# 지도 데이터 / Geographic data

현재 샘플은 **강원도 인제읍 중심 38.069°N, 128.170°E 주변 2×2km**입니다. 지도 실행과 타일 스트리밍을 확인하기 위한 별도 데모이며, 최종 시나리오의 장소로 확정한 것은 아닙니다.

| 위치 | 역할 | Git |
| --- | --- | --- |
| `data/raw/inje-demo/` | 다운로드한 OSM·DEM 원본과 다운로드 영수증 | 제외 |
| `data/processed/inje-demo/` | 잘라낸 높이·지도 입력과 출처·해시 | 공유 |
| `tools/geodata/` | 다운로드·변환 코드와 Python 의존성·테스트 | 공유 |
| `Assets/_AirBridge/Environment/Geography/InjeDemo/` | Unity가 생성한 작은 런타임 에셋 | `.meta`와 함께 공유 |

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

Overpass 서버가 시간 초과되어 최초 샘플은 OSM 공식 API의 작은 bbox 1회 조회로 확보했습니다. 도구는 이 영역으로 제한되어 있으며, 대규모·반복 수집이나 실행 중 요청에 사용하지 않습니다. 다른 지역·더 큰 범위로 확장할 때에는 지역 추출본과 GIS 처리 방식을 먼저 검토합니다.

변환 결과의 Unity 에셋 생성은 `AirBridge/Maps/Create Gangwon Prototype (once)` 메뉴를 사용합니다. 기존 지도 씬이 있으면 덮어쓰지 않습니다. 재다운로드·재가공만으로 기존 Unity 씬이 자동 갱신되지는 않습니다. 지도 재생성 작업은 별도 브랜치에서 팀원과 조율합니다.

[출처·라이선스](NOTICE.md), [기술 설계와 제한](../docs/project/geodata.md), [팀원용 실행 방법](../docs/project/development.md#강원도-지도-데모)을 함께 확인하세요.
