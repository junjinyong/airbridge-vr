# Third-party preview assets

These third-party visual assets are currently used in the desktop review scene. Planned use was approved; actual runtime integration and validation are tracked in `docs/project/status.md`. All five selected sources state CC0-1.0. Preserve supplied licence texts in each provider folder and the receipts in `data/processed/asset-preview/source-receipts.json`.

| Provider | Source | Selected content / modifications |
| --- | --- | --- |
| Innerscene | https://www.innerscene.com/tools/library/3d-parts/quadcopter-with-flight-electronics-a25968c1 | Original quadcopter GLB converted offline to OBJ/MTL; node transforms baked, normals regenerated, URP preview materials |
| Grab3D | https://grab3d.com/models/electronics/defibrillator/ | AED FBX with wall holder; embedded textures extracted; URP preview materials. Creator discloses procedural geometry and AI-assisted generator code |
| Kenney | https://kenney.nl/assets/city-kit-suburban | One house FBX and colour map; URP preview material |
| Kenney | https://kenney.nl/assets/city-kit-roads | Straight, bend and crossroad FBXs and colour map; URP preview material; assembled flat connection sample |
| Quaternius | https://quaternius.com/packs/universalbasecharacters.html | Free Standard Superhero Male body FBX and selected body/eye textures; URP preview materials; scene-only arms-lowered pose; no clothing/animations |

CC0 reference: https://creativecommons.org/publicdomain/zero/1.0/

Texture imports are capped at 1024px for this trial. Original archives remain in ignored `data/raw/asset-preview/`. No paid Source edition, third-party flight controller, or Sketchfab content is included. Geographic background attribution remains separately required and is displayed by the review scene.
