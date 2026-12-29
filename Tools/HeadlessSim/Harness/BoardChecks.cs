// HeadlessSim harness: checks of the laboratory information board (the wall board above the
// workbench): placement and viewing geometry, sections, typography, text fit, contrast, and that
// its interactive functions still work. Also writes the HTML preview of both views.
// Not part of the Unity project.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeadlessSim;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VRScienceLab.Module2;

public static class BoardChecks
{
    // The user's eyes when standing at the start position, and the nominal reading distance.
    private static readonly Vector3 Eye = new Vector3(0f, 1.6f, -0.35f);
    private const float ReadingDistanceMillimetres = 1500f;
    private const float MinimumFontSize = 24f;

    public static void Run(CheckContext ctx)
    {
        ctx.Section("Laboratory information board (tableau d'affichage)");
        var panel = ctx.Find<WelcomePanel>();
        if (!ctx.Check(panel != null, "The board canvas (WelcomePanel) exists")) return;

        var canvas = (RectTransform)panel.transform;
        Transform board = canvas.parent;
        ctx.Check(board.name == "Information Board" && ctx.FindObjects("Main Display").Count == 0 && ctx.FindAll<WelcomePanel>().Count == 1,
            "The existing board was redesigned in place: one board, no duplicate");

        Geometry(ctx, canvas, board);

        // ---- Information view.
        if (panel.SessionStarted) panel.ShowWelcome();
        ctx.StepFrames(2);
        List<UiElement> information = BoardPreview.Collect(canvas);
        Sections(ctx, canvas, information);
        Typography(ctx, information, "Information view");

        // ---- Live status section.
        Status(ctx);

        // ---- Session view, with a full table.
        Button begin = canvas.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "Begin Button");
        ctx.Check(begin != null && ctx.Click(begin) && panel.SessionStarted, "BEGIN SESSION still opens the measurement summary");
        var log = ctx.Find<MeasurementLog>();
        for (int i = 0; i < log.MaximumEntries; i++) log.RecordMeasurement();
        ctx.StepFrames(20);
        List<UiElement> session = BoardPreview.Collect(canvas);
        Typography(ctx, session, "Session view");
        SessionFunctions(ctx, canvas, log);

