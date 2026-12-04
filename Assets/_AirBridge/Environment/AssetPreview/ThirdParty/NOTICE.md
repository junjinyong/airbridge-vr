# Third-party preview assets

These sources supply the desktop review scene. Inje practice and standalone flight reuse its aircraft, homes and character assets. The Solgae exhibition also uses the aircraft and character rig, with a skinned resident who waves and collects the kit. All five sources below state CC0-1.0. Retain the supplied licence texts and source receipts. The exhibition’s additional materials, forest and controller assets have [separate credits](../../../../StreamingAssets/AirBridgeLicenses/MountainDispatch.txt).

| Provider | Source | Selected content / modifications |
| --- | --- | --- |
| Innerscene | https://www.innerscene.com/tools/library/3d-parts/quadcopter-with-flight-electronics-a25968c1 | Original quadcopter GLB converted offline to OBJ/MTL; node transforms baked, normals regenerated, URP preview materials |
| Grab3D | https://grab3d.com/models/electronics/defibrillator/ | AED FBX with wall holder; embedded textures extracted; URP materials reused on the scaled `DeliveryAED` prop. The creator discloses procedural geometry and AI-assisted generator code |
| Kenney | https://kenney.nl/assets/city-kit-suburban | Three house FBXs, two tree FBXs and shared colour map; URP materials. Selected houses/trees also form the bounded training landscape, with baked tree clusters and approximate trunk/building colliders |
| Kenney | https://kenney.nl/assets/city-kit-roads | Straight, bend and crossroad FBXs and colour map; URP preview material; assembled flat connection sample |
| Quaternius | https://quaternius.com/packs/universalbasecharacters.html | Free Standard Superhero Male body FBX and selected body/eye textures; URP preview materials; arms-lowered review pose; Part2Flight derives a static face-up pose and simple clothing overlay; no imported clothing/animation pack |

CC0 reference: https://creativecommons.org/publicdomain/zero/1.0/

Texture imports are capped at 1024px for this trial. Original archives remain in ignored `data/raw/asset-preview/`. No paid Source edition or Sketchfab content is included in these art imports. The separately adapted Part 2 flight controller has its own [source notice](../../../Drone/ThirdParty/UnityDroneControl/NOTICE.md). Geographic background attribution remains separately required and is displayed by the review scene.
