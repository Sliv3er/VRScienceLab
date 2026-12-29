using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace VRScienceLab.Module2.Tests
{
    /// <summary>
    /// PlayMode tests for the laboratory information board (the wall board above the workbench):
    /// its live status section, and, on the generated scene, its organisation and the readability
    /// of every text as laid out by TextMeshPro itself (size, no overflow, no truncation).
    /// </summary>
    public class Module2InformationBoardTests
    {
        private const string LabScenePath = "Assets/Module2_Equipment/Scenes/Module2_Lab.unity";
        private const float MinimumFontSize = 24f;

        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created)
            {
                if (item != null) Object.Destroy(item);
            }

            created.Clear();
        }

        private T Create<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            created.Add(go);
            return go.AddComponent<T>();
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"Field '{fieldName}' not found on {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        // ---------------------------------------------------------------- Live status section

        [UnityTest]
        public IEnumerator LabStatusPanel_FollowsTheEquipment()
        {
            HotPlate plate = Create<HotPlate>("HotPlate");
            StopwatchTimer timer = Create<StopwatchTimer>("Stopwatch");

            var panelObject = new GameObject("Status");
            created.Add(panelObject);
            panelObject.SetActive(false);
            var panel = panelObject.AddComponent<LabStatusPanel>();
            SetField(panel, "hotPlate", plate);
            SetField(panel, "stopwatch", timer);
            panelObject.SetActive(true);
            yield return null;

            Assert.AreEqual("IDLE", panel.GetLineText(LabStatusPanel.Line.Timer));
            StringAssert.StartsWith("OFF", panel.GetLineText(LabStatusPanel.Line.Heater));
            Assert.AreEqual(0, panel.GetLineLevel(LabStatusPanel.Line.Heater));
            Assert.AreEqual("NOT AVAILABLE", panel.GetLineText(LabStatusPanel.Line.DigitalScale), "Equipment that is not assigned is reported, not hidden.");
            Assert.AreEqual("NOT AVAILABLE", panel.GetLineText(LabStatusPanel.Line.Robot));

            plate.SwitchOn();
            plate.AdvanceTime(3f);
            timer.StartTimer();
            timer.AdvanceTime(2f);
            panel.Refresh();
            StringAssert.StartsWith("HEATING", panel.GetLineText(LabStatusPanel.Line.Heater));
            Assert.AreEqual(2, panel.GetLineLevel(LabStatusPanel.Line.Heater), "A heating plate is shown with the attention colour.");
            StringAssert.StartsWith("RUNNING", panel.GetLineText(LabStatusPanel.Line.Timer));
            Assert.AreEqual(1, panel.GetLineLevel(LabStatusPanel.Line.Timer));

            plate.SwitchOff();
            timer.PauseTimer();
            panel.Refresh();
            StringAssert.StartsWith("COOLING", panel.GetLineText(LabStatusPanel.Line.Heater), "A plate that is off but still hot is reported as cooling.");
            StringAssert.StartsWith("PAUSED", panel.GetLineText(LabStatusPanel.Line.Timer));

            plate.ResetTemperature();
            timer.ResetTimer();
            panel.Refresh();
            StringAssert.StartsWith("OFF", panel.GetLineText(LabStatusPanel.Line.Heater));
            Assert.AreEqual("IDLE", panel.GetLineText(LabStatusPanel.Line.Timer));
        }

        // ---------------------------------------------------------------- Generated lab scene

        private static IEnumerator LoadLabScene()
        {
            if (SceneUtility.GetBuildIndexByScenePath(LabScenePath) < 0)
            {
                Assert.Ignore("The lab scene is not in the build settings. Run VR Science Lab > Module 2 > Build Lab Scene first.");
            }

            SceneManager.LoadScene(LabScenePath, LoadSceneMode.Single);
            yield return null;
            yield return null;
        }

        private static Button FindButton(Transform root, string buttonName)
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.name == buttonName) return button;
            }

            Assert.Fail($"Button '{buttonName}' not found on the board.");
            return null;
        }

        private static void Click(Button button)
        {
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        }

        /// <summary>Checks every visible text of the board with TextMeshPro's own layout.</summary>
        private static int AssertTextsAreReadable(RectTransform canvas, string view)
        {
            int count = 0;
            foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>(false))
            {
                if (string.IsNullOrWhiteSpace(text.text)) continue;
                count++;
                text.ForceMeshUpdate();
                string label = $"[{view}] '{text.name}' (\"{text.text}\")";

                Assert.GreaterOrEqual(text.fontSize, MinimumFontSize - 0.01f, label + " is smaller than 24 mm.");
                Assert.AreNotEqual(TextOverflowModes.Truncate, text.overflowMode, label + " can be truncated.");
                Assert.AreNotEqual(TextOverflowModes.Ellipsis, text.overflowMode, label + " can be truncated.");
                Assert.IsFalse(text.isTextTruncated, label + " is truncated.");
                Assert.Greater(text.color.a, 0.95f, label + " is not fully opaque.");

                Rect box = text.rectTransform.rect;
                Assert.LessOrEqual(text.preferredHeight, box.height + 2f, label + " is taller than its box.");
                // Column layouts use <pos> tags; their width is the box width by construction.
                if (!text.text.Contains("<pos=") && text.textWrappingMode == TextWrappingModes.NoWrap)
                {
                    Assert.LessOrEqual(text.preferredWidth, box.width + 1f, label + " is wider than its box.");
                }
            }

            return count;
        }

        [UnityTest]
        public IEnumerator LabScene_InformationBoardIsOrganizedAndReadable()
        {
            yield return LoadLabScene();

            var panel = Object.FindFirstObjectByType<WelcomePanel>();
            Assert.IsNotNull(panel, "The information board is missing.");
            var canvas = (RectTransform)panel.transform;
            Transform board = canvas.parent;
            Assert.AreEqual("Information Board", board.name);
            Assert.IsNull(GameObject.Find("Main Display"), "The former display must be replaced, not duplicated.");

            // Size: 2200 x 1000 canvas units of one millimetre = 2.20 m x 1.00 m on the wall.
            Assert.AreEqual(2200f, canvas.rect.width, 0.5f);
            Assert.AreEqual(1000f, canvas.rect.height, 0.5f);
            Assert.AreEqual(0.001f, canvas.lossyScale.x, 0.00001f);
            Assert.AreEqual(RenderMode.WorldSpace, canvas.GetComponent<Canvas>().renderMode);

            // 3D board.
            foreach (string part in new[] { "Frame", "Bezel", "Screen Backing", "Light Bar", "Name Plaque" })
            {
                Assert.IsNotNull(board.Find(part), $"3D part '{part}' is missing.");
            }

            // It faces the user's start position and hangs at reading height.
            Vector3 eye = new Vector3(0f, 1.6f, -0.35f);
            Vector3 toBoard = (canvas.position - eye).normalized;
            Assert.Greater(Vector3.Dot(canvas.forward, toBoard), 0.97f, "The board must face the user.");
            Assert.Less(Vector3.Distance(canvas.position, eye), 1.8f, "The board is read from about 1.5 m.");
            var corners = new Vector3[4];
            canvas.GetWorldCorners(corners);
            Assert.Greater(corners[0].y, 1.45f, "The board hangs above the workbench riser.");
            Assert.Less(corners[1].y, 2.6f);

            // Sections.
            Transform information = canvas.Find("Information View");
            Assert.IsNotNull(information);
            Assert.IsTrue(information.gameObject.activeSelf, "The board starts on its information view.");
            foreach (string section in new[] { "SAFETY RULES", "EQUIPMENT", "CURRENT STATUS", "HOW TO USE THE EQUIPMENT", "IMPORTANT NOTICES" })
            {
                Transform card = information.Find("Section " + section);
                Assert.IsNotNull(card, $"Section '{section}' is missing.");
                var heading = card.Find("Heading").GetComponent<TMP_Text>();
                Assert.AreEqual(section, heading.text);
                Assert.GreaterOrEqual(heading.fontSize, 36f, "Section headings are clearly larger than body text.");
                Assert.IsTrue((heading.fontStyle & FontStyles.Bold) != 0);
                Assert.IsNotNull(card.Find("Icon").GetComponent<RawImage>().texture, $"Section '{section}' has no pictogram.");
            }

            var title = canvas.Find("Header/Laboratory Name").GetComponent<TMP_Text>();
            Assert.AreEqual("VR Science Lab", title.text);
            Assert.GreaterOrEqual(title.fontSize, 70f, "The title is significantly larger than everything else.");
            Assert.IsNotNull(information.Find("Welcome Message"));

            int informationTexts = AssertTextsAreReadable(canvas, "information view");
            Assert.GreaterOrEqual(informationTexts, 50);

            // Live status.
            var status = Object.FindFirstObjectByType<LabStatusPanel>();
            Assert.IsNotNull(status, "CURRENT STATUS has no LabStatusPanel.");
            var station = Object.FindFirstObjectByType<CombinedHeatingStation>();
            station.HotPlate.SwitchOn();
            yield return new WaitForSeconds(1f);
            StringAssert.StartsWith("HEATING", status.GetLineText(LabStatusPanel.Line.Heater));
            StringAssert.Contains("°C", status.GetLineText(LabStatusPanel.Line.Heater));
            AssertTextsAreReadable(canvas, "information view while heating");
            station.HotPlate.SwitchOff();
            station.HotPlate.ResetTemperature();

            // Existing functions: BEGIN SESSION opens the measurement summary, INFORMATION returns.
            Click(FindButton(canvas, "Begin Button"));
            yield return null;
            Assert.IsTrue(panel.SessionStarted);
            Assert.IsTrue(canvas.Find("Session View").gameObject.activeSelf);
            Assert.IsFalse(information.gameObject.activeSelf);

            var log = Object.FindFirstObjectByType<MeasurementLog>();
            for (int i = 0; i < log.MaximumEntries; i++) Click(FindButton(canvas, "Record Button"));
            yield return null;
            Assert.AreEqual(log.MaximumEntries, log.Count, "RECORD MEASUREMENT records.");
            int sessionTexts = AssertTextsAreReadable(canvas, "session view with a full table");
            Assert.GreaterOrEqual(sessionTexts, 20);

            Click(FindButton(canvas, "Clear Button"));
            Assert.AreEqual(0, log.Count, "CLEAR LOG empties the log.");
            Click(FindButton(canvas, "Home Button"));
            yield return null;
            Assert.IsFalse(panel.SessionStarted);
            Assert.IsTrue(information.gameObject.activeSelf);
        }
    }
}