        // ---- HTML preview of both views (rendered by a browser with real font metrics).
        string path = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "..", "preview", "information-board.html"));
        information = BoardPreviewOf(panel, canvas, false, ctx);
        session = BoardPreviewOf(panel, canvas, true, ctx);
        BoardPreview.WriteHtml(path, canvas.rect.size, new[]
        {
            new KeyValuePair<string, List<UiElement>>("Information view (shown when the user enters the laboratory)", information),
            new KeyValuePair<string, List<UiElement>>("Session view (after BEGIN SESSION), with eight recorded measurements", session),
        });
        ctx.Info("HTML preview written to " + path);

        log.Clear();
        panel.ShowWelcome();
        ctx.StepFrames(2);
    }

    private static List<UiElement> BoardPreviewOf(WelcomePanel panel, RectTransform canvas, bool session, CheckContext ctx)
    {
        if (session != panel.SessionStarted)
        {
            if (session) panel.BeginSession();
            else panel.ShowWelcome();
        }

        ctx.StepFrames(20);
        return BoardPreview.Collect(canvas);
    }

    // ------------------------------------------------------------------ placement and viewing geometry

    private static void Geometry(CheckContext ctx, RectTransform canvas, Transform board)
    {
        var corners = new Vector3[4];
        canvas.GetWorldCorners(corners);
        float width = Vector3.Distance(corners[0], corners[3]);
        float height = Vector3.Distance(corners[0], corners[1]);
        float bottom = corners.Min(c => c.y), top = corners.Max(c => c.y);
        Vector3 center = (corners[0] + corners[2]) * 0.5f;
        ctx.Info($"screen {width:0.00} m x {height:0.00} m, from y = {bottom:0.00} m to {top:0.00} m, centre {center}");

        ctx.Check(Mathf.Abs(width - 2.2f) < 0.01f && Mathf.Abs(height - 1.0f) < 0.01f, "Proper dimensions: 2.20 m x 1.00 m (one canvas unit = 1 mm)");
        ctx.Check(Mathf.Abs(canvas.rect.width / canvas.rect.height - 2.2f) < 0.01f, "Canvas 2200 x 1000 units");

        GameObject riserCap = GameObject.Find("Riser Cap");
        float capTop = riserCap != null ? riserCap.GetComponent<Renderer>().bounds.max.y : 1.44f;
        Bounds frameBounds = board.Find("Frame").GetComponent<Renderer>().bounds;
        ctx.Check(frameBounds.min.y > capTop + 0.01f && top < 2.6f, $"Mounted above the workbench service riser: frame from {frameBounds.min.y:0.000} m, riser cap at {capTop:0.000} m; screen top at {top:0.00} m");
        GameObject wall = GameObject.Find("Wall Back");
        if (wall != null) ctx.Check(frameBounds.max.z <= wall.GetComponent<Renderer>().bounds.min.z + 0.001f, "The frame stays in front of the wall");

        float distance = Vector3.Distance(Eye, center);
        Vector3 toBoard = (center - Eye).normalized;
        float facing = Vector3.Dot(canvas.forward, toBoard);
        ctx.Check(distance > 1.3f && distance < 1.8f, $"Normal viewing distance from the start position: {distance:0.00} m");
        ctx.Check(facing > 0.97f, $"The board faces the user (alignment {facing:0.000}, 1 = perfectly facing)");

        float horizontal = Mathf.Atan2(width * 0.5f, center.z - Eye.z) * Mathf.Rad2Deg;
        float elevationTop = Mathf.Atan2(top - Eye.y, center.z - Eye.z) * Mathf.Rad2Deg;
        float elevationBottom = Mathf.Atan2(bottom - Eye.y, center.z - Eye.z) * Mathf.Rad2Deg;
        ctx.Info($"seen from the start position: {horizontal * 2f:0} degrees wide, from {elevationBottom:0} to {elevationTop:0} degrees above eye level");
        ctx.Check(horizontal <= 40f && elevationTop <= 35f && elevationBottom >= -15f, "Not excessively large: within a comfortable head-turn range, no awkward posture needed");

        foreach (string part in new[] { "Frame", "Bezel", "Screen Backing", "Light Bar", "Name Plaque" })
        {
            ctx.Check(board.Find(part) != null, $"3D part '{part}' present");
        }

        // Nothing stands between the user and the board, and the side consoles do not cover it.
        Bounds boardBounds = board.Find("Frame").GetComponent<Renderer>().bounds;
        bool clear = true;
        foreach (string console in new[] { "Sample Console", "Robot Console" })
        {
            GameObject other = GameObject.Find(console);
            if (other == null) continue;
            foreach (Renderer renderer in other.GetComponentsInChildren<Renderer>())
            {
                if (renderer.bounds.Intersects(boardBounds)) clear = false;
            }
        }

        ctx.Check(clear, "The frame does not touch the side consoles");
    }

    // ------------------------------------------------------------------ sections

    private static void Sections(CheckContext ctx, RectTransform canvas, List<UiElement> elements)
    {
        string[] expected = { "SAFETY RULES", "EQUIPMENT", "CURRENT STATUS", "HOW TO USE THE EQUIPMENT", "IMPORTANT NOTICES" };
        List<UiElement> cards = elements.Where(e => e.Image != null && e.Name.StartsWith("Section ")).ToList();
        ctx.Check(cards.Count == expected.Length && expected.All(name => cards.Any(c => c.Name == "Section " + name)),
            "Five section cards: " + string.Join(", ", cards.Select(c => c.Name.Substring(8))));
        ctx.Check(elements.Any(e => e.Text != null && e.Name == "Laboratory Name") && elements.Any(e => e.Text != null && e.Name == "Welcome Message"),
            "Laboratory information (name and welcome message) in the header");

        float width = canvas.rect.width, height = canvas.rect.height;
        bool inside = cards.All(c => c.X >= 39.5f && c.Right <= width - 39.5f && c.Y >= 190f && c.Bottom <= height - 39.5f);
        ctx.Check(inside, "Every card lies inside the board with a 40 mm margin");

        int overlaps = 0;
        float smallestGap = float.MaxValue;
        for (int a = 0; a < cards.Count; a++)
        {
            for (int b = a + 1; b < cards.Count; b++)
            {
                float gapX = Mathf.Max(cards[a].X - cards[b].Right, cards[b].X - cards[a].Right);
                float gapY = Mathf.Max(cards[a].Y - cards[b].Bottom, cards[b].Y - cards[a].Bottom);
                float gap = Mathf.Max(gapX, gapY);
                if (gap < 0f) overlaps++;
                else smallestGap = Mathf.Min(smallestGap, gap);
            }
        }

        ctx.Check(overlaps == 0 && smallestGap >= 24f, $"Cards are clearly separated (smallest gap {smallestGap:0} mm, no overlap)");

        // Consistent margins: shared left and right edges, aligned rows.
        float left = cards.Min(c => c.X), right = cards.Max(c => c.Right);
        ctx.Check(Mathf.Abs(left - 40f) < 0.5f && Mathf.Abs(right - (width - 40f)) < 0.5f, "Consistent margins: cards align on the same left and right edges");
        ctx.Check(cards.Select(c => Mathf.Round(c.Y)).Distinct().Count() == 2, "Two aligned rows of cards");

        // Every heading sits at the same place in its card.
        var headings = elements.Where(e => e.Text != null && e.Name == "Heading").ToList();
        bool aligned = headings.All(h => cards.Any(c => Mathf.Abs(h.X - c.X - 106f) < 0.5f && Mathf.Abs(h.Y - c.Y - 28f) < 0.5f));
        ctx.Check(headings.Count == cards.Count && aligned, "Every section has its heading and pictogram at the same position");
        ctx.Check(elements.Count(e => e.RawImage != null && e.RawImage.texture != null) >= 10, "Pictograms: emblem, five section icons, four equipment icons");
    }

    // ------------------------------------------------------------------ typography, fit, contrast

    private static void Typography(CheckContext ctx, List<UiElement> elements, string view, bool allowShrink = false, int minimumTexts = 20)
    {
        List<UiElement> texts = elements.Where(e => e.Text != null && TextMetrics.StripTags(e.Text.text).Trim().Length > 0).ToList();
        float smallest = float.MaxValue, lowestContrast = float.MaxValue;
        string smallestName = string.Empty, lowestName = string.Empty;
        int unfit = 0, truncating = 0, lowContrast = 0, outside = 0, shrunk = 0;
        var inks = new List<KeyValuePair<UiElement, Rect>>();

        foreach (UiElement e in texts)
        {
            TMP_Text t = e.Text;
            if (t.fontSize < smallest) { smallest = t.fontSize; smallestName = e.Name; }
            if (t.overflowMode == TextOverflowModes.Truncate || t.overflowMode == TextOverflowModes.Ellipsis) { truncating++; ctx.Info("can truncate: " + e); }

            // Room needed at the full font size (auto-sizing is only a safety net and must not be needed).
            Vector2 ink = TextMetrics.InkSize(t, e.Width);
            bool columns = t.text.Contains("<pos=");
            bool fits = (columns || ink.x <= e.Width * 0.985f) && ink.y <= e.Height + 1.5f;
            if (!fits && allowShrink && t.enableAutoSizing && t.textWrappingMode == TextWrappingModes.NoWrap)
            {
                // A live value (station name, reading) may use TextMeshPro's auto-sizing, down to its minimum size.
                float needed = t.fontSize * Mathf.Min(1f, e.Width * 0.985f / ink.x);
                if (needed >= t.fontSizeMin && needed >= MinimumFontSize)
                {
                    fits = true;
                    shrunk++;
                    ink = new Vector2(e.Width * 0.985f, ink.y * needed / t.fontSize);
                    t.fontSize = Mathf.Floor(needed); // what TextMeshPro's auto-sizing does
                }
            }

            if (!fits)
            {
                unfit++;
                ctx.Info($"does not fit: {e}  needs {ink.x:0} x {ink.y:0}  \"{TextMetrics.StripTags(t.text)}\"");
            }

            // Inked rectangle, from the alignment.
            int alignment = (int)t.alignment;
            float inkWidth = columns ? e.Width : Mathf.Min(ink.x, e.Width);
            float x = (alignment & 2) != 0 ? e.X + (e.Width - inkWidth) * 0.5f : ((alignment & 4) != 0 ? e.Right - inkWidth : e.X);
            float y = (alignment & 0x100) != 0 ? e.Y : e.Y + (e.Height - ink.y) * 0.5f;
            var inkRect = new Rect(x, y, inkWidth, ink.y);
            inks.Add(new KeyValuePair<UiElement, Rect>(e, inkRect));

            UiElement background = BoardPreview.BackgroundOf(e, elements);
            if (background == null)
            {
                lowContrast++;
                ctx.Info("no background found: " + e);
                continue;
            }

            float contrast = BoardPreview.Contrast(t.color, background.Graphic.color);
            if (contrast < lowestContrast) { lowestContrast = contrast; lowestName = e.Name + " on " + background.Name; }
            if (contrast < 4.5f)
            {
                lowContrast++;
                ctx.Info($"low contrast {contrast:0.0}: {e} on {background.Name}");
            }

            // The text stays inside the surface it is printed on, with a little padding.
            if (inkRect.xMin < background.X + 6f || inkRect.xMax > background.Right - 6f || inkRect.yMin < background.Y + 2f || inkRect.yMax > background.Bottom - 2f)
            {
                outside++;
                ctx.Info($"leaves its surface: {e} on {background}");
            }
        }

        int collisions = 0;
        for (int a = 0; a < inks.Count; a++)
        {
            for (int b = a + 1; b < inks.Count; b++)
            {
                Rect ra = inks[a].Value, rb = inks[b].Value;
                bool overlap = ra.xMin < rb.xMax - 1f && ra.xMax > rb.xMin + 1f && ra.yMin < rb.yMax - 1f && ra.yMax > rb.yMin + 1f;
                if (overlap)
                {
                    collisions++;
                    ctx.Info($"texts overlap: {inks[a].Key.Path} / {inks[b].Key.Path}");
                }
            }
        }

        float degrees = 2f * Mathf.Atan(smallest * 0.5f / ReadingDistanceMillimetres) * Mathf.Rad2Deg;
        ctx.Check(texts.Count >= minimumTexts, $"[{view}] {texts.Count} text blocks inspected" + (shrunk > 0 ? $" ({shrunk} live value(s) use auto-sizing, never below 24 mm)" : string.Empty));
        ctx.Check(smallest >= MinimumFontSize, $"[{view}] Smallest text is {smallest:0} mm tall ('{smallestName}'): {degrees:0.00} degree at 1.5 m (minimum 24 mm, 0.9 degree)");
        ctx.Check(unfit == 0, $"[{view}] Every text fits in its box, with LiberationSans / Arial metrics");
        ctx.Check(truncating == 0, $"[{view}] No text block can be truncated");
        ctx.Check(collisions == 0, $"[{view}] No two texts overlap");
        ctx.Check(outside == 0, $"[{view}] Every text stays inside its card or band");
        ctx.Check(lowContrast == 0 && lowestContrast >= 4.5f, $"[{view}] Contrast: lowest ratio {lowestContrast:0.0} : 1 ({lowestName}); WCAG AA needs 4.5 : 1");

        // Hierarchy.
        UiElement title = texts.FirstOrDefault(e => e.Name == "Laboratory Name");
        List<UiElement> headings = texts.Where(e => e.Name == "Heading").ToList();
        if (title != null && headings.Count > 0)
        {
            float heading = headings.Min(h => h.Text.fontSize);
            ctx.Check(title.Text.fontSize >= 2.4f * 30f && heading >= 1.25f * 30f && headings.All(h => (h.Text.fontStyle & FontStyles.Bold) != 0),
                $"[{view}] Hierarchy: title {title.Text.fontSize:0} mm, section headings {heading:0} mm bold, body 25 to 30 mm");
        }
    }

    // ------------------------------------------------------------------ live status

    private static void Status(CheckContext ctx)
    {
        var status = ctx.Find<LabStatusPanel>();
        if (!ctx.Check(status != null, "CURRENT STATUS is driven by LabStatusPanel")) return;

        ctx.Step(0.5f);
        ctx.Check(status.GetLineText(LabStatusPanel.Line.DigitalScale) == "OFF" && status.GetLineText(LabStatusPanel.Line.Timer) == "IDLE" &&
                  status.GetLineText(LabStatusPanel.Line.Heater).StartsWith("OFF") && status.GetLineText(LabStatusPanel.Line.Robot) == "READY",
            $"Status at rest: scale {status.GetLineText(LabStatusPanel.Line.DigitalScale)}, heater {status.GetLineText(LabStatusPanel.Line.Heater)}, timer {status.GetLineText(LabStatusPanel.Line.Timer)}, cabinet {status.GetLineText(LabStatusPanel.Line.Cabinet)}, robot {status.GetLineText(LabStatusPanel.Line.Robot)}");

        var plate = ctx.Find<HotPlate>();
        var timer = ctx.Find<StopwatchTimer>();
        var scale = ctx.Find<DigitalScale>();
        var cabinet = ctx.Find<LaboratoryCabinet>();
        plate.SwitchOn();
        timer.StartTimer();
        scale.PowerOn();
        cabinet.OpenDoors();
        ctx.Step(2f);
        ctx.Check(status.GetLineText(LabStatusPanel.Line.Heater).StartsWith("HEATING") && status.GetLineLevel(LabStatusPanel.Line.Heater) == 2,
            $"Heater line follows the hot plate: '{status.GetLineText(LabStatusPanel.Line.Heater)}' (attention colour)");
        ctx.Check(status.GetLineText(LabStatusPanel.Line.Timer).StartsWith("RUNNING") && status.GetLineLevel(LabStatusPanel.Line.Timer) == 1,
            $"Timer line follows the stopwatch: '{status.GetLineText(LabStatusPanel.Line.Timer)}'");
        ctx.Check(status.GetLineText(LabStatusPanel.Line.DigitalScale).StartsWith("ON"), $"Scale line: '{status.GetLineText(LabStatusPanel.Line.DigitalScale)}'");
        ctx.Check(status.GetLineText(LabStatusPanel.Line.Cabinet).StartsWith("OPEN"), $"Cabinet line: '{status.GetLineText(LabStatusPanel.Line.Cabinet)}'");

        // The longest values still fit their column.
        foreach (LabStatusPanel.Line line in Enum.GetValues(typeof(LabStatusPanel.Line)))
        {
            string text = status.GetLineText(line);
            ctx.Check(TextMetrics.Width(text, 27f, true, 0f) <= 334f * 0.985f, $"Status value fits its column: '{text}'");
        }

        plate.SwitchOff();
        plate.ResetTemperature();
        timer.ResetTimer();
        scale.PowerOff();
        cabinet.CloseDoors();
        ctx.Step(1.5f);
        ctx.Check(status.GetLineText(LabStatusPanel.Line.Heater).StartsWith("OFF") && status.GetLineLevel(LabStatusPanel.Line.Heater) == 0, "Status returns to rest when the equipment is switched off");
    }

    // ------------------------------------------------------------------ preserved functions

    private static void SessionFunctions(CheckContext ctx, RectTransform canvas, MeasurementLog log)
    {
        var panel = canvas.GetComponent<WelcomePanel>();
        Button Find(string name) => canvas.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == name);

        ctx.Check(log.Count == log.MaximumEntries, $"The summary table holds {log.Count} recorded measurements");
        ctx.Check(ctx.Click(Find("Clear Button")) && log.Count == 0, "CLEAR LOG still empties the log");
        ctx.Check(ctx.Click(Find("Record Button")) && log.Count == 1, "RECORD MEASUREMENT still records");

        var plate = ctx.Find<HotPlate>();
        plate.SwitchOn();
        ctx.Step(1f);
        TMP_Text heatingTile = canvas.GetComponentsInChildren<TMP_Text>(true).First(t => t.name == "Value" && t.transform.parent.name == "Tile HEATING STATION");
        bool parsed = float.TryParse(heatingTile.text.Replace(" °C", string.Empty), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float shown);
        ctx.Check(parsed && heatingTile.text.EndsWith("°C") && shown > plate.InitialTemperature + 5f && Mathf.Abs(shown - plate.CurrentTemperature) < 4f,
            $"Live tiles still mirror the instruments (tile '{heatingTile.text}', hot plate {plate.CurrentTemperature:0.0} °C)");
        ctx.Check(ctx.Click(Find("Reset Instruments Button")) && plate.State == HotPlateState.Off, "RESET INSTRUMENTS still works");
        ctx.Check(Find("Reset Lab Button") != null && Find("Reset Lab Button").onClick.GetPersistentEventCount() == 1, "RESET LABORATORY is still wired");

        ctx.Check(ctx.Click(Find("Home Button")) && !panel.SessionStarted, "INFORMATION (home) returns to the information view");
        for (int i = log.Count; i < log.MaximumEntries; i++) log.RecordMeasurement();
        panel.BeginSession();
        ctx.StepFrames(5);
    }

    // ------------------------------------------------------------------ the two side boards

    private static readonly string[] SideBoardNames = { "Sample Console", "Robot Console" };

    /// <summary>
    /// The two side boards (sample console, robot console): same design language as the main
    /// board, readable texts, and their worst-case live content (long station name, long
    /// messages, a selected sample). Runs last: it leaves the robot away from its dock.
    /// </summary>
    public static void SideBoards(CheckContext ctx)
    {
        ctx.Section("Side boards: sample console and robot console");

        var boardCanvas = (RectTransform)ctx.Find<WelcomePanel>().transform;
        Color boardPanel = boardCanvas.GetComponent<Image>().color;
        Material boardFrame = boardCanvas.parent.Find("Frame").GetComponent<Renderer>().sharedMaterial;
        Color headerColor = boardCanvas.Find("Header/Header Band").GetComponent<Image>().color;

        // Put worst-case content on both.
        var manager = ctx.Find<SampleManager>();
        manager.SelectNext();
        manager.CreateSample(4);
        var robotPanel = ctx.Find<RobotControlPanel>();
        var robot = ctx.Find<LabAssistantRobot>();
        robotPanel.GoToStation(robot.FindStationIndex("Laboratory Workbench"));
        ctx.Find<LabDirectory>().LocateInstrument(0);
        ctx.Step(1f);

        // Exactly one of each, also after an in-place update of the scene.
        Transform interfaceRoot = GameObject.Find("Interface").transform;
        var children = new List<string>();
        foreach (Transform child in interfaceRoot) children.Add(child.name);
        ctx.Check(children.Count == 5 && children.Count(n => n == "Information Board") == 1 && children.Count(n => n == "Sample Console") == 1
                  && children.Count(n => n == "Robot Console") == 1 && children.Count(n => n == "Stand") == 2,
            "Interface holds the information board, one sample console, one robot console and their two stands (" + string.Join(", ", children) + ")");
        var directory = ctx.Find<LabDirectory>();
        int listeners = directory.onSearchCompleted.GetPersistentEventCount();
        ctx.Check(listeners == 1 && directory.onSearchCompleted.GetPersistentTarget(0) is StatusTextDisplay display && display != null
                  && display.transform.IsChildOf(GameObject.Find("Robot Console").transform),
            $"The search report of the robot console is the directory's only listener ({listeners})");
        ctx.Check(ctx.FindAll<SampleManagerPanel>().Count == 1 && ctx.FindAll<RobotControlPanel>().Count == 1 && ctx.FindAll<StatusTextDisplay>().Count == 1,
            "One SampleManagerPanel, one RobotControlPanel, one StatusTextDisplay: the same scripts as before");

        var views = new List<KeyValuePair<string, List<UiElement>>>();
        Vector2 size = Vector2.zero;
        foreach (string name in SideBoardNames)
        {
            GameObject console = GameObject.Find(name);
            if (!ctx.Check(console != null && console.transform.Find("Canvas") != null, $"{name} exists")) continue;
            var canvas = (RectTransform)console.transform.Find("Canvas");
            size = canvas.rect.size;

            var corners = new Vector3[4];
            canvas.GetWorldCorners(corners);
            float width = Vector3.Distance(corners[0], corners[3]), height = Vector3.Distance(corners[0], corners[1]);
            float bottom = corners.Min(c => c.y), top = corners.Max(c => c.y);
            Vector3 center = (corners[0] + corners[2]) * 0.5f;
            ctx.Check(Mathf.Abs(width - 1.2f) < 0.01f && Mathf.Abs(height - 1.0f) < 0.01f && bottom > 1.05f && top < 2.2f,
                $"{name}: 1.20 m x 1.00 m, from {bottom:0.00} m to {top:0.00} m above the floor");
            Vector3 toConsole = center - Eye;
            toConsole.y = 0f;
            ctx.Check(Vector3.Dot(canvas.forward, toConsole.normalized) > 0.9f, $"{name}: turned toward the user's start position ({toConsole.magnitude:0.00} m away)");

            // Same design language as the main board.
            Renderer frame = console.transform.Find("Frame") != null ? console.transform.Find("Frame").GetComponent<Renderer>() : null;
            ctx.Check(frame != null && frame.sharedMaterial == boardFrame && console.transform.Find("Bezel") != null && console.transform.Find("Name Plaque") != null,
                $"{name}: same frame material, bezel and name plaque as the main board");
            Image band = canvas.Find("Header Band") != null ? canvas.Find("Header Band").GetComponent<Image>() : null;
            ctx.Check(canvas.GetComponent<Image>().color == boardPanel && band != null && band.color == headerColor,
                $"{name}: same panel and header colours as the main board");
            TMP_Text title = canvas.Find("Title") != null ? canvas.Find("Title").GetComponent<TMP_Text>() : null;
            ctx.Check(title != null && title.fontSize >= 48f && canvas.Find("Emblem") != null,
                $"{name}: header with pictogram and a {(title != null ? title.fontSize : 0f):0} mm title");

            List<UiElement> elements = BoardPreview.Collect(canvas);
            int panels = elements.Count(e => e.Image != null && e.Name.StartsWith("Panel "));
            ctx.Check(panels >= 2, $"{name}: {panels} section cards with headings");
            List<UiElement> cards = elements.Where(e => e.Image != null && (e.Name.StartsWith("Panel ") || e.Name.StartsWith("Tile ") || e.Name == "Command Card")).ToList();
            bool aligned = cards.All(c => c.X >= 35.5f && c.Right <= size.x - 35.5f && c.Bottom <= size.y - 30f);
            int overlaps = 0;
            for (int a = 0; a < cards.Count; a++)
            {
                for (int b = a + 1; b < cards.Count; b++)
                {
                    if (cards[a].X < cards[b].Right && cards[a].Right > cards[b].X && cards[a].Y < cards[b].Bottom && cards[a].Bottom > cards[b].Y) overlaps++;
                }
            }

            ctx.Check(aligned && overlaps == 0, $"{name}: cards keep a 36 mm margin and do not overlap");
            Typography(ctx, elements, name, true, 18);
            views.Add(new KeyValuePair<string, List<UiElement>>(name + " (with live content)", elements));
        }

        // Longest state text: the automatic tour adds "(TOUR)" to the state.
        robotPanel.ToggleTour();
        ctx.Step(0.5f);
        var robotCanvas = (RectTransform)GameObject.Find("Robot Console").transform.Find("Canvas");
        List<UiElement> tour = BoardPreview.Collect(robotCanvas);
        Typography(ctx, tour, "Robot Console, automatic tour", true, 18);
        robotPanel.ToggleTour();
        ctx.Step(0.2f);

        // The main board is untouched by the side-board work.
        ctx.Check(boardCanvas.rect.size == new Vector2(2200f, 1000f) && boardCanvas.parent.name == "Information Board", "The main information board is unchanged (2200 x 1000, same object)");

        string path = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "..", "preview", "side-boards.html"));
        BoardPreview.WriteHtml(path, size, views);
        ctx.Info("HTML preview written to " + path);
    }
}
