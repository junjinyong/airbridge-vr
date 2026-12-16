# Solgae terrain and the Inje geographic prototype

`RescueMission` uses a fictional mountain course baked into one scene. `GangwonMap`, `Part2Flight` and `RescuePractice` use the 2×2 km Inje-eup map and additive tiles. The coordinate and streaming contract below applies to Inje. [Contributor data guide](../../data/README.md)

## Solgae mountain exhibition course

Solgae is fictional. The deterministic 1.2 km square heightfield uses pass and ridge shapes with resampled Inje DEM relief on the flanks. The operations floor and settlement are levelled locally. All 193×193 samples are shared by the terrain mesh and collision mesh. The authored road, homes, forest and power crossing are fictional. `RescuePractice`, `Part2Flight` and the OSM observation scene retain the original Inje data.

The operations center origin is (0, −305) and the apron center is (0, −285). The 20 m spacing leaves 2.3 m beyond the 5.9 m eave at the worst pad edge with the default 8 m chase offset. A smoothly blended 66 × 58 m radius ellipse near Z −287 supports the field. Exclude tree roots within ±57 m X and ±61 m Z of launch. The three practice openings use launch-local (right, up, forward) metres (20, 13, 30), (−15, 23, 42) and (−35, 15, 3). Keep clearance through the approaches and beyond each frame when moving the field. The red route begins above the road at Z −285 and rejoins the pass at Z −260.

