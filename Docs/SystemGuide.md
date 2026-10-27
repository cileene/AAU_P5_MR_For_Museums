# System Guide: QR stations, rooms and alignment

How to set up artworks and rooms, author content against a room scan, and test on the Quest.

---

## 1. How it works

A visitor looks at a QR label next to an artwork. The headset recognises the code, loads the room's content if needed, and places it so it lines up with the real artwork. Visitors never scan the room, and the headsets need no calibration.

```
QR label ──► QrCodeDetector ──► RoomManager ──► StationAligner ──► content appears
             (reads code)       (catalog,        (computes where
                                 loads scene)     the room is)
```

The QR code is a **known point in a known room**. During authoring we record where each QR label sits in the room. At runtime the headset sees the label, works out where the room must be, and moves the room's content there.

### Key terms

| Term | Meaning |
|---|---|
| **Room** | One physical room. Has an id (`test_r01`), a Unity scene with the same name, and a list of stations. |
| **Station** | One artwork in a room. Has an id (`a01`) and the pose of its QR label in the room. |
| **Room frame** | The room's coordinate system: origin on the scanned floor, level, with fixed axes. All authored positions are relative to it, so they hold in every session on every headset. |
| **Room scan** | A one-off scan of the room (MRUK JSON). Used **only for authoring**, never at runtime. |

---

## 2. QR codes

Format: `<namespace>/<room>` or `<namespace>/<room>/<artwork>`

| Example | Meaning |
|---|---|
| `dmd/r01/a03` | Museum (`dmd`), room `r01`, artwork `a03` → room id `dmd_r01` |
| `dmd/r01` | Room code (e.g. at the entrance); loads the room early, aligns nothing |
| `test/r01/a01` | Test setup (living room) → room id `test_r01` |

- Only namespaces in `QrCodeDetector` → **Allowed Namespaces** are accepted (default `dmd`, `test`). Everything else is ignored. Remove `test` for museum builds.
- The room id is `<namespace>_<room>` and is also the **scene name**.
- QR codes can be generated with any generator. A phone screen works for testing. For the museum, print on **matte** paper (glossy reflects).

---

## 3. Project layout

```
Assets/
  Scripts/
    core/        EventSystem (static). All events, grouped by system. The only way systems talk to each other
    qr/          QrPayload, QrCodeDetector
    rooms/       RoomCatalog, RoomDefinition, ArtworkStation, RoomManager
    alignment/   RoomFrame, StationAligner, StationAnchorer, RoomContentRoot, StationContent
    authoring/   StationCapture, RoomPreviewBaker, RoomScanPreview (authoring tools only)
  Data/
    Rooms/       RoomCatalog, <roomId>.asset, <roomId>_scan.json, <roomId>_<artwork>_marker.json, <roomId>_preview.asset
  Scenes/
    Test1_Scene  Runtime base scene (camera rig, MRUK, systems)
    Authoring    On-device capture + editor bake
    Rooms/       One scene per room (test_r01, …)
```

---

## 4. Adding a new room or artwork

You need: the Quest (developer mode, adb over USB or Wi-Fi), the printed or displayed QR code, and access to the physical room.

### Step 1: Put up the QR label
Place the label **next to the artwork, within ~3 m of all its content** (tracking drift grows with distance). Each artwork gets its own label. Once captured, the label must not move. If it does, redo Step 3.

### Step 2: Scan the room (on the headset)
On the Quest: **Settings → Physical Space → Space Setup**. Scan the room including walls, furniture and the artwork's wall. You only do this once per room, on the authoring headset.

