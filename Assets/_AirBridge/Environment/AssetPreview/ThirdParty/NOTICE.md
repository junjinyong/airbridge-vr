# Third-party preview assets

These sources supply the desktop review scene. Inje practice and standalone flight reuse its aircraft, homes and character assets. Solgae uses the aircraft, the AED shelf prop and the character rig for both residents. AirBridge animates the wave, walk and pickups. All five sources below state CC0-1.0. Retain the supplied licence texts and [source receipts](../../../../../data/processed/asset-preview/source-receipts.json). Separate credits cover [rural flight art](../../../../StreamingAssets/AirBridgeLicenses/RuralFlight.txt) and [Solgae materials, forest and controllers](../../../../StreamingAssets/AirBridgeLicenses/MountainDispatch.txt).

| Provider | Source | Selected content / modifications |
| --- | --- | --- |
| Innerscene | https://www.innerscene.com/tools/library/3d-parts/quadcopter-with-flight-electronics-a25968c1 | Original quadcopter GLB converted offline to OBJ/MTL with baked transforms, regenerated normals and URP materials. The flight prefab uses an airframe and four separate blade/hub meshes derived from this OBJ by FlightRotorBake. |
| Grab3D | https://grab3d.com/models/electronics/defibrillator/ | AED FBX with wall holder; embedded textures extracted; URP materials reused on the scaled `DeliveryAED` prop. The creator discloses procedural geometry and AI-assisted generator code |
| Kenney | https://kenney.nl/assets/city-kit-suburban | Three house FBXs, two tree FBXs, shared colour map and URP materials. Inje uses the original models for placement and approximate collision. The rural art pass replaces the visible groves with Wildfire Games trees and dresses selected houses with AirBridge farm meshes. |
| Kenney | https://kenney.nl/assets/city-kit-roads | Straight, bend and crossroad FBXs and colour map; URP preview material; assembled flat connection sample |
| Quaternius | https://quaternius.com/packs/universalbasecharacters.html | Free Standard Superhero Male body FBX and selected body/eye textures; URP preview materials; arms-lowered review pose; Part2Flight derives a static face-up pose and simple clothing overlay; no imported clothing/animation pack |

CC0 reference: https://creativecommons.org/publicdomain/zero/1.0/

Texture imports are capped at 1024px for this trial. Original archives remain in ignored `data/raw/asset-preview/`. No paid Source edition or Sketchfab content is included in these art imports. The separately adapted Part 2 flight controller has its own [source notice](../../../Drone/ThirdParty/UnityDroneControl/NOTICE.md). Geographic background attribution remains separately required and is displayed by the review scene.