The north-up chart covers X −282…282 m and Z −335…285 m. Its 10 m contours come from the same grid as the terrain. The guide follows the pass and ends for the sortie on entry into the 108 m village search area. The sky shader wraps longitude derivatives at the panorama seam. Check the sky above the operations bay when changing its sampling or mip settings. [Flight acceptance checks](part2-plan.md#acceptance-checks)

The bake also generates worn road shoulders and tracks, field boundaries and limewashed walls from the local photo materials. Pine branches share a reusable mesh and the Wildfire cutout atlas. The road tapers into a farm lane north of the settlement. These are authored visual landmarks for navigation.

The saved course has eight lane dwellings within the settlement, thirteen outlying farms, a 14 m fenced pasture clear of the village road and LOD-culled groves along the pass. The lane dwellings use three existing farmhouse models on explicit, terrain-fitted plots. Four Jersey cattle share a 1024 px coat and use 19,150- and 3,200-triangle meshes. The cattle bake welds positions before decimation to preserve UV seams and rejects open edges in the distant mesh. The two Solgae receiving yards use the underlying terrain with a translucent radius marker over the active contact surface. Their centers are (43.75, 166) and (100, 197.7) in local X/Z metres. [Asset credits and source revisions](../../Assets/StreamingAssets/AirBridgeLicenses/MountainDispatch.txt)

### Solgae background woodland

[WoodlandSites](../../Assets/_AirBridge/Environment/Mountain/WoodlandSites.cs) scatters candidates across the entire map before splitting it into render patches. A local seed (119606), warped noise at ridge, grove and edge scales and a separate species field produce irregular clearings and mixed stands. A world-space spacing grid includes the authored groves. The valley receives more candidates than the periphery.

- **Slope.** The height and gradient follow the actual triangles in `MountainLandscape.BuildRelief`. Density increases with surface area up to 1.59×, then falls on cliffs. Steep ground favours smaller crowns, shrubs and exposed stone. Each tree leans slightly from vertical with a downhill bias. Roots sit 0.28 m below the surface. Eight uphill and lateral samples help narrow a crown, choose a higher canopy or reject the tree. This approximates clearance, including on ridges.
- **Protected space.** Preserve the station, fields, pasture, farm plots, both yards, a 12 m lateral road margin and the power crossing. Allow 18 m on either side of the route plus crown and lean, reduced to 11 m when the top is over 9 m below the guide. Approaches to the two gates keep 22 m plus the canopy allowance. Moving a site requires rechecking the plot masks and sight lines. The background trees are visual only. Authored trees have trunk colliders, and the obstacle woodland also has inner crown colliders.
- **Rendering.** [SolgaeWoodland](../../Assets/_AirBridge/Environment/Mountain/SolgaeWoodland.cs) builds up to 100 patches of 120 m at scene entry. Near meshes add a folded crown, shrubs and stone. Far meshes retain the same crossed tree silhouettes at four triangles per tree. LOD culling saves drawing work while generated meshes stay resident until unload. Keep `SolgaeCanopy.png`, `Resources/SolgaeCanopy.mat`, metadata and the [adaptation notice](../../Assets/StreamingAssets/AirBridgeLicenses/MountainDispatch.txt) together.

[Play Mode tests](../../Assets/_AirBridge/Tests/PlayMode/PreflightTests.cs) check root height against the collider, lean, route and gate clearance, patch cost and matching silhouettes. Review crown contact, both approaches, the yards and transitions at flight height as well. [Measurements and device limits](status.md#woodland-measurements)

### Authoring the exhibition course

For normal Play and builds, open the saved `RescueMission` and use the shipped assets. For authoring, run the relevant bake from the repository root, wait for import, then apply the menu action under **AirBridge → Rescue Mission** in the saved scene in Edit mode. Preserve the asset metadata.

| Change | Offline input and bake | Editor action and scope |
| --- | --- | --- |
| Training field only | Run the same terrain bake below. | **Refresh training field** refits the room and its contents, combined apron and paint meshes, collision, launch pose, terrain, road, guide and affected woodland without rebuilding village or obstacle groups. |
| Valley relief or contour chart | `python3 tools/mountain/bake_landscape.py --terrain-only` uses NumPy, SciPy, Pillow, the shared Inje height JSON and local photo textures. It bakes the two spurs, chart, terrain color, and `Artifacts/Diagnostics/mountain-dispatch/valley-height.f32`. | **Refresh valley pass** includes the training field refresh and replaces the checkpoint, bypass, flock, transmission crossing and obstacle woodland. Check both receiving yards separately if the underlying terrain changes. |
| Background trees and rock | Use the saved pine, both elm prefabs and `rocky_terrain_02.jpg` in a graphics-enabled Editor. The bake lifts branches on a temporary copy of the pine. | **Bake woodland atlas** writes `SolgaeCanopy.png` and `Resources/SolgaeCanopy.mat` under `Environment/Mountain`. Check trunk alignment and cutout coverage after changing the source art. No scene rebuild is needed. |
| Pass route, gates and obstacle woodland | Reuses the saved elevation and road alignment. Tree placement uses a fixed seed and leaves clearance along the route. | **Refresh valley obstacles** replaces only the crossing flock, transmission crossing, obstacle woodland and two markers, then updates the route between them. |
| Guidance and amber markers | The departure waypoints use the authored road center and saved elevation up to the low checkpoint. The wire bypass faces the horizontal tangent of the guide. | **Refresh valley guidance** adjusts the two markers and their route while preserving scene object references and existing obstacles. |
| Full scene authoring | Run `python3 tools/mountain/bake_landscape.py` for all landscape textures and elevation. The Editor reads the local `valley-height.f32` when present, falling back to the saved elevation asset only if the file is absent. | **Rebuild Mountain Course** replaces `RescueMission.unity` from the shared flight rig and authored defaults. Compare an isolated rebuild with the saved scene before replacing it. |
| Yard surface or pass sky | The landscape bake also outputs `ReceivingYard.png`. The sky uses the existing panorama and pass weather material. | **Refresh pilot visuals** updates the weather art and the legacy yard mesh. The Solgae scene uses the terrain as the visible receiving surface. |
| Wall and desk nameplates | `python3 tools/mountain/bake_operations_signs.py` generates three opaque textures with Pillow and DejaVu Sans Bold. | **Refresh operations signage** fits the wall and desk faces in the saved scene. |
| Phone indicator and supply work light | The fixtures use the authored desk and shelf positions and share an amber lens material. | **Refresh operations guidance** adds or refits the fixtures and binds them to the mission phase in the saved scene. |
| Supply sign, shelf or Touch props | `python3 tools/mountain/bake_shelf_sign.py` paints the cedar supply sign using Pillow and DejaVu Sans Bold. `python3 tools/mountain/bake_controllers.py /path/to/profile` uses NumPy, SciPy and Pillow with the [pinned Touch Plus](../../Assets/_AirBridge/UI/TouchGuide/Source.txt) files `left.glb` and `right.glb`. | **Refresh operator course** updates signage, grips, village and groves and reapplies the route and delivery defaults. Use it only when those broad changes are intended. |
| Village lane dwellings | Uses the existing farmhouse models and the saved heightfield. Keep the approach sightlines and receiving clearances when changing plots. | **Refresh village dwellings** replaces only the lane dwelling group. |
| Solgae delivery stops and shelf stock | Reuses the authored terrain and local case materials. | **Refresh exhibition deliveries** updates the start framing, shelf stock, both receiving yards, the first resident and cargo placement, and resets the deadline and intermediate guide points to their authored defaults. |
| Cattle or enclosure | `python3 tools/mountain/bake_pasture.py /path/to/brown-jersey.glb` uses NumPy and Pillow and verifies the source hash from the credits. | **Refresh village pasture** updates the enclosure and cattle. |

Verify the edit from the expected player viewpoint and the related route, collision or interaction. Review changes to the scene, material, texture and `.meta` files together. [Scene ownership](architecture.md#editor-tooling-and-build-entry-points)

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

The saved ribbons follow the detail-terrain triangles with 0.12 m road and 0.10 m water clearance to avoid depth flicker. A visual mask keeps water outside the hospital footprint while preserving the OSM source geometry. The ribbons supply schematic road and water visuals.

## Training landscape presentation

A 1024px ground palette adds continuous wooded slopes, field margins and road shoulders beneath a tiled meadow detail texture. Two streamed corridor tiles carry the agricultural meshes, ten mixed elm/pine groves at the 162 authored trunk positions, and three additional homes. Four farmhouse silhouettes, planted rows, paddy bunds, polytunnels and a fenced cattle yard give the pilot identifiable landmarks. These are fictional training locations. The shapes and the contrast between cultivated valley floor and wooded slopes reference photographs from [Inje Hachuri village](https://injetour.co.kr/towns/view/11) and [Gangwon rural villages](https://gwvillage.kr/travel/145). The source imagery is not shipped. Wildfire Games models and derived textures are credited in `Assets/StreamingAssets/AirBridgeLicenses/RuralFlight.txt`.

Extra objects occupy roughly 320×405m around the current flight corridor and are baked into `Inje_1_0` / `Inje_1_1`, so they unload with those tiles in both map roots. A 14m strip around the direct route, site clearances, road/water margins and original building footprints exclude tree placement. Preserve the imported tree root rotation when varying yaw: the pine and one elm store their Z-up conversion on the root, the other elm on its mesh child. Trees have varied heights, embedded roots, instanced cutout foliage, per-grove LODGroup culling and simple trunk-only boxes; canopies remain visual. Three homes use the same bounded-footing rule as sites and approximate boxes. Cull hides renderers; referenced assets/colliders stay resident until scene eviction. The Part 2 sun casts directional shadows near the aircraft. Device performance still needs measurement.

`tools/geodata/PolishLandscape.cs` is an explicit, repeatable update, not bootstrap. Open the **saved Part2Flight scene alone**, stop Play, then use official CLI:

```bash
unity command 'script run' --project-path "$PWD" -- \
  --file tools/geodata/PolishLandscape.cs --entry PolishLandscape.Apply
```

The full pass finishes with **AirBridge → Part 2 → Apply Rural Flight Art**. This action saves the two tiles and `Part2Flight`, including lighting, fog, landing visuals, rotor audio and the Touch guide. It uses the committed rural assets. To regenerate the farms and `ValleyGround.png` offline, run `python3 tools/rural/build_farm_meshes.py` (NumPy, Pillow) from the repository root after any source JSON or `GroundPalette.png` changes. Wait for import, then reapply the rural art pass.

The full pass preserves existing mesh GUIDs and numeric terrain heights, updates shared terrain/ribbon assets, replaces only its named decoration roots in the two tiles, and restores the original scene. Forced asset reimport refreshes the GPU vertex layout after mesh copying. Generated meshes/texture/material, tile scenes, selected FBXs and their `.meta` files are shared runtime inputs; screenshots/timings stay in ignored `Artifacts/`. The current corridor, field/grove locations and bounded hospital water mask are explicit authoring constants: revise them if sites move; do not mistake this for a generalized settlement/forest generator. Required flight root/poses and original source features are unchanged.

## Flight-site grounding

`FlightSitePlacement` is an explicit Editor bake for Part2Flight. It preserves site X/Z and adjusts Y/support to the resident terrain mesh, using footprint samples and the same triangular interpolation as collision. It does not modify the geographic source, shared map tiles or observation scene.

Prefer about 0.08m embedding on gentle ground and keep buildings upright. Limit uphill building burial to 0.25m; if the footprint would bury more, raise the building only enough and add a footing under that asset. Footings overlap the asset by 0.02m, extend only 0.01m past each footprint edge and bottom out 0.05m below its lowest sampled ground. Exposed support is capped at 1m. These are configurable authoring defaults, not surveyed engineering values. A site beyond that budget must be reviewed for a flatter footprint/local grading rather than receiving an ever-taller platform or a silent horizontal move.

Thin landing pads follow the fitted terrain plane up to 8 degrees; stronger curvature or slope uses a level pad with a bounded footing if needed. The top clears sampled collision by at least 0.025m. The fitter adjusts pad markings, flight poses, patient, caller and ground-player spawns with their sites. The current course keeps the hospital launch at (-300, -650) and uses the farmhouse arrival at (180, 20), approximately 824 m away. The building facade uses a footprint-limited footing and the arrival ring follows the terrain. The older decorative corridor near the hospital remains part of the surrounding map.

For relocation, stop Play and open `Part2Flight` alone. Move the **Hospital site** or **Destination site** group with its anchor at local X/Z (0, 0). Alternatively, move just the launch or destination anchor. [SiteGroup](../../Assets/_AirBridge/Editor/FlightSitePlacement.cs) centers the whole group on the anchor’s world X/Z and restores the anchor there. Moving the pad separately as well would shift it twice. For a pad-only change, see the [placement procedure](development.md#출발지도착지-지형-맞춤).

Save the scene and run **AirBridge → Part 2 → Fit Sites To Terrain**. The tool checks the active scene, refits heights and saves the result. Check the handover props and player spawns separately. Verify flat, sloped and excessive-slope cases, X/Z preservation, repeat stability, pad clearance, takeoff, landing and retry. Record results in [status](status.md#validation).

The selectable junction and greenhouse destinations use separate sets baked by `tools/flight/AuthorRescueExercise.cs` with the same pad and building fitters. Keep these under **Rescue scenario**, outside the default hospital/farm site group the Part 2 fitter scans. Match each authored site's key to its [scenario data](scenarios/README.md) when adding or replacing a destination.

## Proposed visual road integration

The flat modular sample remains in [AssetReview](asset-review.md). An optional Inje trial would keep OSM centerlines, fit short detailed segments to terrain and junctions, and mask overlapping ribbons. Broad use depends on seam checks and device rendering cost. Solgae uses its own authored road.

## Interaction and validation

GangwonMap is a kinematic observation rig, not the physical drone mission. It uses heading-relative movement (80m/s survey reference), 60°/s yaw, independent HMD tracking and a 20m sampled-surface clearance clamp; desktop pitch/view controls are in [development](development.md#씬과-조작). First/chase offsets change the viewpoint, not the streaming focus or data coordinates. Part2Flight reuses the data but replaces this movement/clamp with its physical controller and explicit collision.

Conversion checks cover coordinate/axis assumptions, clipping, height inference and missing nodes; Unity checks cover sampling and actual scene-window replacement/eviction. Input/camera checks are mapped in [architecture](architecture.md#tests-and-local-output); dates, native-device results and limits belong in [status](status.md#validation). Synthetic devices and scene counts do not establish tracking, surveyed accuracy or Quest memory/frame-time budgets.

When changing the sample, review region center, extent, grid resolution and tile layout in the converter and Editor generator together. Reprocessing JSON leaves the saved map intact. Use the [data workflow](../../data/README.md#인제읍-지도-원본과-재가공) to plan a GUID-preserving rebake or a separate output.

The [standard Inje builds](development.md#자동-테스트와-빌드) each include one root (`GangwonMap` or `Part2Flight`) and all sixteen detail scenes. [Selectable practice](development.md#조합형-연습) starts in `RescuePractice` and loads `Part2Flight` additively. A separate practice build needs both scenes and all sixteen tiles.

Source references: [OSM](https://www.openstreetmap.org/copyright), [Copernicus AWS format](https://copernicus-dem-30m.s3.amazonaws.com/readme.html), [Copernicus specifications/licensing](https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM).
