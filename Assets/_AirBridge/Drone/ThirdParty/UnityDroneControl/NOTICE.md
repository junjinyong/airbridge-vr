# Unity Drone Control source

Source: https://github.com/mihasm/unity-drone-control
Revision: `8f9eb2d057da013aa736a13d5a442d304bad9c90`
Retrieved: 2026-11-19 UTC. Upstream README explicitly declares MIT; that revision has no standalone LICENSE file or copyright header. Preserve the original source and README declaration; no copyright owner/year has been invented.

[Kontrola3.cs.txt](Kontrola3.cs.txt) preserves the upstream text with the UTF-8 BOM removed. The [upstream README](Upstream-README.txt) contains the MIT declaration. The cascaded velocity, attitude and yaw loops, rotor force mixer and force-at-position approach in [QuadcopterPid.cs](../../QuadcopterPid.cs) derive from Kontrola3.

AirBridge added namespacing, shared command input, fixed-step timing, mass-aware gravity bias, bounds on integrals, tilt and thrust, resettable state and Unity 6 velocity APIs. It removed per-step logging and debug UI. [Payload response and active braking](../../../../../docs/project/architecture.md#part-2-physical-flight) are AirBridge adaptations. The model is educational, uncalibrated and uncertified.
