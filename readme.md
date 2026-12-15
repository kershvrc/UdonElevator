# Elevator Controller (VRChat UdonSharp)

A networked **UdonSharp** elevator controller for VRChat worlds supporting proximity-based auto-open outside doors, two door-sliding modes, VR-only button gating, button and arrival sound effects, interior elevator music, and floor arrival via teleportation or cab movement.

## Features

- **Outside Proximity Detection & Auto-Open:** Detects players entering an outside trigger zone (`OnPlayerTriggerEnter` / `OnPlayerTriggerExit`) and auto-opens doors when `skipCallAndAutoOpenInZone` is enabled (default `true`), with an optional auto-close timer once the zone is clear.
- **Two Door Animation Modes:**
  - `MeetInMiddle` — Doors meet closed in the center and slide outward in opposite directions to open.
  - `OneDirection` — Both doors slide in the same `openOffsetPerDoor` direction to open and return to close.
- **Button Controls & VR-Only Option:** Supports `buttonVrOnly` (`Networking.LocalPlayer.IsUserInVR()`) and optional button click audio (`AudioSource` + `AudioClip`).
- **Interior Elevator Music:** Plays a looping `AudioSource` while the local player is inside the elevator cab trigger (`SetLocalInsideElevator`).
- **Floor Arrival & Teleport / Cab Options:** Plays an arrival sound on floor arrival and supports relative cab-to-cab teleportation, a target floor spawn point, or moving a cab `Transform` toward a target local position.
- **Editor Prefab Builder:** Includes `ElevatorPrefabBuilder` (`Tools > VRChat > Build Elevator Rig Prefab`) to generate a starter `ElevatorRig.prefab` with doors, triggers, audio sources, and a pre-wired `ElevatorController`.

## Scripts

- `ElevatorController.cs` — Runtime UdonSharp behaviour (`[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]`).
- `Editor/ElevatorPrefabBuilder.cs` — Unity Editor menu script that generates `Assets/Prefabs/ElevatorRig.prefab`.

## Setup

1. Add `ElevatorController.cs` to your runtime scripts folder and `ElevatorPrefabBuilder.cs` to an `Editor` folder.
2. Wait for UdonSharp compilation to complete.
3. Click **Tools > VRChat > Build Elevator Rig Prefab** to create `Assets/Prefabs/ElevatorRig.prefab`, or wire `ElevatorController` to your own door meshes, triggers, and `AudioSource` components.
4. Hook up UI buttons or `VRCInteractable` events to `OnCallOrDoorButtonPressed()` or `OnArriveAtFloor()` as needed.

## Multi-Floor Tip: Second Cab vs. Moving One Cab

- **Second copy / destination cab + teleport (recommended for multi-floor setups):** Keep a destination cab/shaft at the target floor and teleport players using their local offset inside `sourceCabReference` into `targetCabReference` (or `targetFloorSpawn`), then play the arrival sound and open the doors.
- **Single moving cab:** Set `moveCabInsteadOfTeleport = true` and assign `movingCabRoot` and `movingCabTargetLocalPos` when moving a cab directly.

## Key Inspector Properties

| Section | Key Fields |
| --- | --- |
| **Doors & Animation** | `leftDoor`, `rightDoor`, `doorSlideMode`, `leftClosedLocalPos`, `rightClosedLocalPos`, `openOffsetPerDoor`, `doorSpeed`, `autoCloseDelay` |
| **Call & Proximity Behavior** | `skipCallAndAutoOpenInZone` (default `true`), `outsideProximityZone` |
| **Buttons & VR Options** | `buttonVrOnly`, `buttonAudioSource`, `buttonClickClip` |
| **Interior Music & Arrival** | `insideMusicSource`, `arrivalAudioSource`, `arrivalChimeClip` |
| **Optional Teleport / Second Cab** | `teleportOnArrive`, `sourceCabReference`, `targetCabReference`, `targetFloorSpawn`, `movingCabRoot`, `movingCabTargetLocalPos`, `moveCabInsteadOfTeleport` |

## License

MIT License

Copyright (c) 2026 kershvrc

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.