# Gangwon geographic prototype

This English document is shared technical context for agents and maintainers. Human-facing usage is in [development.md](development.md) and [data/README.md](../../data/README.md). Read this before changing data conversion, tile assets, streaming, or geographic assumptions.

## Scope and sources

- A bounded 2000×2000m sample around Inje-eup, Gangwon, centered at WGS84 latitude 38.069, longitude 128.170. This location is an implementation sample, not an accepted final mission location.
- OSM: one bounded official API extract, cached locally. Initial Overpass attempts timed out. Only simple building ways and highway/waterway ways are converted; relations and their holes are not modeled.
- DEM: public Copernicus GLO-30 AWS COG tile `Copernicus_DSM_COG_10_N38_00_E128_00_DEM`. The source is a roughly 30m DSM including vegetation and structures. Its vertical datum is EGM2008, in meters; it is not an ellipsoidal GPS altitude or bare-earth survey.
- The selected data contain 86 building footprints (80 heights inferred), 1084 road/waterway segments, and sampled elevations approximately 185–535m. All 86 footprints were triangulated in the initial generation. Coverage and inferred dimensions do not establish physical accuracy.
- Preserve [data/NOTICE.md](../../data/NOTICE.md), visible scene credits, the small OSM-derived feature database, and [provenance.json](../../data/processed/inje-demo/provenance.json). They identify separate source licences; keep source licence notices when redistributing map data or meshes.

## Coordinate and conversion contract

`tools/geodata/prepare_map.py` converts sources offline. Longitude/latitude are WGS84 degrees. The local origin is the documented region center; Unity X is east, Z is north, Y is up, and one Unity unit is one meter. For this small region, the approximation uses `east = deltaLongitudeRadians * N(phi0) * cos(phi0)` and `north = deltaLatitudeRadians * M(phi0)`, where N and M are the WGS84 prime-vertical and meridional radii. This local linearization is not a named projected EPSG CRS and must not be extended to province scale without review.

The script reads GeoTIFF scale/tiepoint/CRS keys and respects PixelIsPoint versus PixelIsArea alignment. Bilinear sampling produces a 129×129 heightfield with rows from south to north and X varying fastest. The 15.625m output spacing interpolates the approximately 30m source; it adds no measured detail. Invalid/no-data samples fail conversion instead of becoming a flat invented surface. Unity Y is source elevation minus the recorded `elevationOffset` (180m in the initial sample), without vertical exaggeration.

Road segments and building polygons are clipped to the region. Ribbons are subdivided and draped on the sampled DSM. Widths are schematic by class; bridge/tunnel separation and exact river banks are not modeled. Building roofs use explicit height when available, otherwise levels×3m or a 6m default; heights are bounded between 2m and 100m. DSM vegetation/roof effects can therefore distort building bases or effectively double-count structures. Simple concave roofs use ear clipping; unsupported footprints must be reported, not silently treated as accurate geometry.

Downloaded sources and checksum receipts stay under ignored `data/raw/`. Small processed inputs remain outside `Assets/`; Editor tooling bakes the runtime content under `Assets/_AirBridge/`. No runtime GIS packages, network requests, satellite textures, external models, or full-province extract are needed. Cached source files and receipts reproduce the processed outputs offline; a fresh live download can differ and must update provenance.

## Rendering and memory ownership

- `GangwonMapSetup` generates one root scene, 16 additive detail scenes (4×4, 500m each), materials, and meshes through Unity APIs. It refuses to overwrite an existing root scene and never runs on import.
- The root references only the small heightfield, shared materials, and 16 coarse terrain meshes. Tile catalog entries hold detail **scene paths**, not references to their detailed mesh assets.
- `MapTileStreamer` maintains a 3×3 detail window around the survey focus, shifted inward at region edges. Transitions run sequentially: unload outgoing scenes, run one `Resources.UnloadUnusedAssets` pass when tiles were evicted, then load incoming scenes additively. Detailed scene residency is bounded at nine, including transitions.
- Coarse terrain remains resident for the whole small region. Its renderer is hidden only after the corresponding detail scene finishes loading, and restored before unloading that detail scene. Thus the map stays covered while scene data change. The budget is nine detailed tiles **plus** the intentionally small coarse background and shared assets, not nine total assets.
- Detail terrain uses 32 subdivisions per tile; coarse terrain uses eight. Shared source sampling and 20m skirts limit visible cracks at mixed-detail edges. Roads and buildings are combined by tile/material; mesh CPU copies are discarded after baking. There are no terrain/building colliders, vegetation, or shadow maps in this prototype.
- LOD/culling reduce rendering work; hiding a GameObject does not release referenced data. Build compression reduces storage, not necessarily resident memory. `UnloadSceneAsync` destroys scene objects but requires explicit unused-asset cleanup for the chosen loading path. See [Unity LOD](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/graphics-performance-profiling/lod/level-of-detail) and [scene unloading](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/scenemanagement/scenemanager/unloadsceneasync).

Scene activation and unused-asset cleanup can stall frames, even with asynchronous APIs. The current window has no predictive prefetch or sophisticated hysteresis; crossing its threshold repeatedly can churn tiles. Profile frame times, memory, and transitions on Quest before scaling. Larger worlds may justify Addressables/AssetBundles, per-region heightfields, prefetching, eviction policies, and a projected CRS/floating origin; those are not implemented here. Prefer the smallest map that supports the mission over province-wide open-world scope.

## Interaction and validation

The survey rig reuses the existing input/movement components with map-scale bounds and 80m/s survey speed. Its survey input profile separates WASD heading-relative horizontal movement from left/right arrow yaw at 60 degrees/second. Up/down arrows are unbound; Q/E change world height, and R restores the initial position and rotation. The original small workflow scene retains its world-relative WASD/arrow movement profile. Existing XR hand bindings remain configured. A status component keeps the survey rig at least 20m above the interpolated surface. This is an inspection camera, not validated drone physics. Desktop and Android XR views are configured separately. Artificial VR locomotion and the head-relative diagnostic board require comfort/usability review on hardware.

Python tests cover axis orientation, coordinate round trips, clipping, height inference, and missing-node rejection. Unity tests cover height interpolation and actual additive scene replacement from the southwest to northeast, including the nine-tile cap and an asset-release pass. A virtual-keyboard integration test checks that arrows turn without translating, WASD follows yaw, and R restores the initial pose. Successful API calls or scene counts do not establish a Quest memory budget or hitch-free VR. Actual results belong in [status.md](status.md).

The root scene and all detail scenes must be included together in a map build. The original workflow build remains separate. Use `AirBridge.Editor.GangwonMapSetup.BuildAndroid` for the map APK. Preserve all generated `.meta` files; coordinate regeneration rather than editing scene YAML or replacing GUIDs.

Source references: [OSM](https://www.openstreetmap.org/copyright), [Copernicus AWS format](https://copernicus-dem-30m.s3.amazonaws.com/readme.html), [Copernicus specifications/licensing](https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM).
