# CLAUDE.md

Site-specific mixed reality museum guide for Meta Quest 3/3S (AAU Medialogy P5). Handed out by museum staff like an audio guide; augments a physical artwork with 3D content and narration in full passthrough. The digital content supports the artwork and must never overshadow it.

Scope: ONE artwork in ONE room. The architecture must not block scaling to many rooms and artworks.

## Constraints

- **Design project, not engineering.** Use Meta XR SDK features and Building Blocks wherever possible. Keep custom code minimal and simple.
- **Unity 6000.6.2f1, C#, URP.** Meta XR SDK / MRUK v207 (see `Packages/manifest.json`).
- **No Quest Link** (developing on an M1 Mac). Testing means building to the device, so verify code compiles before asking for a device test.
- **Museum-owned headsets:** must work on any number of headsets with no per-device calibration and no visitor room scan.
- Scene Building Blocks already in place: Camera Rig, Passthrough, Real Hands, Passthrough Camera Access, MRUK, Room Model.

## Architecture

### Alignment
- QR codes are MRUK trackables (Scene Settings > Tracker Configuration > QR Code Tracking). They identify a location and give a 6DoF pose. Verified on Quest 3S with MRUK 207: works without experimental mode (only scene permission), also from a phone screen.
- Content is authored in "model space" against a room scan exported once as MRUK JSON (`SaveSceneToJsonString`), loaded in the editor with Data Source = Json.
- Runtime: `contentRoot = detectedMarkerPose * inverse(markerPoseInModel)`, constrained to yaw only.
- Optionally attach an `OVRSpatialAnchor` after alignment to keep content locked while QR tracking is off.
- Keep content within ~3 m of its marker (drift grows with distance), so each artwork gets its own marker.

### Museum -> Room -> Artwork station
- QR payloads: `<namespace>/<roomId>` (optional room code at the entrance) or `<namespace>/<roomId>/<artworkId>` (artwork label). The namespace is `dmd` for the museum and `test` for test setups; only namespaces on the detector's Inspector allowlist are accepted, everything else is ignored.
- Room ids are namespaced as `<namespace>_<roomId>` (e.g. `test_r01`), which is also the room's scene name.
- Poses taken from a room scan (marker poses) are stored relative to a gravity-aligned room frame derived from the floor anchor (`RoomFrame`), never in raw world/tracking coordinates.
- An artwork code loads its room if it isn't loaded, then aligns precisely at the station. A room code just loads the room early.
- `RoomManager` tracks `currentRoomId`. Same room: align only. Different room: unload old, load new additively (scene name = `roomId`), then align. Guard duplicate scans with an `isLoading` flag.
- Data: `RoomDefinition` ScriptableObject (roomId, scene ref, stations[]); `ArtworkStation` (artworkId, markerPoseInRoom, content ref). No Addressables in the prototype.
- Even with one room and one station, go through the catalog lookup. Never hardcode a single artwork.
- Room-level content is a bonus, never required to understand an artwork.

### User flow
Handout -> passthrough intro (practice scanning at the desk) -> enter room (optional room code) -> scan artwork label -> load room if needed -> align -> augmentation (narration + 3D) -> content fades, focus returns to the artwork -> next artwork / room -> return headset. If a code isn't found: subtle hint, preferably audio.

## Design principles
Avoid seductive details. Mayer & Moreno: weeding, signaling, aligning, off-loading (narration over on-screen text), no redundancy. Norman's signifiers and feedback for discoverability. Evaluation measures attention on the artwork vs. attention on the system, so flag anything that pulls attention away from the artwork.

## Event-driven architecture (mandatory)
This project is event driven. Decoupling is king. This is not a preference; every system follows it.

- Systems communicate ONLY through the static `core.EventSystem` (`Assets/Scripts/core/EventSystem.cs`). No direct references between systems, no `FindObjectOfType`/singleton lookups to reach into another system, no cross-system `[SerializeField]` wiring.
- A system raises events about what happened (e.g. a QR code was detected, a room finished loading, a station was aligned). Other systems subscribe and react. The raiser never knows who listens.
- Default to the passive side subscribing to events over the active side holding a reference and calling into it. Only reach for a direct reference inside a single feature (e.g. a component and its own child objects).
- All events live in the single `EventSystem.cs`, grouped by system under a comment header (QR, Rooms, Alignment, …). Add a new system's events as a new group there.
- Subscribe in `OnEnable`, unsubscribe in `OnDisable`, so loading and unloading room scenes never leaves dangling handlers.
- New features plug in by subscribing to existing events or adding new ones, not by editing other systems.

## Code conventions
- Add self-contained new code instead of growing existing classes.
- Give files real names and put them in folders under `Assets/Scripts/`; don't litter the root or `Assets/`.
- Expose tunable or guessed values (offsets, angles, timings) as serialized Inspector fields.
- Don't hand-edit scene/prefab YAML. Write the script and give clear in-editor setup steps instead.

## Git
- Work in feature branches; merge `main` into your branch before merging back. If in doubt, open a pull request.
- Large binaries (models, textures, audio, ML models) go through Git LFS (see `.gitattributes`).
- Only commit or push when explicitly asked.