### Step 3: Capture the marker (on the headset)
1. Open the **Authoring** scene. Check that MRUK has **Data Source = Device**, **Load Scene On Startup** on, and **QR Code Tracking** on.
2. **Build Profiles:** only `Authoring` in the scene list. Build And Run.
3. In the headset, look at the QR label from 30–50 cm for ~2 s until you hear the **click**.
4. Pull the files:
   ```
   adb pull /sdcard/Android/data/com.SomeGoodGames.AAU_P5_MR_For_Museums/files/ ~/Desktop/capture
   ```
   You get `<roomId>_scan.json` (the room) and `<roomId>_<artworkId>_marker.json` (the label's pose). For more artworks in the same room, scan each label in the same session; each one writes its own marker file.
5. Copy both into `Assets/Data/Rooms/`.

### Step 4: Create the data
In `Assets/Data/Rooms/` (right-click → Create → Museum):
1. **Room Definition** named after the room id (e.g. `dmd_r01`):
   - **Room Id**: `dmd_r01`. Leave **Scene Name** empty (defaults to the room id).
   - **Stations**: one per artwork. Set **Artwork Id**, then copy `markerPositionInRoom` and `markerEulerInRoom` from the marker JSON.
2. Add it to **RoomCatalog** → Rooms.

### Step 5: Bake the room preview (editor, once per scan)
1. Open the **Authoring** scene and set MRUK **Data Source = Json**, with the room's `_scan.json` in **Scene Jsons**.
2. On the object with **RoomPreviewBaker**, assign the Room Definition.
3. Press **Play**, wait for the room to appear, then click **Bake Room Preview**. The Console shows `[Bake] Saved …_preview.asset`.
4. Stop Play and set **Data Source back to Device**.

Options: **Include Ceiling** (off by default, so you can look in from above) and **Include Global Mesh** (the detailed scan surface).

### Step 6: Create the room scene
1. **File → New Scene → Empty**. Save it as `Assets/Scenes/Rooms/<roomId>.unity`. It must be **Empty**: no camera, light or MRUK (those live in the base scene).
2. Build this hierarchy (all at position and rotation 0, scale 1, unless it's content):
   ```
   RoomContentRoot      [RoomContentRoot: roomId = dmd_r01]
   ├── ScanPreview      [RoomScanPreview, Tag = EditorOnly]
   ├── Station_a01      [StationContent: artworkId = a01]
   │   └── (content for a01)
   └── Station_a02      [StationContent: artworkId = a02]
       └── (content for a02)
   ```
3. On **ScanPreview**, assign the baked `_preview` mesh and the Room Definition. The **EditorOnly** tag keeps it out of builds.
4. Turn **Gizmos** on in the Scene view. You see the room (white), the scan surface (yellow wireframe) and the QR labels (cyan).
5. Place content under each `Station_…` directly against the room. Save normally.

Content under a `StationContent` stays hidden until that station is aligned.

### Step 7: Register the scene
**Build Profiles:** the runtime base scene (`Test1_Scene`) at **index 0**, plus every room scene. Remove `Authoring`.

### Step 8: Test
See section 6.

---

## 5. Runtime base scene

`Test1_Scene` holds everything that lives for the whole visit:

- Building Blocks: Camera Rig, Passthrough, MRUK, etc.
- **MRUK**: **QR Code Tracking on**, **Load Scene On Startup off** (visitors have no room scan).
- A `Systems` object with:
  - **QrCodeDetector**: Allowed Namespaces.
  - **RoomManager**: Catalog = `RoomCatalog`.
  - **StationAligner**: Settle Seconds, Position Offset, Yaw Offset.
  - **StationAnchorer**: Localize Timeout Seconds, Min Position/Angle Delta.

Experimental mode is **not** needed for QR tracking (verified on Quest 3S, MRUK 207). The scene permission is enough; OVRManager requests it on startup.

### What happens on a scan
1. **Artwork code, room not loaded:** the current room scene is unloaded, the new one is loaded additively, then the station aligns.
2. **Artwork code, room already loaded:** align only.
3. **Room code:** load the room, no alignment.
4. **Unknown room or artwork:** `CodeNotFound` is raised (no feedback yet; planned: subtle audio hint).
5. Scans during loading are ignored.

Alignment follows the QR code for **Settle Seconds** (default 1.5 s) while its pose refines, then shows the station's content.

**StationAnchorer** then drops a local spatial anchor at the QR label, like a climber placing protection, and the room content hangs off it. This corrects drift right at the artwork and brings the content back after tracking loss (headset covered or put down) without a rescan. Re-scanning replaces the anchor; leaving the room removes it. Anchors are session-only: nothing is saved or shared.

---

## 6. Testing on the device

1. Build And Run the runtime scene (Development Build recommended).
2. Look at the QR label for ~2 s. Content should appear after ~1.5 s.
3. Walk around the artwork and check that the content stays put. Judge the offset in cm/degrees near the artwork and from ~2 m.

### Reading logs
Over **Wi-Fi adb**, Unity's Console can't attach to the player. Use the terminal:

```
adb logcat -d -s Unity | grep -E "\[QR\]|\[Rooms\]|\[Alignment\]|\[Anchor\]|\[Capture\]|anchor trackers|Unable to fully|World Lock"
```

- `-d` dumps what's in the buffer. Drop it to stream live.
- The Quest's log buffer only holds a **few minutes**, so read it right after testing.
- **Build And Run restarts adb** and kills any running `logcat`. Start it again after the build.
- Over USB, the Unity Console's player dropdown (needs a Development Build) or the **Android Logcat** package also work.

### Expected log lines
| Line | Meaning |
|---|---|
| `[QR] Detector ready. QRCodeTrackingSupported=True` | Detector is running and the device supports QR |
| `Configured anchor trackers: … QRCodeTrackingEnabled=True` | MRUK started QR tracking |
| `[QR] Trackable added: …` | MRUK sees a code (diagnostic) |
| `[QR] Scanned 'test/r01/a01' (room test_r01, artwork a01)` | Valid code recognised |
| `[QR] Ignored payload '…'` | Code doesn't match the format or namespace |
| `[Rooms] Loaded room 'test_r01'` | Room scene loaded |
| `[Rooms] No catalog entry for '…'` | Code not in the catalog |
| `[Alignment] Station 'test_r01/a01' aligned` | Content shown |
| `[Anchor] Placed at label …` / `[Anchor] Localized` | Local anchor dropped at the label and holding the content |
| `[Anchor] Tracking lost` / `regained` | Anchor temporarily not seen (e.g. headset covered); content snaps back on regain |
| `[Capture] Saved …` | Authoring capture written (Authoring scene) |

---

## 7. Troubleshooting

| Symptom | Likely cause / fix |
|---|---|
| No `[QR]` lines at all | QR Code Tracking not ticked on MRUK; or scene permission denied (check `adb shell dumpsys package com.SomeGoodGames.AAU_P5_MR_For_Museums \| grep USE_SCENE`). |
| `Unable to fully satisfy requested tracker configuration` | Device doesn't support QR tracking, or the permission is missing. As a last resort try OVRManager → Experimental + `adb shell setprop debug.oculus.experimentalEnabled 1`. |
| Code is never detected | Get closer (30–50 cm), hold still ~3 s, lower screen brightness, avoid glare, make the code bigger. Keep the headset on (taking it off pauses the app). |
| `Ignored payload` | Typo in the code, or namespace not in Allowed Namespaces. |
| `No catalog entry` | Room id or artwork id in the Room Definition doesn't match the code, or the room isn't in the RoomCatalog. |
| `Scene '…' is not in Build Settings` | Add the room scene to Build Profiles. |
| `[Anchor] Failed to create/localize` | The anchor couldn't be placed (poor tracking, low light). Content stays where the QR alignment put it; scan again to retry. |
| Content appears but is offset | Label moved since capture → redo Step 3. Content placed wrong → check it against the preview in the room scene. Small constant offset → StationAligner Position/Yaw Offset. |
| Content tilted | Shouldn't happen (alignment is yaw only). Check that `RoomContentRoot` and `Station_…` have rotation 0. |
| Preview room not visible in editor | Gizmos off in the Scene view, `ScanPreview` not at position 0, or the baked mesh isn't assigned. |
| Bake button greyed out | Only works in Play Mode. |
| `[Bake] No room with a floor loaded yet` | MRUK Data Source isn't Json, or the scan JSON isn't in Scene Jsons. Wait until the room appears. |
| Unity Console "Failed to connect" to player | Normal over Wi-Fi adb. Use `adb logcat` instead. |

---

## 8. For developers

### Events (`core.EventSystem`)
Systems never reference each other. They raise and subscribe to events (subscribe in `OnEnable`, unsubscribe in `OnDisable`). All events are declared in `Assets/Scripts/core/EventSystem.cs`, grouped by system.

| Event | Raised by | Payload |
|---|---|---|
| `QrCodeScanned` | QrCodeDetector | `QrPayload`, live marker `Transform` |
| `CodeNotFound` | RoomManager | `QrPayload` |
| `RoomLoaded` / `RoomUnloaded` | RoomManager | roomId |
| `StationRequested` | RoomManager | roomId, `ArtworkStation`, marker `Transform` |
| `RoomAligned` | StationAligner, StationAnchorer | roomId, room `Pose` (every frame while settling, then when the anchor moves) |
| `StationAligned` | StationAligner | roomId, artworkId |

New features plug in by subscribing. For example, a "not found" sound listens to `CodeNotFound`, and a fade-out starts on `StationAligned`.

### Alignment math
```
room pose = marker pose (world, live) × inverse(marker pose in room, captured)
```
The rotation is flattened to yaw only. The position is then solved so the marker point itself lines up exactly, which keeps the error smallest near the artwork. `RoomFrame` defines the room's coordinate system from the floor anchor (origin on the floor, level, fixed axes). Capture, bake and alignment all use it, so they always agree.

After alignment, `StationAnchorer` creates an `OVRSpatialAnchor` at the label's world pose and, while it is tracked, raises `RoomAligned` with `room pose = anchor pose × inverse(marker pose in room)`. `RoomContentRoot` doesn't know where the pose comes from: QR during settling, the anchor afterwards.

### Why the room scan isn't shipped
At runtime only the QR code is needed. The scan is an authoring aid: you can see the space while placing content, all stations in a room share one coordinate system, and a moved label only needs a recapture. For occlusion, use Meta's Depth API (live, and handles visitors walking by) rather than a static scan.
