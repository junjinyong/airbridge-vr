# Gangwon geographic prototype

This English document is shared technical context for agents and maintainers. Human-facing usage is in [development.md](development.md) and [data/README.md](../../data/README.md). Read this before changing data conversion, tile assets, streaming, or geographic assumptions.

## Scope and sources

- A bounded 2000×2000m sample around Inje-eup, Gangwon, centered at WGS84 latitude 38.069, longitude 128.170. This location is an implementation sample, not an accepted final mission location.
- OSM: one bounded official API extract, cached locally. The converter defaults to `--osm-source osm-api` and also supports an explicit Overpass source. Only simple building ways and highway/waterway ways are converted; relations and their holes are not modeled.
- DEM: public Copernicus GLO-30 AWS COG tile `Copernicus_DSM_COG_10_N38_00_E128_00_DEM`. The source is a roughly 30m DSM including vegetation and structures. Its vertical datum is EGM2008, in meters; it is not an ellipsoidal GPS altitude or bare-earth survey.
- The selected data contain 86 building footprints (80 heights inferred), 1084 road/waterway segments, and sampled elevations approximately 185–535m. All 86 footprints were triangulated in the initial generation. Coverage and inferred dimensions do not establish physical accuracy.
- Preserve [data/NOTICE.md](../../data/NOTICE.md), visible scene credits, the small OSM-derived feature database, and [provenance.json](../../data/processed/inje-demo/provenance.json). They identify separate source licences; keep source licence notices when redistributing map data or meshes.

## Coordinate and conversion contract

`tools/geodata/prepare_map.py` converts sources offline. Longitude/latitude are WGS84 degrees. The local origin is the documented region center; Unity X is east, Z is north, Y is up, and one Unity unit is one meter. For this small region, the approximation uses `east = deltaLongitudeRadians * N(phi0) * cos(phi0)` and `north = deltaLatitudeRadians * M(phi0)`, where N and M are the WGS84 prime-vertical and meridional radii. This local linearization is not a named projected EPSG CRS and must not be extended to province scale without review.

The script reads GeoTIFF scale/tiepoint/CRS keys and respects PixelIsPoint versus PixelIsArea alignment. Bilinear sampling produces a 129×129 heightfield with rows from south to north and X varying fastest. The 15.625m output spacing interpolates the approximately 30m source; it adds no measured detail. Invalid/no-data samples fail conversion instead of becoming a flat invented surface. Unity Y is source elevation minus the recorded `elevationOffset` (180m in the initial sample), without vertical exaggeration.

Road segments and building polygons are clipped to the region. Ribbons are subdivided and draped on the sampled DSM. Widths are schematic by class; bridge/tunnel separation and exact river banks are not modeled. Building roofs use explicit height when available, otherwise levels×3m or a 6m default; heights are bounded between 2m and 100m. DSM vegetation/roof effects can therefore distort building bases or effectively double-count structures. Simple concave roofs use ear clipping; unsupported footprints must be reported, not silently treated as accurate geometry.

Downloaded sources and checksum receipts stay under ignored `data/raw/`. Small processed inputs remain outside `Assets/`; Editor tooling bakes the runtime content under `Assets/_AirBridge/`. No runtime GIS packages, network requests, satellite textures, external models, or full-province extract are needed. Cached source files and receipts reproduce the processed outputs offline; a fresh live download can differ and must update provenance.

## Rendering and memory ownership

These map-generation details describe the GangwonMap observation scene unless noted; Part2Flight reuses its assets and adds the separate collision layer described below.

- `GangwonMapSetup` generates one root scene, 16 additive detail scenes (4×4, 500m each), materials, and meshes through Unity APIs. It refuses to overwrite an existing root scene and never runs on import.
- The root references only the small heightfield, shared materials, and 16 coarse terrain meshes. Tile catalog entries hold detail **scene paths**, not references to their detailed mesh assets.
- `MapTileStreamer` maintains a 3×3 detail window around the survey focus, shifted inward at region edges. Transitions run sequentially: unload outgoing scenes, run one `Resources.UnloadUnusedAssets` pass when tiles were evicted, then load incoming scenes additively. Detailed scene residency is bounded at nine, including transitions.
- Coarse terrain remains resident for the whole small region. Its renderer is hidden only after the corresponding detail scene finishes loading, and restored before unloading that detail scene. Thus the map stays covered while scene data change. The budget is nine detailed tiles **plus** the intentionally small coarse background and shared assets, not nine total assets.
- Detail terrain uses 32 subdivisions per tile; coarse terrain uses eight. Shared source sampling and 20m skirts limit visible cracks at mixed-detail edges. Roads and buildings are combined by tile/material; mesh CPU copies are discarded after baking. Shared tiles now include bounded decorative vegetation/homes and their approximate colliders (see below); observation still has no resident terrain or original OSM building collision and no shadow maps. Part2Flight adds those collisions separately.
- LOD/culling reduce rendering work; hiding a GameObject does not release referenced data. Build compression reduces storage, not necessarily resident memory. `UnloadSceneAsync` destroys scene objects but requires explicit unused-asset cleanup for the chosen loading path. See [Unity LOD](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/graphics-performance-profiling/lod/level-of-detail) and [scene unloading](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/scenemanagement/scenemanager/unloadsceneasync).

