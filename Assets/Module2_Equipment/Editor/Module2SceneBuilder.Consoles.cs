using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace VRScienceLab.Module2.EditorTools
{
    // The two side boards on floor stands, left and right of the workbench:
    //   Interface/Sample Console   sample management (create / select / remove / move / scale)
    //   Interface/Robot Console    laboratory assistant robot and "find in the laboratory"
    //
    // They use the visual language of the laboratory information board (dark blue frame and
    // header, white cards on a light grey panel, cyan accents, the same text and button helpers)
    // but each keeps its own layout. Their functions, button names and wiring are unchanged:
    // every button calls the same method as before.
    //
    // Size: 1.20 m x 1.00 m (1200 x 1000 canvas units of one millimetre). Smallest text 24 mm,
    // button labels 24 to 28 mm, live values 40 to 50 mm.
    public static partial class Module2SceneBuilder
    {
        private const float ConsoleWidth = 1200f, ConsoleHeight = 1000f, ConsoleHeaderHeight = 120f;
        private const float ConsoleMargin = 36f, ConsolePadding = 22f, ConsoleGap = 14f;
        private const float ConsoleCenterHeight = 1.62f;

        // Light button of the consoles: light plate with a dark blue label.
        private static readonly Color ConsoleButtonLight = new Color(0.827f, 0.863f, 0.894f, 1f); // #D3DCE4

        private static float ConsoleInner => ConsoleWidth - 2f * ConsoleMargin;
        private static float ConsoleCardInner => ConsoleInner - 2f * ConsolePadding;

        // ------------------------------------------------------------------
        // 3D console: frame, bezel, name plaque, floor stand, canvas
        // ------------------------------------------------------------------

        private static RectTransform CreateConsole(Palette palette, Transform parent, string name, string plaque, float x, float z, float yaw)
        {
            var screenCenter = new Vector3(x, ConsoleCenterHeight, z);
            GameObject root = CreateRoot(name, parent, screenCenter);
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            const float scale = 0.001f;
            float width = ConsoleWidth * scale;
            float height = ConsoleHeight * scale;

            // Same construction as the information board: dark blue frame, steel bezel, dark backing.
            GameObject frame = MeshObject("Frame", root.transform, ProceduralMeshFactory.BevelBox(width + 0.09f, 0.045f, height + 0.09f, 0.025f, 0.007f), new Vector3(0f, 0f, 0.006f), palette.BoardFrame);
            frame.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            NoShadows(Box("Bezel", root.transform, new Vector3(0f, 0f, 0.005f), new Vector3(width + 0.02f, height + 0.02f, 0.004f), palette.BrushedSteel, false));
            NoShadows(Box("Screen Backing", root.transform, new Vector3(0f, 0f, 0.003f), new Vector3(width + 0.004f, height + 0.004f, 0.002f), palette.Screen, false));

            // Name plaque on the lower frame rail, between two thin accent lines.
            float plaqueY = -height * 0.5f - 0.025f;
            NoShadows(Box("Name Plaque", root.transform, new Vector3(0f, plaqueY, 0.0035f), new Vector3(0.3f, 0.028f, 0.004f), palette.BrushedSteel, false));
            CreateText("Name Plaque Text", root.transform, new Vector3(0f, plaqueY, 0.0012f), Vector3.zero, plaque, 0.15f, LabelTextColor, new Vector2(0.28f, 0.024f), FontStyles.Bold).characterSpacing = 10f;
            for (int side = -1; side <= 1; side += 2)
            {
                NoShadows(Box(side < 0 ? "Accent Line L" : "Accent Line R", root.transform, new Vector3(side * 0.37f, plaqueY, 0.004f), new Vector3(0.36f, 0.004f, 0.004f), palette.AccentDim, false));
            }

            // Pole and weighted base, built upright in world space (unchanged: the stand keeps its
            // collider and its carving NavMeshObstacle, added after the NavMesh bake).
            Transform stand = CreateChild("Stand", parent, Vector3.zero).transform;
            Vector3 back = root.transform.forward;
            stand.position = new Vector3(screenCenter.x + back.x * 0.07f, 0f, screenCenter.z + back.z * 0.07f);
            Lathe("Base", stand, "MonitorFloorBase", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.24f, 0f), new Vector2(0.25f, 0.01f), new Vector2(0.23f, 0.025f), new Vector2(0.04f, 0.04f), new Vector2(0f, 0.04f),
            }, Vector3.zero, palette.DarkPlastic, 40);
            Lathe("Pole", stand, "MonitorPole_" + Mathf.RoundToInt(screenCenter.y * 100f), CylinderProfile(0.024f, screenCenter.y - 0.03f, 0.003f), new Vector3(0f, 0.03f, 0f), palette.BrushedSteel, 20);
            GameObject bracket = Box("Bracket", stand, new Vector3(0f, screenCenter.y, 0f), new Vector3(0.16f, 0.16f, 0.07f), palette.DarkPlastic, false);
            bracket.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var collider = stand.gameObject.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 0.6f, 0f);
            collider.radius = 0.06f;
            collider.height = 1.2f;

            var obstacle = stand.gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Capsule;
            obstacle.center = new Vector3(0f, 0.5f, 0f);
            obstacle.radius = 0.27f;
            obstacle.height = 1f;
            obstacle.carving = true;

            return CreateScreenCanvas(root.transform, new Vector2(ConsoleWidth, ConsoleHeight), scale, BoardPanel);
        }

        // ------------------------------------------------------------------
        // Console building blocks (millimetres from the top-left corner)
        // ------------------------------------------------------------------

        /// <summary>Dark blue header band with a pictogram, a small label and the console title.</summary>
        private static void ConsoleHeader(RectTransform canvas, string kicker, string title, ProceduralTextureFactory.BoardIconKind icon)
        {
            UiImage("Header Band", canvas, 0f, 0f, ConsoleWidth, ConsoleHeaderHeight, BoardNavy, false);
            UiImage("Header Accent", canvas, 0f, ConsoleHeaderHeight, ConsoleWidth, 6f, BoardCyan, false);
            // Own texture ("_Header"): the main board keeps its own pictogram textures untouched.
            Texture2D texture = ProceduralTextureFactory.BoardIcon(icon, BoardNavy, BoardNavyLight, BoardOnNavy, BoardCyanLight, "_Header");
            BoardIcon("Emblem", canvas, 30f, 20f, 80f, texture);
            BoardText("Kicker", canvas, 132f, 16f, 640f, 32f, kicker, 24f, BoardCyanLight, FontStyles.Bold, TextAlignmentOptions.Left).characterSpacing = 10f;
            BoardText("Title", canvas, 130f, 46f, 680f, 62f, title, 50f, BoardOnNavy, FontStyles.Bold, TextAlignmentOptions.Left);
        }

        /// <summary>White card with a section heading marked by a short cyan bar.</summary>
        private static RectTransform ConsolePanel(Transform parent, string title, float y, float height)
        {
            UiImage("Shadow " + title, parent, ConsoleMargin, y + 5f, ConsoleInner, height, BoardShadow);
            Image card = UiImage("Panel " + title, parent, ConsoleMargin, y, ConsoleInner, height, BoardCard);
            UiImage("Heading Mark", card.transform, ConsolePadding, 17f, 6f, 28f, BoardCyan, false);
            BoardText("Heading", card.transform, ConsolePadding + 18f, 13f, ConsoleCardInner - 18f, 36f, title, 26f, BoardNavy, FontStyles.Bold, TextAlignmentOptions.Left).characterSpacing = 4f;
            return (RectTransform)card.transform;
        }

        /// <summary>Card with a caption and a large live value; returns the value text.</summary>
        private static TextMeshProUGUI ConsoleTile(Transform parent, float x, float y, float width, float height, string caption, string value, float valueSize)
        {
            UiImage("Shadow Tile " + caption, parent, x, y + 5f, width, height, BoardShadow);
            Image tile = UiImage("Tile " + caption, parent, x, y, width, height, BoardCard);
            UiImage("Accent Bar", tile.transform, 0f, 18f, 8f, height - 36f, BoardCyan, false);
            BoardText("Caption", tile.transform, 28f, 12f, width - 48f, 32f, caption, 24f, BoardMuted, FontStyles.Bold, TextAlignmentOptions.Left).characterSpacing = 6f;
            TextMeshProUGUI valueText = BoardText("Value", tile.transform, 28f, 46f, width - 48f, height - 56f, value, valueSize, BoardNavy, FontStyles.Bold, TextAlignmentOptions.Left);
            valueText.fontSizeMin = 26f; // long station names shrink instead of leaving the tile
            return valueText;
        }

        /// <summary>A row of buttons that fills the inner width of a card; widths are proportional to <paramref name="weights"/>.</summary>
        private static Button[] ConsoleButtonRow(Transform card, float y, float height, string[] names, string[] labels, float[] weights, Color[] colors, Color[] labelColors, float fontSize)
        {
            float total = 0f;
            foreach (float weight in weights) total += weight;
            float available = ConsoleCardInner - ConsoleGap * (labels.Length - 1);

            var buttons = new Button[labels.Length];
            float x = ConsolePadding;
            for (int i = 0; i < labels.Length; i++)
            {
                float width = available * weights[i] / total;
                buttons[i] = BoardButton(names[i], card, x, y, width, height, labels[i], colors[i], labelColors[i], fontSize);
                x += width + ConsoleGap;
            }

            return buttons;
        }

        private static T[] Repeat<T>(T value, int count)
        {
            var array = new T[count];
            for (int i = 0; i < count; i++) array[i] = value;
            return array;
        }

        // ------------------------------------------------------------------
        // Left console: sample management
        // ------------------------------------------------------------------

        private static void BuildSampleConsole(BuildContext context, RectTransform canvas)
        {
            SampleManager manager = context.SampleManager;

            ConsoleHeader(canvas, "SAMPLES", "Sample Management", ProceduralTextureFactory.BoardIconKind.Equipment);
            BoardText("Count Caption", canvas, ConsoleWidth - ConsoleMargin - 300f, 16f, 300f, 32f, "IN THE LABORATORY", 24f, BoardCyanLight, FontStyles.Bold, TextAlignmentOptions.Right).characterSpacing = 6f;
            TextMeshProUGUI count = BoardText("Count", canvas, ConsoleWidth - ConsoleMargin - 300f, 46f, 300f, 62f, "0 / 8", 50f, BoardOnNavy, FontStyles.Bold, TextAlignmentOptions.Right);

            // ---- Create.
            RectTransform create = ConsolePanel(canvas, "CREATE A SAMPLE", 146f, 156f);
            string[] createLabels = { "BEAKER", "TEST TUBE", "FLASK", "SAMPLE BOX" };
            int[] createIndices = { 1, 3, 4, 5 };
            Button[] createButtons = ConsoleButtonRow(create, 60f, 74f,
                new[] { "Create BEAKER", "Create TEST TUBE", "Create FLASK", "Create SAMPLE BOX" }, createLabels,
                Repeat(1f, 4), Repeat(BoardCyan, 4), Repeat(BoardNavy, 4), 28f);
            for (int i = 0; i < createButtons.Length; i++) OnClick(createButtons[i], manager.CreateSampleFromButton, createIndices[i]);

            // ---- Selected sample: selection controls and the data of the selected sample.
            RectTransform selection = ConsolePanel(canvas, "SELECTED SAMPLE", 322f, 286f);
            Button[] selectButtons = ConsoleButtonRow(selection, 60f, 70f,
                new[] { "Select Next", "Remove Selected", "Reset Samples" }, new[] { "SELECT NEXT", "REMOVE SELECTED", "RESET SAMPLES" },
                new[] { 1f, 1.2f, 1f }, new[] { BoardNavy, BoardDanger, ConsoleButtonLight }, new[] { BoardOnNavy, BoardOnNavy, BoardNavy }, 27f);
            OnClick(selectButtons[0], manager.SelectNext);
            OnClick(selectButtons[1], manager.RemoveSelected);
            OnClick(selectButtons[2], manager.ResetSamples);

            UiImage("Selected Rule", selection, ConsolePadding, 146f, ConsoleCardInner, 3f, BoardRule, false);
            TextMeshProUGUI selected = BoardText("Selected", selection, ConsolePadding + 4f, 160f, ConsoleCardInner - 8f, 112f, "No sample selected", 27f, BoardInk);
            selected.lineSpacing = 8f;

            // ---- Move.
            RectTransform move = ConsolePanel(canvas, "MOVE THE SELECTED SAMPLE TO", 628f, 156f);
            Button[] moveButtons = ConsoleButtonRow(move, 60f, 74f,
                new[] { "Move To SCALE PAN", "Move To HEATING PLATE", "Move To THERMOMETER", "Return To Tray" },
                new[] { "SCALE PAN", "HEATING PLATE", "THERMOMETER", "TRAY" },
                new[] { 1f, 1.25f, 1.2f, 0.8f }, Repeat(BoardNavy, 4), Repeat(BoardOnNavy, 4), 26f);
            for (int i = 0; i < 3; i++) OnClick(moveButtons[i], manager.MoveSelectedToStation, i);
            OnClick(moveButtons[3], manager.ReturnSelectedToTray);

            // ---- Size, and the manager's last message.
            RectTransform size = ConsolePanel(canvas, "SIZE OF THE SELECTED SAMPLE", 804f, 160f);
            Button smaller = BoardButton("Scale Down", size, ConsolePadding, 60f, 250f, 76f, "SMALLER  -", ConsoleButtonLight, BoardNavy, 26f);
            Button larger = BoardButton("Scale Up", size, ConsolePadding + 250f + ConsoleGap, 60f, 250f, 76f, "LARGER  +", ConsoleButtonLight, BoardNavy, 26f);
            OnClick(smaller, manager.ScaleSelectedDown);
            OnClick(larger, manager.ScaleSelectedUp);

            float messageX = ConsolePadding + 500f + ConsoleGap + 22f;
            UiImage("Message Rule", size, messageX - 16f, 60f, 3f, 76f, BoardRule, false);
            TextMeshProUGUI message = BoardText("Message", size, messageX, 60f, ConsoleInner - ConsolePadding - messageX, 76f, string.Empty, 24f, BoardNavy, FontStyles.Bold, TextAlignmentOptions.Left, true);
            message.lineSpacing = 4f;

            var panel = canvas.gameObject.AddComponent<SampleManagerPanel>();
            SetReference(panel, "manager", manager);
            SetReference(panel, "countText", count);
            SetReference(panel, "selectedText", selected);
            SetReference(panel, "messageText", message);
        }

        // ------------------------------------------------------------------
        // Right console: assistant robot and scene search
        // ------------------------------------------------------------------

        private static void BuildRobotConsole(BuildContext context, RectTransform canvas)
        {
            LabAssistantRobot robot = context.Robot;
            LabDirectory directory = context.Directory;

            // Every button calls the RobotControlPanel, which shows the command it received and the
            // robot's answer, then forwards it to the robot.
            var robotPanel = canvas.gameObject.AddComponent<RobotControlPanel>();
            SetReference(robotPanel, "robot", robot);

            ConsoleHeader(canvas, "ROBOT CONTROL", "Laboratory Assistant", ProceduralTextureFactory.BoardIconKind.Robot);
            BoardText("Navigation Caption", canvas, ConsoleWidth - ConsoleMargin - 300f, 22f, 300f, 32f, "NAVIGATION", 24f, BoardCyanLight, FontStyles.Bold, TextAlignmentOptions.Right).characterSpacing = 6f;
            TextMeshProUGUI navigation = BoardText("Navigation", canvas, ConsoleWidth - ConsoleMargin - 320f, 56f, 320f, 40f, "NAVMESH OK", 30f, BoardOnNavy, FontStyles.Bold, TextAlignmentOptions.Right);

            // ---- Live status.
            const float tileY = 146f, tileHeight = 110f, tileGap = 16f;
            float stateWidth = 370f, distanceWidth = 216f;
            float destinationWidth = ConsoleInner - stateWidth - distanceWidth - tileGap * 2f;
            TextMeshProUGUI state = ConsoleTile(canvas, ConsoleMargin, tileY, stateWidth, tileHeight, "STATE", "IDLE", 40f);
            TextMeshProUGUI destination = ConsoleTile(canvas, ConsoleMargin + stateWidth + tileGap, tileY, destinationWidth, tileHeight, "DESTINATION", "none", 40f);
            TextMeshProUGUI distance = ConsoleTile(canvas, ConsoleMargin + stateWidth + destinationWidth + tileGap * 2f, tileY, distanceWidth, tileHeight, "DISTANCE", "0.0 m", 40f);

            // ---- Destinations, stop and return, secondary controls.
            RectTransform send = ConsolePanel(canvas, "SEND THE ROBOT TO", 274f, 364f);
            int stationCount = new SerializedObject(robot).FindProperty("stations").arraySize;
            var stationGraphics = new Object[stationCount];
            int[] mainStations = { RobotStationScale, RobotStationHeating, RobotStationCabinet, RobotStationWorkbench };
            for (int row = 0; row < 2; row++)
            {
                string[] labels = new string[2];
                for (int column = 0; column < 2; column++) labels[column] = "GO TO " + RobotStationSpecs[mainStations[row * 2 + column]].Name.ToUpperInvariant();
                Button[] pair = ConsoleButtonRow(send, 60f + row * 76f, 66f, labels, labels, Repeat(1f, 2), Repeat(BoardCyan, 2), Repeat(BoardNavy, 2), 26f);
                for (int column = 0; column < 2; column++)
                {
                    int station = mainStations[row * 2 + column];
                    OnClick(pair[column], robotPanel.GoToStation, station);
                    stationGraphics[station] = pair[column].targetGraphic;
                }
            }

            Button[] stopRow = ConsoleButtonRow(send, 212f, 66f,
                new[] { "STOP ROBOT", "RETURN TO STARTING POSITION" }, new[] { "STOP ROBOT", "RETURN TO STARTING POSITION" },
                new[] { 1f, 2.2f }, new[] { BoardDanger, ConsoleButtonLight }, new[] { BoardOnNavy, BoardNavy }, 27f);
            OnClick(stopRow[0], robotPanel.StopRobot);
            OnClick(stopRow[1], robotPanel.ReturnToStart);
            stationGraphics[RobotStationStart] = stopRow[1].targetGraphic;

            // Resume, the two extra stations, automatic tour.
            var secondaryNames = new System.Collections.Generic.List<string> { "RESUME" };
            var secondaryLabels = new System.Collections.Generic.List<string> { "RESUME" };
            var secondaryStations = new System.Collections.Generic.List<int> { -1 };
            for (int station = RobotStationWorkbench + 1; station < stationCount && station < RobotStationSpecs.Length; station++)
            {
                string label = RobotStationSpecs[station].Name.ToUpperInvariant();
                secondaryNames.Add("GO TO " + label);
                secondaryLabels.Add(label);
                secondaryStations.Add(station);
            }

            secondaryNames.Add("AUTO TOUR");
            secondaryLabels.Add("AUTO TOUR");
            secondaryStations.Add(-1);
            int secondaryCount = secondaryNames.Count;
            Button[] secondary = ConsoleButtonRow(send, 290f, 54f, secondaryNames.ToArray(), secondaryLabels.ToArray(),
                Repeat(1f, secondaryCount), Repeat(ConsoleButtonLight, secondaryCount), Repeat(BoardNavy, secondaryCount), 24f);
            OnClick(secondary[0], robotPanel.ResumeRobot);
            OnClick(secondary[secondaryCount - 1], robotPanel.ToggleTour);
            for (int i = 1; i < secondaryCount - 1; i++)
            {
                OnClick(secondary[i], robotPanel.GoToStation, secondaryStations[i]);
                stationGraphics[secondaryStations[i]] = secondary[i].targetGraphic;
            }

            // ---- Last command and the robot's answer.
            UiImage("Command Shadow", canvas, ConsoleMargin, 659f, ConsoleInner, 70f, BoardShadow);
            Image commandCard = UiImage("Command Card", canvas, ConsoleMargin, 654f, ConsoleInner, 70f, BoardCard);
            UiImage("Command Accent", commandCard.transform, 0f, 14f, 8f, 42f, BoardCyan, false);
            TextMeshProUGUI command = BoardText("Command", commandCard.transform, ConsolePadding + 6f, 4f, ConsoleCardInner - 6f, 62f, "Press a button to send the robot to a station.", 24f, BoardNavy, FontStyles.Bold, TextAlignmentOptions.Left, true);
            command.lineSpacing = 2f;

            SetReference(robotPanel, "stateText", state);
            SetReference(robotPanel, "destinationText", destination);
            SetReference(robotPanel, "distanceText", distance);
            SetReference(robotPanel, "commandText", command);
            SetReference(robotPanel, "navigationText", navigation);
            SetReferences(robotPanel, "stationButtonGraphics", stationGraphics);

            // ---- Find in the laboratory (scene search).
            RectTransform find = ConsolePanel(canvas, "FIND IN THE LABORATORY", 740f, 224f);
            string[] findLabels = { "SCALE", "HEATER", "TIMER", "THERMOMETER", "HEAVIEST" };
            Button[] findButtons = ConsoleButtonRow(find, 58f, 56f,
                new[] { "Find SCALE", "Find HEATER", "Find TIMER", "Find THERMOMETER", "Find Heaviest" }, findLabels,
                new[] { 0.85f, 0.9f, 0.85f, 1.35f, 1.1f }, Repeat(ConsoleButtonLight, 5), Repeat(BoardNavy, 5), 24f);
            for (int i = 0; i < 4; i++) OnClick(findButtons[i], directory.LocateInstrument, i);
            OnClick(findButtons[4], directory.LocateHeaviestSample);

            TextMeshProUGUI report = BoardText("Report", find, ConsolePadding + 4f, 126f, ConsoleCardInner - 8f, 88f, "Press a button to search the scene for an instrument or a sample.", 24f, BoardInk, FontStyles.Normal, TextAlignmentOptions.TopLeft, true);
            report.lineSpacing = 4f;
            var reportDisplay = report.gameObject.AddComponent<StatusTextDisplay>();
            SetReference(reportDisplay, "target", report);
            UnityEventTools.AddPersistentListener(directory.onSearchCompleted, reportDisplay.Show);
        }
    }
}
