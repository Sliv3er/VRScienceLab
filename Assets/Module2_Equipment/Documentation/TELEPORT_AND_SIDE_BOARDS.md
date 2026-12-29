# Teleportation fix and side board redesign

Two corrections to the laboratory scene. Nothing else in the project was changed.

## How to get them into your scene

The scene is generated, so the corrections arrive through the builder. Two ways:

| Menu (VR Science Lab > Module 2) | What it does |
|---|---|
| **Update Open Scene (Teleport + Side Boards)** | Patches the scene that is open. It adds the teleportation surface and replaces only the two side boards. Every other object, including changes made by hand, stays as it is. The scene is saved. |
| **Build Lab Scene** | Generates the whole scene again. It now contains both corrections. Changes made by hand in the old scene are lost. |

Use the first one if the scene was edited by hand. It can be run as often as needed.

## 1. Teleportation

### Cause

The player's side of teleportation was always complete. The Starter Assets rig carries a
Teleport Interactor on each controller, the script that shows it while the thumbstick is
pushed forward, and a Teleportation Provider.

The scene's side was missing. The teleport ray only accepts a **teleportation interactable**
on **interaction layer 31**, and the builder never created one. `Build Lab Scene` starts from an
empty scene every time, so a Teleportation Area added by hand in Unity is deleted by the next
build. After the latest changes were pulled and the scene was built again, the ray had nothing
valid to land on: it appears, stays invalid, and releasing the stick does nothing.

### Fix

`Editor/Module2SceneBuilder.Teleportation.cs` adds one object to the scene:

```
Teleportation Area                 (root object)
└── TeleportationArea
      Colliders              the BoxCollider of Environment/.../Floor
      Interaction Layer Mask layer 31 only
      Teleportation Provider XR Origin (XR Rig)/Locomotion/Teleportation
      Teleport Trigger       On Select Exited (release the stick)
```

* The Floor object is not modified. The area only references its collider.
* The XR rig, its interactors, input actions and locomotion providers are not modified.
* Furniture, walls and screen stands are ordinary colliders, so they stop the ray. The user
  can only land on open floor.
* The Near-Far interactors (grab and UI) are on the Default interaction layer, so they cannot
  select the floor. Every other interactable stays on the Default layer.
* A Teleportation Area added by hand is kept. If it is on the wrong interaction layer or has
  no provider, those two settings are repaired. If it already uses the floor, no second
  surface is created.
* The builder prints what it found. If the rig has no Teleport Interactor or no provider
  (Starter Assets not imported), the Console says so.

### How to teleport

| Device | Gesture |
|---|---|
| Headset controllers | Push the **right** thumbstick forward, aim the curve at the floor, release. Grip cancels. |
| XR Interaction Simulator (keyboard) | Hold **I**, aim, release **I**. **G** cancels. |

The left thumbstick moves the player continuously. That is the Starter Assets default
(`Smooth Motion Enabled` on the left controller's `Controller Input Action Manager`) and was
not changed.

## 2. Side boards

The two boards on floor stands, left and right of the workbench.

| | Left | Right |
|---|---|---|
| GameObject | `Interface/Sample Console` | `Interface/Robot Console` |
| Stand | `Interface/Stand` (first) | `Interface/Stand` (second) |
| Canvas | `Canvas`, world space, 1200 x 1000 units of 1 mm | same |
| Script on the canvas | `SampleManagerPanel` | `RobotControlPanel` |
| Other script | | `StatusTextDisplay` on the search report text |
| Builder | `BuildSampleConsole` | `BuildRobotConsole` |

Both are built in `Editor/Module2SceneBuilder.Consoles.cs`.

### What changed

| | Before | Now |
|---|---|---|
| Size | 1.00 m x 0.75 m | 1.20 m x 1.00 m, centre 1.62 m above the floor |
| Housing | black plastic box | dark blue frame, steel bezel, name plaque: the construction of the main board |
| Screen | dark, flat | light grey panel, dark blue header band with pictogram and title |
| Sections | small grey captions | white cards with a heading and a cyan mark |
| Smallest text | 20 mm, could be cut off | 24 mm, never cut off |
| Button labels | 20 to 27 mm | 24 to 28 mm |
| Colours | own dark palette | the palette of the main board |

The two layouts differ. The sample console is a column of four task cards (create, selected
sample, move, size). The robot console has three status tiles, one large card of destinations
and controls, the command line, and the search card.

### What did not change

* Every button keeps its name and calls the same method with the same argument.
* `SampleManagerPanel`, `RobotControlPanel` and `StatusTextDisplay` are unchanged, and so are
  `SampleManager`, `LabAssistantRobot` and `LabDirectory`.
* All texts are still there: sample count, selected sample data, messages, robot state,
  destination, distance, NavMesh state, last command, search report.
* The robot console still highlights the button of the current destination.
* Position, orientation, stands, colliders and NavMesh obstacles of the stands.
* The main information board: its generated layout is byte for byte the same as before.

`SIDE_BOARDS_PREVIEW.html` shows both boards as generated, with live content. Open it in a
browser.

## Files

| File | Change |
|---|---|
| `Editor/Module2SceneBuilder.Teleportation.cs` | New. Teleportation surface, and the in-place update command |
| `Editor/Module2SceneBuilder.Consoles.cs` | New. The two side boards |
| `Editor/Module2SceneBuilder.Interface.cs` | The old console code and its dark palette are removed. The shared canvas and UI helpers stay |
| `Editor/Module2SceneBuilder.cs` | Calls the teleportation step after the XR rig is created |
| `Editor/ProceduralTextureFactory.cs` | Robot pictogram. Header pictograms get their own texture files |
| `Tests/Runtime/Module2TeleportAndSideBoardTests.cs` | New PlayMode tests |
| `Tests/Runtime/*.asmdef` | Reference to `Unity.XR.CoreUtils` for the tests |

No runtime script was changed.

## Verification

In Unity: Window > General > Test Runner > PlayMode. `Module2TeleportAndSideBoardTests` has
four tests: the floor is a teleportation surface, the Teleport Interactors can reach it, a
teleport request moves the XR Origin, and the side boards share the design of the main board
with every text readable and every button wired.

Without Unity (`Tools/HeadlessSim`, see its README):

```
powershell -ExecutionPolicy Bypass -File Tools/HeadlessSim/run-headless-sim.ps1 -StarterAssets
powershell -ExecutionPolicy Bypass -File Tools/HeadlessSim/run-headless-sim.ps1 -StarterAssets -UpdateInPlace
```

The first builds the scene. The second also patches the built scene in place three times,
once with a hand-made Teleportation Area on the floor. Both then run the same checks:

* the teleport gesture on the simulated Starter Assets rig: six jumps around the laboratory,
  three invalid targets (bench top, wall, island table), cancel with grip, left hand, and a
  grab afterwards;
* the same checks run against the previous commit fail with "0 teleportation surfaces";
* both side boards: size, design, margins, no overlap, every text fits, contrast, and every
  button wired and inside its screen;
* the main board output compared with the previous commit.

The simulator is a stand-in for Unity. It checks the wiring and the logic. It does not replace
a run in the editor with a headset.
