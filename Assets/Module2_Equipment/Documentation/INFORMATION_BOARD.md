# Module 2 – Laboratory information board (tableau d'affichage)

The wall board above the main workbench was redesigned for readability in VR. It is the former
`Interface/Main Display` (a dark 1.35 m x 0.76 m monitor with 18 to 24 mm body text and no
sections); it is now `Interface/Information Board`, built by
`Editor/Module2SceneBuilder.InformationBoard.cs`. Run **VR Science Lab > Module 2 > Build Lab
Scene** after pulling to regenerate the scene.

A browser rendering of the exact layout is in
[`INFORMATION_BOARD_PREVIEW.html`](INFORMATION_BOARD_PREVIEW.html) (open it in any browser). It is
a design preview generated from the builder's output, not a Unity screenshot.

## What the board shows

| Section | Content | Where |
|---|---|---|
| Laboratory information | Emblem, "VR Science Lab", "Module 2 / Scientific Equipment and Its Behavior", welcome message, BEGIN SESSION | dark blue header, always visible |
| Safety rules | Five numbered rules | card, top left |
| Equipment | Digital scale, heating station, thermometer, storage cabinet, each with its pictogram and purpose | card, top centre |
| Current status | Live state of the scale, heating plate, timer, thermometer, cabinet and robot, with a status dot | card, top right |
| How to use the equipment | Four steps: POINT, GRIP, TRIGGER, MEASURE, and the keyboard note | card, bottom left |
| Important notices | Four reminders | card, bottom right |

BEGIN SESSION switches the board to the **measurement summary** (live readings of the four
instruments, the table of recorded measurements, RECORD MEASUREMENT, CLEAR LOG, RESET INSTRUMENTS,
RESET LABORATORY). INFORMATION returns to the information view. These functions are the ones
the former display had; only their presentation changed.

The instrument names and purposes, the control instructions and the keyboard note are the texts
the former display showed. The safety rules and notices only state what the laboratory already
contains (goggles and lab coat signs, the hot surface sign of the heating station, the simplified
training model, the record and reset functions).

## Design

* **Size and place.** 2.20 m x 1.00 m, centred on the wall behind the workbench, lower edge at
  1.52 m, tilted 6 degrees toward the user. From the start position it is 1.5 m away, 74 degrees
  wide, and reaches from 3 degrees below to 32 degrees above eye level.
* **3D board.** Dark blue anodised frame with a brushed steel bezel, wall rails, a slim light bar
  above the board (brushed bar with a dim diffuser), and a steel name plaque on the lower rail.
  No glass cover, so nothing reflects on the text.
* **Colours.** White cards (#FAFCFD) on a light grey panel (#E6EBF0), dark blue header and
  headings (#0F2A4A), cyan accents (#18B7D4), dark slate body text (#1B2A39).
* **Typography.** TextMeshPro, LiberationSans SDF (the TextMeshPro default, a neutral sans-serif
  rendered as a distance field, so it stays sharp at any distance). One canvas unit is one
  millimetre on the wall, so a font size is the text height in millimetres:

  | Role | Size | At 1.5 m |
  |---|---|---|
  | Laboratory name | 74 mm bold | 2.8 degrees |
  | Section headings | 38 mm bold, capitals, letter-spaced | 1.5 degrees |
  | Body text, rules, notices, status | 27 to 30 mm | 1.0 to 1.1 degrees |
  | Captions, purposes, labels | 24 to 26 mm | 0.9 to 1.0 degree |

  Nothing is smaller than 24 mm. Every text has its own box, wrapping is explicit, no text can be
  truncated, and auto-sizing may shrink a text by at most 15 % as a safety net.
* **Contrast.** Lowest text contrast on the board is 5.9 : 1 (white on the red reset button);
  body text on cards is above 13 : 1. WCAG AA requires 4.5 : 1.
* **Pictograms.** Drawn by `ProceduralTextureFactory.BoardIcon` (no downloaded assets): emblem,
  one per section, one per instrument.

## GameObjects, components and scripts

| Item | Change |
|---|---|
| `Interface/Information Board` | Replaces `Interface/Main Display`. Children: `Frame`, `Bezel`, `Screen Backing`, `Wall Rail L/R`, `Wall Plate L/R`, `Light Bar`, `Name Plaque`, `Name Plaque Text`, `Accent Line L/R`, `Canvas` |
| `Canvas` | World space, 2200 x 1000 units at scale 0.001, `CanvasScaler`, `GraphicRaycaster`, `TrackedDeviceGraphicRaycaster`, event camera, light grey background `Image`, `WelcomePanel` |
| `Canvas/Header` | `Header Band`, `Header Accent`, `Emblem` (RawImage), `Kicker`, `Laboratory Name`, `Laboratory Subtitle`, `Header Divider` |
| `Canvas/Information View` | `Welcome Label`, `Welcome Message`, `Begin Button`, and the cards `Section SAFETY RULES`, `Section EQUIPMENT`, `Section CURRENT STATUS` (with `LabStatusPanel`), `Section HOW TO USE THE EQUIPMENT`, `Section IMPORTANT NOTICES` |
| `Canvas/Session View` | `Home Button`, four `Tile ...` cards, `Section RECORDED MEASUREMENTS`, `Collisions`, `Record Button`, `Clear Button`, `Reset Instruments Button`, `Reset Lab Button`, `MeasurementSummaryPanel` |
| Materials | New `Board_Frame`, `Board_LightDiffuser`; reused `Lab_BrushedSteel`, `Lab_DarkPlastic`, `Lab_AccentDim`, `UI_ScreenBacking` |
| Textures | New `Textures/Generated/Board_Icon_*.png` (11 pictograms) |
| `Scripts/UI/LabStatusPanel.cs` | New. Reads the public state of the equipment for the CURRENT STATUS section |
| `Scripts/UI/MeasurementSummaryPanel.cs` | Colour of the "no measurement yet" line, for the light background |
| `Editor/Module2SceneBuilder.InformationBoard.cs` | New. Builds the board |
| `Editor/Module2SceneBuilder.Interface.cs` | The old centre monitor is removed; canvas creation is shared (`CreateScreenCanvas`) |
| `Editor/Module2SceneBuilder.Materials.cs`, `ProceduralTextureFactory.cs` | Board materials and pictograms |
| `Tests/Runtime/Module2InformationBoardTests.cs` | New PlayMode tests |

Not touched: instrument logic, robot navigation, cabinet interactions, XR rig and controllers,
the two side consoles.

## Verification

Written on a machine without the Unity editor; checked with `Tools/HeadlessSim`, which executes
the real scene builder and scripts against a stand-in for the engine:

* the scene builds with 0 errors, and all earlier checks and tests still pass;
* 60 board checks: size, mounting height, clearance from the riser and the wall, facing and
  viewing angles, five section cards with consistent margins and gaps, every text at least 24 mm,
  every text fitting its box at full size with LiberationSans / Arial advance widths, no two texts
  overlapping, every text inside its card, contrast of every text against its background, the
  live status lines, and the session functions;
* the HTML preview, opened in a browser: 81 texts measured by the browser itself, none overflowing.

Still to confirm in Unity: the look of the frame, materials and light bar, and TextMeshPro's
own layout. `LabScene_InformationBoardIsOrganizedAndReadable` (Test Runner > PlayMode) asks
TextMeshPro for the real size of every text on both views and fails if one is truncated, wider
or taller than its box, or smaller than 24 mm.