Scene activation and unused-asset cleanup can stall frames, even with asynchronous APIs. The current window has no predictive prefetch or sophisticated hysteresis; crossing its threshold repeatedly can churn tiles. Profile frame times, memory, and transitions on Quest before scaling. Larger worlds may justify Addressables/AssetBundles, per-region heightfields, prefetching, eviction policies, and a projected CRS/floating origin; those are not implemented here. Prefer the smallest map that supports the mission over province-wide open-world scope.

Part2Flight reuses this bounded sample with fictional training sites, an explicit resident 129×129 terrain collision mesh and opt-in collisions on loaded OSM buildings. It does not change source coordinates or the observation scene's 20m clamp. Visual tile unloading does not release the separate resident collision mesh; the checked short route is not exhaustive collision or Quest-budget validation.

Current saved ribbons follow the exact detail-terrain triangles with 0.12m road / 0.10m water clearance to avoid depth flicker. Water is visually masked inside the fictional hospital footprint; source OSM geometry remains intact. This replaces the initial baker's 0.7m offset. Ribbons remain schematic visual geometry, not bridge, water or collision simulation.

## Training landscape presentation

A 1024px ground palette adds continuous wooded slopes, field margins and road shoulders beneath a tiled meadow detail texture. Two streamed corridor tiles carry the agricultural meshes, ten mixed elm/pine groves at the 162 authored trunk positions, and three additional homes. Four farmhouse silhouettes, planted rows, paddy bunds, polytunnels and a fenced cattle yard give the pilot identifiable landmarks. These are fictional training locations. The shapes and the contrast between cultivated valley floor and wooded slopes reference photographs from [Inje Hachuri village](https://injetour.co.kr/towns/view/11) and [Gangwon rural villages](https://gwvillage.kr/travel/145). The source imagery is not shipped. Wildfire Games models and derived textures are credited in `Assets/StreamingAssets/AirBridgeLicenses/RuralFlight.txt`.

Extra objects occupy roughly 320×405m around the current flight corridor and are baked into `Inje_1_0` / `Inje_1_1`, so they unload with those tiles in both map roots. A 14m strip around the direct route, site clearances, road/water margins and original building footprints exclude tree placement. Preserve the imported tree root rotation when varying yaw: the pine and one elm store their Z-up conversion on the root, the other elm on its mesh child. Trees have varied heights, embedded roots, instanced cutout foliage, per-grove LODGroup culling and simple trunk-only boxes; canopies remain visual. Three homes use the same bounded-footing rule as sites and approximate boxes. Cull hides renderers; referenced assets/colliders stay resident until scene eviction. The Part 2 sun casts directional shadows near the aircraft. Device performance still needs measurement.

`tools/geodata/PolishLandscape.cs` is an explicit, repeatable update, not bootstrap. Open the **saved Part2Flight scene alone**, stop Play, then use official CLI:

```bash
unity command 'script run' --project-path "$PWD" --caller plugin --skill unity-pipeline -- \
  --file tools/geodata/PolishLandscape.cs --entry PolishLandscape.Apply
```

The full pass finishes with the rural art pass. For an art-only update use **AirBridge → Part 2 → Apply Rural Flight Art**. Farm models can be regenerated offline with `python3 tools/rural/build_farm_meshes.py` (NumPy, Pillow); flight uses the committed assets.

The full pass preserves existing mesh GUIDs and numeric terrain heights, updates shared terrain/ribbon assets, replaces only its named decoration roots in the two tiles, and restores the original scene. Forced asset reimport refreshes the GPU vertex layout after mesh copying. Generated meshes/texture/material, tile scenes, selected FBXs and their `.meta` files are shared runtime inputs; screenshots/timings stay in ignored `Artifacts/`. The current corridor, field/grove locations and bounded hospital water mask are explicit authoring constants: revise them if sites move; do not mistake this for a generalized settlement/forest generator. Required flight root/poses and original source features are unchanged.

## Flight-site grounding

`FlightSitePlacement` is an explicit Editor bake for Part2Flight. It preserves site X/Z and adjusts Y/support to the resident terrain mesh, using footprint samples and the same triangular interpolation as collision. It does not modify the geographic source, shared map tiles or observation scene.

Prefer about 0.08m embedding on gentle ground and keep buildings upright. Limit uphill building burial to 0.25m; if the footprint would bury more, raise the building only enough and add a footing under that asset. Footings overlap the asset by 0.02m, extend only 0.01m past each footprint edge and bottom out 0.05m below its lowest sampled ground. Exposed support is capped at 1m. These are configurable authoring defaults, not surveyed engineering values. A site beyond that budget must be reviewed for a flatter footprint/local grading rather than receiving an ever-taller platform or a silent horizontal move.

Thin landing pads follow the fitted terrain plane up to 8 degrees; stronger curvature or slope uses a level pad with a bounded footing if needed. The top clears sampled collision by at least 0.025m. The fitter adjusts pad markings, flight poses, patient, caller and ground-player spawns with their sites. The current course keeps the hospital launch at (-300, -650) and uses the farmhouse arrival at (180, 20), approximately 824 m away. The building facade uses a footprint-limited footing and the arrival ring follows the terrain. The older decorative corridor near the hospital remains part of the surrounding map.

For relocation, move the **Hospital site** or **Destination site** group, or reposition its launch/destination anchor, then save/stop Play and run **AirBridge → Part 2 → Fit Sites To Terrain**. The tool refuses an unsaved/wrong scene. Do not regenerate the whole map or rely on a runtime placement script. The one-time flight authoring tool also calls the fitter, so new sites use the same rule. Keep the grouping and source sampler consistent when changing assets/terrain; check flat/sloped/excessive-slope cases, X/Z preservation, repeat stability, pad/ground clearance and actual takeoff/landing/retry. Results belong in status.

The selectable junction and greenhouse destinations use separate sets baked by `tools/flight/AuthorRescueExercise.cs` with the same pad and building fitters. Keep these under **Rescue scenario**, outside the default hospital/farm site group the Part 2 fitter scans. Match each authored site's key to its [scenario data](scenarios/README.md) when adding or replacing a destination.

## Proposed visual road integration

The asset review contains a flat modular connection sample, not a geographic road replacement. A proposed next step is to keep OSM centerlines as the geographic source, use detailed modular pieces only in bounded mission areas, and retain the current draped road meshes elsewhere. Remove or mask overlapping old surfaces inside replacement areas to avoid duplicate roads/z-fighting. Arbitrary OSM curves, junctions and slopes require fitting or mesh generation; grid-ready corner pieces do not solve that automatically. Repeated straight pieces are small meshes, but renderer/draw-call counts, shadows, colliders and placement count still require device profiling; consider per-tile static mesh baking before broad deployment. This proposal has not been accepted or implemented in the map.

## Interaction and validation

GangwonMap is a kinematic observation rig, not the physical drone mission. It uses heading-relative movement (80m/s survey reference), 60°/s yaw, independent HMD tracking and a 20m sampled-surface clearance clamp; desktop pitch/view controls are in [development](development.md#씬과-조작). First/chase offsets change the viewpoint, not the streaming focus or data coordinates. Part2Flight reuses the data but replaces this movement/clamp with its physical controller and explicit collision.

Conversion checks cover coordinate/axis assumptions, clipping, height inference and missing nodes; Unity checks cover sampling and actual scene-window replacement/eviction. Input/camera checks are mapped in [architecture](architecture.md#tests-and-local-output); dates, native-device results and limits belong in [status](status.md#validation). Synthetic devices and scene counts do not establish tracking, surveyed accuracy or Quest memory/frame-time budgets.

Region center, extent, grid resolution, and tile count are code constants in `prepare_map.py`; review them together with the Editor generator when changing the sample. Reprocessing JSON does not update existing baked assets automatically. The generator is bootstrap-only; a general incremental rebake of an existing map is not implemented. Design a GUID-preserving update or separate output before regeneration rather than deleting existing scenes or `.meta` files to bypass the guard.

The root scene and all detail scenes must be included together in a map build. The original workflow build remains separate. Use `AirBridge.Editor.GangwonMapSetup.BuildAndroid` for the observation APK or `AirBridge.Editor.FlightBuild.BuildAndroid` for the Part 2 APK; both include the sixteen detail tiles with their own root scene. Preserve all generated `.meta` files; coordinate regeneration rather than editing scene YAML or replacing GUIDs. The scoped landscape update above is the supported exception to bootstrap-only generation; it does not rebuild roots or GIS inputs.

Source references: [OSM](https://www.openstreetmap.org/copyright), [Copernicus AWS format](https://copernicus-dem-30m.s3.amazonaws.com/readme.html), [Copernicus specifications/licensing](https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM).
