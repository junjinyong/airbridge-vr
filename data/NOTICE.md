# Geographic data notices

This document covers geographic data. The original preview assets have a [third-party notice](../Assets/_AirBridge/Environment/AssetPreview/ThirdParty/NOTICE.md). The [rural flight credits](../Assets/StreamingAssets/AirBridgeLicenses/RuralFlight.txt) cover the Wildfire Games trees, cattle, derived ground detail and Touch Plus controller illustration. Distribute these credits with the corresponding assets.

These notices accompany the processed inputs in `data/processed/inje-demo/` and the generated map assets under `Assets/_AirBridge/`. They describe the geodata; they do not assign a new license to project-owned C# code.

## OpenStreetMap

© OpenStreetMap contributors. The OSM-derived feature data are available under the [Open Data Commons Open Database License 1.0](https://opendatacommons.org/licenses/odbl/1-0/). See [OpenStreetMap copyright and attribution](https://www.openstreetmap.org/copyright).

`features.json` is the clipped, locally projected OSM-derived feature database used to produce the road, waterway, and building meshes. Keep it available with its provenance and this notice when distributing those derived assets. Source way IDs are retained; contributor account metadata are not included in the processed data.

## Copernicus WorldDEM-30

The adapted heightfield and terrain meshes were produced using Copernicus WorldDEM-30 © DLR e.V. 2010-2014 and © Airbus Defence and Space GmbH 2014-2018 provided under COPERNICUS by the European Union and ESA; all rights reserved.

The organisations in charge of the Copernicus programme by law or by delegation do not incur any liability for any use of the Copernicus WorldDEM-30.

Include both notices when distributing the adapted data. Article 6 also covers onward distribution and prohibits implying official endorsement.

The data are provided under the [Copernicus DEM GLO-30 Full, Free & Open licence](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Data/DEM/resources/license/License-COPDEM-30.pdf). See the provider's [licensing and citation guidelines](https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM).

Copernicus Digital Elevation Model was accessed on 2026-11-10 UTC from the [Registry of Open Data on AWS](https://registry.opendata.aws/copernicus-dem/). The AWS distribution describes this as the 2021 release. Exact source URLs, retrieval timestamps, sizes, and SHA-256 checksums are in [provenance.json](processed/inje-demo/provenance.json).

This is a roughly 30m digital **surface** model, including vegetation and structures, not a surveyed bare-earth terrain or a navigation-grade model. Building heights and road widths are partly inferred. Attribution is also displayed in the running map scene; preserve it in screenshots, demonstrations, and redistributed builds.

The fictional Solgae terrain and contour chart use a reshaped portion of this DEM. Its roads and buildings were authored locally. The exhibition APK bundles [mountain course credits](../Assets/StreamingAssets/AirBridgeLicenses/MountainDispatch.txt) and [rural art and controller credits](../Assets/StreamingAssets/AirBridgeLicenses/RuralFlight.txt). Its elevation credit covers attribution only. Supply the liability notice above with the APK.
