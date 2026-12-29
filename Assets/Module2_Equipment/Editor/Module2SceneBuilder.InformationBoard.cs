using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace VRScienceLab.Module2.EditorTools
{
    // Laboratory information board (the "tableau d'affichage"): the large wall board above the
    // main workbench. It replaces the former dark "Main Display" monitor.
    //
    //   Interface/Information Board
    //   ├── Frame, Bezel, Screen Backing, Wall Mount, Light Bar, Name Plaque     3D board
    //   └── Canvas (world space, 2200 x 1000 units = 2.20 m x 1.00 m)              WelcomePanel
    //       ├── Header                 laboratory name, emblem (always visible)
    //       ├── Information View       welcome + BEGIN SESSION, and five section cards:
    //       │                          SAFETY RULES, EQUIPMENT, CURRENT STATUS (live),
    //       │                          HOW TO USE THE EQUIPMENT, IMPORTANT NOTICES
    //       └── Session View           measurement summary (live readings, table, actions)
    //
    // Typography. One canvas unit is one millimetre on the wall, so a font size is the height of
    // the text in millimetres. The board is read from about 1.5 m (the user's start position):
    //   title 74 mm, section headings 38 mm, body 28 to 30 mm, smallest text 24 mm.
    // 24 mm at 1.5 m is 0.9 degree of visual angle, about 18 pixels on a 20 pixel-per-degree headset.
    // Text never wraps unexpectedly or gets cut: every block has a fixed box, wrapping is explicit,
    // overflow is visible and auto-sizing may shrink a text by at most 15 % as a safety net.
    //
    // Colours: white cards on a light grey panel, dark blue header and headings, cyan accents.
    public static partial class Module2SceneBuilder
    {
        private const float BoardWidth = 2200f, BoardHeight = 1000f, BoardHeaderHeight = 190f;
        private const float BoardMargin = 40f, BoardGap = 30f;
        private const float BoardMinimumFontSize = 24f;

        // Board centre on the wall behind the workbench and its forward tilt toward the user.
        // The frame (6 cm rim) clears the cap of the workbench service riser (1.44 m) by about 2 cm.
        private static readonly Vector3 BoardCenter = new Vector3(0f, 2.02f, 1.115f);
        private const float BoardTiltDegrees = -6f;

        private static readonly Color BoardNavy = new Color(0.059f, 0.165f, 0.290f, 1f);       // #0F2A4A
        private static readonly Color BoardNavyLight = new Color(0.090f, 0.251f, 0.420f, 1f);  // #17406B
        private static readonly Color BoardPanel = new Color(0.902f, 0.922f, 0.941f, 1f);      // #E6EBF0
        private static readonly Color BoardCard = new Color(0.980f, 0.988f, 0.992f, 1f);       // #FAFCFD
        private static readonly Color BoardRule = new Color(0.827f, 0.863f, 0.894f, 1f);       // #D3DCE4
        private static readonly Color BoardCyan = new Color(0.094f, 0.718f, 0.831f, 1f);       // #18B7D4
        private static readonly Color BoardCyanLight = new Color(0.435f, 0.867f, 0.933f, 1f);  // #6FDDEE
        private static readonly Color BoardInk = new Color(0.106f, 0.165f, 0.224f, 1f);        // #1B2A39
        private static readonly Color BoardMuted = new Color(0.290f, 0.349f, 0.408f, 1f);      // #4A5968
        private static readonly Color BoardOnNavy = new Color(0.949f, 0.969f, 0.984f, 1f);     // #F2F7FB
        private static readonly Color BoardDanger = new Color(0.682f, 0.196f, 0.165f, 1f);     // #AE322A
        private static readonly Color BoardShadow = new Color(0.059f, 0.165f, 0.290f, 0.10f);

        private static Sprite boardDotSprite;

        // ------------------------------------------------------------------
        // Entry point
        // ------------------------------------------------------------------

        private static void BuildInformationBoard(BuildContext context, Transform interfaceRoot)
        {
            boardDotSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            RectTransform canvas = CreateInformationBoard(context.Palette, interfaceRoot);
            var welcomePanel = canvas.gameObject.AddComponent<WelcomePanel>();
            context.WelcomePanel = welcomePanel;

            BuildBoardHeader(canvas);

            RectTransform information = UiRect("Information View", canvas, 0f, 0f, BoardWidth, BoardHeight);
            BuildBoardInformationView(context, information, welcomePanel);

            RectTransform session = UiRect("Session View", canvas, 0f, 0f, BoardWidth, BoardHeight);
            BuildBoardSessionView(context, session, welcomePanel);

            SetReference(welcomePanel, "welcomeView", information.gameObject);
            SetReference(welcomePanel, "sessionView", session.gameObject);
            session.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------
        // 3D board: frame, bezel, wall mount, light bar, name plaque, canvas
        // ------------------------------------------------------------------

        private static RectTransform CreateInformationBoard(Palette palette, Transform parent)
        {
            GameObject root = CreateRoot("Information Board", parent, BoardCenter);
            root.transform.rotation = Quaternion.Euler(BoardTiltDegrees, 0f, 0f);

            const float scale = 0.001f;
            float width = BoardWidth * scale;
            float height = BoardHeight * scale;

            // Local frame: X to the right, Y up, +Z into the wall (away from the reader).
            // Frame: dark blue anodised body, 6 cm wider than the screen on every side.
            GameObject frame = MeshObject("Frame", root.transform, ProceduralMeshFactory.BevelBox(width + 0.12f, 0.05f, height + 0.12f, 0.03f, 0.008f), new Vector3(0f, 0f, 0.006f), palette.BoardFrame);
            frame.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            NoShadows(Box("Bezel", root.transform, new Vector3(0f, 0f, 0.005f), new Vector3(width + 0.024f, height + 0.024f, 0.004f), palette.BrushedSteel, false));
            NoShadows(Box("Screen Backing", root.transform, new Vector3(0f, 0f, 0.003f), new Vector3(width + 0.004f, height + 0.004f, 0.002f), palette.Screen, false));

            // Wall mount: two vertical rails behind the board.
            for (int side = -1; side <= 1; side += 2)
            {
                Box(side < 0 ? "Wall Rail L" : "Wall Rail R", root.transform, new Vector3(side * 0.62f, 0f, 0.095f), new Vector3(0.09f, height * 0.62f, 0.09f), palette.DarkPlastic, false);
                Box(side < 0 ? "Wall Plate L" : "Wall Plate R", root.transform, new Vector3(side * 0.62f, 0f, 0.142f), new Vector3(0.2f, height * 0.78f, 0.012f), palette.BrushedSteel, false);
            }

            // Slim light bar above the board: a brushed bar on two arms with a soft diffuser underneath.
            float barY = height * 0.5f + 0.125f;
            Transform lightBar = CreateChild("Light Bar", root.transform, new Vector3(0f, barY, -0.055f)).transform;
            GameObject bar = Bevel("Bar", lightBar, new Vector3(0f, -0.016f, 0f), new Vector3(width * 0.68f, 0.032f, 0.07f), 0.012f, 0.004f, palette.BrushedSteel);
            NoShadows(bar);
            NoShadows(Box("Diffuser", lightBar, new Vector3(0f, -0.019f, 0f), new Vector3(width * 0.68f - 0.06f, 0.006f, 0.046f), palette.BoardLight, false));
            for (int side = -1; side <= 1; side += 2)
            {
                NoShadows(Box(side < 0 ? "Arm L" : "Arm R", lightBar, new Vector3(side * width * 0.27f, -0.03f, 0.045f), new Vector3(0.018f, 0.018f, 0.11f), palette.BrushedSteel, false));
                NoShadows(Box(side < 0 ? "Bracket L" : "Bracket R", lightBar, new Vector3(side * width * 0.27f, -0.07f, 0.075f), new Vector3(0.04f, 0.08f, 0.012f), palette.BrushedSteel, false));
            }

            // Name plaque on the lower frame rail, between two thin accent lines.
            float plaqueY = -height * 0.5f - 0.033f;
            NoShadows(Box("Name Plaque", root.transform, new Vector3(0f, plaqueY, 0.0035f), new Vector3(0.44f, 0.036f, 0.004f), palette.BrushedSteel, false));
            CreateText("Name Plaque Text", root.transform, new Vector3(0f, plaqueY, 0.0012f), Vector3.zero, "LABORATORY INFORMATION", 0.2f, LabelTextColor, new Vector2(0.42f, 0.03f), FontStyles.Bold).characterSpacing = 12f;
            for (int side = -1; side <= 1; side += 2)
            {
                NoShadows(Box(side < 0 ? "Accent Line L" : "Accent Line R", root.transform, new Vector3(side * 0.62f, plaqueY, 0.004f), new Vector3(0.62f, 0.005f, 0.004f), palette.AccentDim, false));
            }

            RectTransform rect = CreateScreenCanvas(root.transform, new Vector2(BoardWidth, BoardHeight), scale, BoardPanel);
            return rect;
        }

        // ------------------------------------------------------------------
        // Building blocks of the board (coordinates in millimetres from the top-left corner)
        // ------------------------------------------------------------------

        /// <summary>
        /// Text block of the board. Wrapping is explicit, nothing is ever truncated, and
        /// auto-sizing may only shrink the text slightly (safety net against font metric
        /// differences), never below the smallest readable size.
        /// </summary>
        private static TextMeshProUGUI BoardText(string name, Transform parent, float x, float y, float width, float height, string text, float size, Color color,
            FontStyles style = FontStyles.Normal, TextAlignmentOptions alignment = TextAlignmentOptions.TopLeft, bool wrap = false)
        {
            TextMeshProUGUI tmp = UiText(name, parent, x, y, width, height, text, size, color, style, alignment);
            tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMax = size;
            tmp.fontSizeMin = Mathf.Max(BoardMinimumFontSize, size * 0.85f);
            tmp.extraPadding = true;
            return tmp;
        }

        private static RawImage BoardIcon(string name, Transform parent, float x, float y, float size, Texture2D texture)
        {
            RectTransform rect = UiRect(name, parent, x, y, size, size);
            var icon = rect.gameObject.AddComponent<RawImage>();
            icon.texture = texture;
            icon.color = Color.white;
            icon.raycastTarget = false;
            return icon;
        }

        private static Image BoardDot(string name, Transform parent, float x, float y, float size, Color color)
        {
            Image dot = UiImage(name, parent, x, y, size, size, color, false);
            if (boardDotSprite != null) dot.sprite = boardDotSprite;
            return dot;
        }

        /// <summary>White section card: pictogram, heading and a rule with a short cyan accent.</summary>
        private static RectTransform BoardSection(Transform parent, string title, ProceduralTextureFactory.BoardIconKind icon, float x, float y, float width, float height)
        {
            UiImage("Shadow " + title, parent, x, y + 5f, width, height, BoardShadow);
            Image card = UiImage("Section " + title, parent, x, y, width, height, BoardCard);

            Texture2D texture = ProceduralTextureFactory.BoardIcon(icon, BoardCard, BoardNavy, BoardOnNavy, BoardCyanLight);
            BoardIcon("Icon", card.transform, 28f, 22f, 62f, texture);
            TextMeshProUGUI heading = BoardText("Heading", card.transform, 106f, 28f, width - 136f, 50f, title, 38f, BoardNavy, FontStyles.Bold, TextAlignmentOptions.Left);
            heading.characterSpacing = 3f;
            UiImage("Rule", card.transform, 28f, 96f, width - 56f, 3f, BoardRule, false);
            UiImage("Rule Accent", card.transform, 28f, 96f, 110f, 3f, BoardCyan, false);
            return (RectTransform)card.transform;
        }

        /// <summary>Board button: coloured plate with a bold label in the given colour.</summary>
        private static Button BoardButton(string name, Transform parent, float x, float y, float width, float height, string label, Color color, Color labelColor, float fontSize)
        {
            Button button = UiButton(name, parent, x, y, width, height, label, color, fontSize);
            var text = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (text != null)
            {
                text.color = labelColor;
                text.characterSpacing = 3f;
                text.fontSizeMin = Mathf.Max(BoardMinimumFontSize, fontSize * 0.8f);
                text.overflowMode = TextOverflowModes.Overflow;
                text.textWrappingMode = TextWrappingModes.NoWrap;
            }

            return button;
        }

        // ------------------------------------------------------------------
        // Header (always visible): laboratory information
        // ------------------------------------------------------------------

        private static void BuildBoardHeader(RectTransform canvas)
        {
            RectTransform header = UiRect("Header", canvas, 0f, 0f, BoardWidth, BoardHeaderHeight + 6f);
            UiImage("Header Band", header, 0f, 0f, BoardWidth, BoardHeaderHeight, BoardNavy, false);
            UiImage("Header Accent", header, 0f, BoardHeaderHeight, BoardWidth, 6f, BoardCyan, false);

            Texture2D emblem = ProceduralTextureFactory.BoardIcon(ProceduralTextureFactory.BoardIconKind.Emblem, BoardNavy, BoardNavyLight, BoardOnNavy, BoardCyanLight);
            BoardIcon("Emblem", header, 44f, 38f, 114f, emblem);

            BoardText("Kicker", header, 184f, 24f, 900f, 34f, "LABORATORY INFORMATION", 26f, BoardCyanLight, FontStyles.Bold, TextAlignmentOptions.Left).characterSpacing = 12f;
            BoardText("Laboratory Name", header, 182f, 54f, 940f, 88f, "VR Science Lab", 74f, BoardOnNavy, FontStyles.Bold, TextAlignmentOptions.Left);
            BoardText("Laboratory Subtitle", header, 184f, 140f, 940f, 38f, "Module 2   |   Scientific Equipment and Its Behavior", 28f, BoardOnNavy, FontStyles.Normal, TextAlignmentOptions.Left);
            UiImage("Header Divider", header, 1150f, 34f, 3f, BoardHeaderHeight - 68f, BoardNavyLight, false);
        }

        // ------------------------------------------------------------------
        // Information view: welcome, safety, equipment, status, instructions, notices
        // ------------------------------------------------------------------

        private static void BuildBoardInformationView(BuildContext context, RectTransform view, WelcomePanel welcomePanel)
        {
            // ---- Welcome message and session button, in the header.
            BoardText("Welcome Label", view, 1186f, 34f, 560f, 32f, "WELCOME", 24f, BoardCyanLight, FontStyles.Bold, TextAlignmentOptions.Left).characterSpacing = 12f;
            TextMeshProUGUI welcome = BoardText("Welcome Message", view, 1186f, 70f, 570f, 84f, "Read the safety rules, then begin your measurement session.", 30f, BoardOnNavy, FontStyles.Normal, TextAlignmentOptions.TopLeft, true);
            welcome.lineSpacing = 6f;
            Button begin = BoardButton("Begin Button", view, 1790f, 48f, 370f, 96f, "BEGIN SESSION", BoardCyan, BoardNavy, 36f);
            OnClick(begin, welcomePanel.BeginSession);

            float rowA = BoardHeaderHeight + 6f + 26f;      // 222
            const float rowAHeight = 398f;
            float rowB = rowA + rowAHeight + 28f;           // 648
            float rowBHeight = BoardHeight - BoardMargin - rowB; // 312

            // ---- SAFETY RULES
            const float safetyWidth = 640f;
            RectTransform safety = BoardSection(view, "SAFETY RULES", ProceduralTextureFactory.BoardIconKind.Safety, BoardMargin, rowA, safetyWidth, rowAHeight);
            string[] rules =
            {
                "Wear safety goggles and a lab coat",
                "Never touch the heating surface",
                "Switch the heater OFF after use",
                "Carry one glass object at a time",
                "Put equipment back in the cabinet",
            };
            for (int i = 0; i < rules.Length; i++)
            {
                float y = 114f + i * 54f;
                BoardDot("Rule Badge " + (i + 1), safety, 30f, y, 38f, BoardNavy);
                BoardText("Rule Number " + (i + 1), safety, 30f, y, 38f, 38f, (i + 1).ToString(), 24f, BoardOnNavy, FontStyles.Bold, TextAlignmentOptions.Center);
                BoardText("Rule " + (i + 1), safety, 84f, y, safetyWidth - 112f, 38f, rules[i], 29f, BoardInk, FontStyles.Normal, TextAlignmentOptions.Left);
            }

            // ---- EQUIPMENT
            const float equipmentWidth = 760f;
            float equipmentX = BoardMargin + safetyWidth + BoardGap;
            RectTransform equipment = BoardSection(view, "EQUIPMENT", ProceduralTextureFactory.BoardIconKind.Equipment, equipmentX, rowA, equipmentWidth, rowAHeight);
            string[] names = { "Digital scale", "Heating station", "Thermometer", "Storage cabinet" };
            string[] purposes =
            {
                "Mass of a sample, with tare",
                "Hot plate up to 300 °C with a built-in timer",
                "Sample temperature by probe",
                "Glassware to take out and put back",
            };
            ProceduralTextureFactory.BoardIconKind[] equipmentIcons =
            {
                ProceduralTextureFactory.BoardIconKind.Scale, ProceduralTextureFactory.BoardIconKind.Heating,
                ProceduralTextureFactory.BoardIconKind.Thermometer, ProceduralTextureFactory.BoardIconKind.Cabinet,
            };
            for (int i = 0; i < names.Length; i++)
            {
                float y = 110f + i * 70f;
                Texture2D icon = ProceduralTextureFactory.BoardIcon(equipmentIcons[i], BoardCard, BoardCard, BoardNavy, BoardCyan);
                BoardIcon("Equipment Icon " + (i + 1), equipment, 28f, y + 2f, 56f, icon);
                BoardText("Equipment Name " + (i + 1), equipment, 100f, y, equipmentWidth - 130f, 34f, names[i], 29f, BoardNavy, FontStyles.Bold, TextAlignmentOptions.Left);
                BoardText("Equipment Purpose " + (i + 1), equipment, 100f, y + 34f, equipmentWidth - 130f, 30f, purposes[i], 25f, BoardMuted, FontStyles.Normal, TextAlignmentOptions.Left);
            }

            // ---- CURRENT STATUS (live)
            float statusX = equipmentX + equipmentWidth + BoardGap;
            float statusWidth = BoardWidth - BoardMargin - statusX;
            RectTransform status = BoardSection(view, "CURRENT STATUS", ProceduralTextureFactory.BoardIconKind.Status, statusX, rowA, statusWidth, rowAHeight);
            string[] statusNames = { "Digital scale", "Heating plate", "Timer", "Thermometer", "Storage cabinet", "Assistant robot" };
            string[] statusDefaults = { "OFF", "OFF   20.0 °C", "IDLE", "OFF", "CLOSED", "READY" };
            var statusValues = new Object[LabStatusPanel.LineCount];
            var statusDots = new Object[LabStatusPanel.LineCount];
            for (int i = 0; i < statusNames.Length; i++)
            {
                float y = 112f + i * 46f;
                statusDots[i] = BoardDot("Status Dot " + (i + 1), status, 32f, y + 10f, 16f, new Color(0.60f, 0.65f, 0.70f, 1f));
                BoardText("Status Name " + (i + 1), status, 62f, y, 240f, 36f, statusNames[i], 27f, BoardInk, FontStyles.Normal, TextAlignmentOptions.Left);
                statusValues[i] = BoardText("Status Value " + (i + 1), status, 296f, y, statusWidth - 326f, 36f, statusDefaults[i], 27f, BoardNavy, FontStyles.Bold, TextAlignmentOptions.Right);
            }

            var statusPanel = status.gameObject.AddComponent<LabStatusPanel>();
            SetReference(statusPanel, "digitalScale", context.Scale);
            SetReference(statusPanel, "hotPlate", context.HotPlate);
            SetReference(statusPanel, "stopwatch", context.Stopwatch);
            SetReference(statusPanel, "thermometer", context.Thermometer);
            SetReference(statusPanel, "cabinet", context.Cabinet);
            SetReference(statusPanel, "robot", context.Robot);
            SetReferences(statusPanel, "valueTexts", statusValues);
            SetReferences(statusPanel, "statusDots", statusDots);

            // ---- HOW TO USE THE EQUIPMENT (four steps)
            const float stepsWidth = 1100f;
            RectTransform steps = BoardSection(view, "HOW TO USE THE EQUIPMENT", ProceduralTextureFactory.BoardIconKind.Instructions, BoardMargin, rowB, stepsWidth, rowBHeight);
            string[] stepTitles = { "POINT", "GRIP", "TRIGGER", "MEASURE" };
            string[] stepTexts =
            {
                "Aim the controller ray at a button or an object",
                "Press buttons, open cabinet doors, grab objects",
                "Click the buttons of the screens",
                "Put the sample on the pan, the plate or the dock",
            };
            const float stepWidth = 245f, stepGap = 20f;
            for (int i = 0; i < stepTitles.Length; i++)
            {
                float x = 30f + i * (stepWidth + stepGap);
                BoardDot("Step Badge " + (i + 1), steps, x, 110f, 44f, BoardCyan);
                BoardText("Step Number " + (i + 1), steps, x, 110f, 44f, 44f, (i + 1).ToString(), 27f, BoardNavy, FontStyles.Bold, TextAlignmentOptions.Center);
                BoardText("Step Title " + (i + 1), steps, x + 56f, 112f, stepWidth - 56f, 40f, stepTitles[i], 30f, BoardNavy, FontStyles.Bold, TextAlignmentOptions.Left).characterSpacing = 4f;
                TextMeshProUGUI stepText = BoardText("Step Text " + (i + 1), steps, x, 160f, stepWidth, 96f, stepTexts[i], 26f, BoardInk, FontStyles.Normal, TextAlignmentOptions.TopLeft, true);
                stepText.lineSpacing = 4f;
                if (i > 0) UiImage("Step Divider " + i, steps, x - stepGap * 0.5f - 1f, 114f, 2f, 140f, BoardRule, false);
            }

            BoardText("Keyboard Note", steps, 30f, 266f, stepsWidth - 60f, 32f, "No headset: Enter begins, F1 - F10 operate the instruments, Home resets.", 24f, BoardMuted, FontStyles.Normal, TextAlignmentOptions.Left);

            // ---- IMPORTANT NOTICES
            float noticesX = BoardMargin + stepsWidth + BoardGap;
            float noticesWidth = BoardWidth - BoardMargin - noticesX;
            RectTransform notices = BoardSection(view, "IMPORTANT NOTICES", ProceduralTextureFactory.BoardIconKind.Notices, noticesX, rowB, noticesWidth, rowBHeight);
            string[] noticeTexts =
            {
                "Training simulation: readings follow simplified models.",
                "RECORD MEASUREMENT stores the current readings.",
                "RESET LABORATORY puts every object back in place.",
                "Left screen: samples.   Right screen: assistant robot.",
            };
            for (int i = 0; i < noticeTexts.Length; i++)
            {
                float y = 112f + i * 47f;
                UiImage("Notice Bullet " + (i + 1), notices, 32f, y + 12f, 14f, 14f, BoardCyan, false);
                BoardText("Notice " + (i + 1), notices, 64f, y, noticesWidth - 94f, 38f, noticeTexts[i], 28f, BoardInk, FontStyles.Normal, TextAlignmentOptions.Left);
            }
        }

        // ------------------------------------------------------------------
        // Session view: measurement summary
        // ------------------------------------------------------------------

        private static void BuildBoardSessionView(BuildContext context, RectTransform view, WelcomePanel welcomePanel)
        {
            // ---- Header: what this view is, and the way back to the information.
            BoardText("Session Label", view, 1186f, 34f, 560f, 32f, "MEASUREMENT SESSION", 24f, BoardCyanLight, FontStyles.Bold, TextAlignmentOptions.Left).characterSpacing = 12f;
            TextMeshProUGUI intro = BoardText("Session Message", view, 1186f, 70f, 570f, 84f, "Live readings and the measurements you record.", 30f, BoardOnNavy, FontStyles.Normal, TextAlignmentOptions.TopLeft, true);
            intro.lineSpacing = 6f;
            Button home = BoardButton("Home Button", view, 1790f, 48f, 370f, 96f, "INFORMATION", BoardPanel, BoardNavy, 36f);
            OnClick(home, welcomePanel.ShowWelcome);

            float top = BoardHeaderHeight + 6f + 26f; // 222
            float inner = BoardWidth - 2f * BoardMargin;

            // ---- Live readings: four tiles.
            string[] captions = { "DIGITAL SCALE", "HEATING STATION", "STATION TIMER", "THERMOMETER" };
            string[] defaults = { "OFF", "20.0 °C", "00:00.00", "OFF" };
            var values = new TextMeshProUGUI[captions.Length];
            const float tileGap = 24f, tileHeight = 134f;
            float tileWidth = (inner - tileGap * 3f) / 4f;
            for (int i = 0; i < captions.Length; i++)
            {
                float x = BoardMargin + i * (tileWidth + tileGap);
                UiImage("Tile Shadow " + captions[i], view, x, top + 5f, tileWidth, tileHeight, BoardShadow);
                Image tile = UiImage("Tile " + captions[i], view, x, top, tileWidth, tileHeight, BoardCard);
                UiImage("Tile Accent", tile.transform, 0f, 22f, 8f, tileHeight - 44f, BoardCyan, false);
                BoardText("Caption", tile.transform, 34f, 18f, tileWidth - 60f, 34f, captions[i], 26f, BoardMuted, FontStyles.Bold, TextAlignmentOptions.Left).characterSpacing = 6f;
                values[i] = BoardText("Value", tile.transform, 34f, 54f, tileWidth - 60f, 70f, defaults[i], 58f, BoardNavy, FontStyles.Bold, TextAlignmentOptions.Left);
                values[i].fontSizeMin = 36f;
            }

            // ---- Recorded measurements.
            float tableY = top + tileHeight + 24f;      // 380
            const float tableHeight = 430f;
            RectTransform table = BoardSection(view, "RECORDED MEASUREMENTS", ProceduralTextureFactory.BoardIconKind.Measurements, BoardMargin, tableY, inner, tableHeight);
            TextMeshProUGUI statistics = BoardText("Statistics", table, inner * 0.5f, 34f, inner * 0.5f - 30f, 40f, "Entries 0 / 8", 28f, BoardNavy, FontStyles.Bold, TextAlignmentOptions.Right);
            BoardText("Table Header", table, 30f, 108f, inner - 60f, 34f,
                "#<pos=8%>SAMPLE<pos=40%>MASS<pos=58%>SAMPLE TEMP<pos=74%>PLATE TEMP<pos=89%>TIME", 25f, BoardMuted, FontStyles.Bold, TextAlignmentOptions.Left).characterSpacing = 3f;
            // Eight rows at most (the log's limit): 27 mm text on a 34 mm pitch.
            TextMeshProUGUI rows = BoardText("Table", table, 30f, 146f, inner - 60f, 276f, string.Empty, 27f, BoardInk);
            rows.lineSpacing = 11f;

            // ---- Collision line and actions.
            float footerY = tableY + tableHeight + 10f;  // 820
            TextMeshProUGUI collisions = BoardText("Collisions", view, BoardMargin + 6f, footerY, inner - 12f, 34f, "Collisions 0     Drop or place an object to see the last impact", 26f, BoardMuted, FontStyles.Normal, TextAlignmentOptions.Left);

            float buttonY = footerY + 46f;               // 866
            float buttonHeight = BoardHeight - BoardMargin - buttonY; // 94
            const float buttonGap = 24f;
            float wide = (inner - buttonGap * 3f - 360f) / 3f;
            float x0 = BoardMargin;
            Button record = BoardButton("Record Button", view, x0, buttonY, wide, buttonHeight, "RECORD MEASUREMENT", BoardCyan, BoardNavy, 32f);
            Button clear = BoardButton("Clear Button", view, x0 + wide + buttonGap, buttonY, 360f, buttonHeight, "CLEAR LOG", BoardNavy, BoardOnNavy, 32f);
            Button resetInstruments = BoardButton("Reset Instruments Button", view, x0 + wide + 360f + buttonGap * 2f, buttonY, wide, buttonHeight, "RESET INSTRUMENTS", BoardNavy, BoardOnNavy, 32f);
            Button resetLab = BoardButton("Reset Lab Button", view, x0 + wide * 2f + 360f + buttonGap * 3f, buttonY, wide, buttonHeight, "RESET LABORATORY", BoardDanger, BoardOnNavy, 32f);
            OnClick(record, context.MeasurementLog.RecordMeasurement);
            OnClick(clear, context.MeasurementLog.Clear);
            OnClick(resetInstruments, context.ResetController.ResetInstruments);
            OnClick(resetLab, context.ResetController.ResetLab);

            var summary = view.gameObject.AddComponent<MeasurementSummaryPanel>();
            SetReference(summary, "log", context.MeasurementLog);
            SetReference(summary, "digitalScale", context.Scale);
            SetReference(summary, "hotPlate", context.HotPlate);
            SetReference(summary, "stopwatch", context.Stopwatch);
            SetReference(summary, "thermometer", context.Thermometer);
            SetReference(summary, "scaleText", values[0]);
            SetReference(summary, "hotPlateText", values[1]);
            SetReference(summary, "stopwatchText", values[2]);
            SetReference(summary, "thermometerText", values[3]);
            SetReference(summary, "tableText", rows);
            SetReference(summary, "statisticsText", statistics);
            SetReference(summary, "collisionText", collisions);
        }
    }
}
