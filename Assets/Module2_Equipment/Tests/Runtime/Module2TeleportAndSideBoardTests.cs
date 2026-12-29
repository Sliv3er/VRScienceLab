using System.Collections;
using NUnit.Framework;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace VRScienceLab.Module2.Tests
{
    /// <summary>
    /// PlayMode tests on the generated laboratory scene for teleportation (the floor is a
    /// teleportation surface the rig's Teleport Interactor accepts, and a teleport request moves
    /// the XR Origin) and for the two side boards (sample console and robot console).
    /// </summary>
    public class Module2TeleportAndSideBoardTests
    {
        private const string LabScenePath = "Assets/Module2_Equipment/Scenes/Module2_Lab.unity";
        private const int TeleportLayerBit = 1 << 31;
        private const float MinimumFontSize = 24f;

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

        private static Collider FindFloor()
        {
            GameObject floor = GameObject.Find("Floor");
            Assert.IsNotNull(floor, "The laboratory floor is missing.");
            var collider = floor.GetComponent<Collider>();
            Assert.IsNotNull(collider, "The floor has no collider.");
            return collider;
        }

        private static TeleportationArea FindFloorSurface(Collider floor)
        {
            foreach (TeleportationArea area in Object.FindObjectsByType<TeleportationArea>(FindObjectsSortMode.None))
            {
                if (area.colliders.Contains(floor)) return area;
            }

            Assert.Fail("No Teleportation Area uses the floor collider: the teleport ray has nothing to land on. Run VR Science Lab > Module 2 > Update Open Scene (Teleport + Side Boards).");
            return null;
        }

        // ---------------------------------------------------------------- Teleportation

        [UnityTest]
        public IEnumerator LabScene_FloorIsATeleportationSurface()
        {
            yield return LoadLabScene();

            Collider floor = FindFloor();
            TeleportationArea area = FindFloorSurface(floor);
            Assert.IsTrue(area.isActiveAndEnabled);
            Assert.IsFalse(floor.isTrigger, "The Teleport Interactor ignores trigger colliders.");
            Assert.AreNotEqual(0, area.interactionLayers.value & TeleportLayerBit, "The surface must be on interaction layer 31, the layer of the Teleport Interactor.");
            Assert.AreEqual(BaseTeleportationInteractable.TeleportTrigger.OnSelectExited, area.teleportTrigger);

            var manager = Object.FindFirstObjectByType<XRInteractionManager>();
            Assert.IsNotNull(manager, "XR Interaction Manager missing.");
            Assert.IsTrue(manager.TryGetInteractableForCollider(floor, out IXRInteractable owner), "The floor collider is not registered with the XR Interaction Manager.");
            Assert.AreSame(area, owner, "The floor collider must resolve to the teleportation surface.");

            // Nothing else moved to the teleport layer.
            foreach (XRBaseInteractable interactable in Object.FindObjectsByType<XRBaseInteractable>(FindObjectsSortMode.None))
            {
                if (interactable is BaseTeleportationInteractable) continue;
                Assert.AreEqual(0, interactable.interactionLayers.value & TeleportLayerBit, interactable.name + " must not be on the teleport layer.");
            }
        }

        [UnityTest]
        public IEnumerator LabScene_TeleportInteractorsCanReachTheFloor()
        {
            yield return LoadLabScene();

            Collider floor = FindFloor();
            TeleportationArea area = FindFloorSurface(floor);
            var origin = Object.FindFirstObjectByType<XROrigin>();
            Assert.IsNotNull(origin, "XR Origin missing.");

            int teleportInteractors = 0;
            foreach (XRRayInteractor interactor in origin.GetComponentsInChildren<XRRayInteractor>(true))
            {
                if ((interactor.interactionLayers.value & TeleportLayerBit) == 0) continue;
                teleportInteractors++;
                Assert.AreNotEqual(0, interactor.interactionLayers.value & area.interactionLayers.value, interactor.name + ": interaction layers do not match the floor surface.");
                Assert.AreNotEqual(0, interactor.raycastMask.value & (1 << floor.gameObject.layer), interactor.name + ": the raycast mask does not include the floor's physics layer.");
            }

            if (teleportInteractors == 0)
            {
                Assert.Ignore("The rig has no Teleport Interactor (Starter Assets sample not imported when the scene was built).");
            }

            // The grab and UI rays must not select the floor.
            foreach (NearFarInteractor interactor in origin.GetComponentsInChildren<NearFarInteractor>(true))
            {
                Assert.AreEqual(0, interactor.interactionLayers.value & area.interactionLayers.value, interactor.name + " must not be able to select the floor.");
            }

            Assert.IsNotNull(area.teleportationProvider, "The floor surface has no Teleportation Provider.");
            Assert.IsTrue(area.teleportationProvider.transform.IsChildOf(origin.transform), "The provider must be the one of the XR rig.");
        }

        [UnityTest]
        public IEnumerator LabScene_TeleportRequestMovesTheXROrigin()
        {
            yield return LoadLabScene();

            Collider floor = FindFloor();
            TeleportationArea area = FindFloorSurface(floor);
            var origin = Object.FindFirstObjectByType<XROrigin>();
            Assert.IsNotNull(origin, "XR Origin missing.");
            TeleportationProvider provider = area.teleportationProvider;
            if (provider == null)
            {
                Assert.Ignore("No Teleportation Provider in the scene (Starter Assets sample not imported when the scene was built).");
            }

            Assert.IsTrue(provider.isActiveAndEnabled, "The Teleportation Provider is disabled (no Locomotion Mediator?).");

            // The request a Teleportation Area sends when the teleport ray is released on the floor.
            var destination = new Vector3(1.2f, floor.bounds.max.y, -1.4f);
            Vector3 before = origin.Camera.transform.position;
            Assert.Greater(Vector2.Distance(new Vector2(before.x, before.z), new Vector2(destination.x, destination.z)), 1f);

            bool queued = provider.QueueTeleportRequest(new TeleportRequest
            {
                destinationPosition = destination,
                destinationRotation = origin.transform.rotation,
                requestTime = Time.time,
            });
            Assert.IsTrue(queued, "The provider refused the teleport request.");

            float distance = float.MaxValue;
            for (int frame = 0; frame < 30 && distance > 0.05f; frame++)
            {
                yield return null;
                Vector3 now = origin.Camera.transform.position;
                distance = Vector2.Distance(new Vector2(now.x, now.z), new Vector2(destination.x, destination.z));
            }

            Assert.Less(distance, 0.05f, "The XR Origin did not move to the teleport destination.");
        }

        // ---------------------------------------------------------------- Side boards

        [UnityTest]
        public IEnumerator LabScene_SideBoardsShareTheDesignOfTheInformationBoard()
        {
            yield return LoadLabScene();

            var board = Object.FindFirstObjectByType<WelcomePanel>();
            Assert.IsNotNull(board, "The information board is missing.");
            var boardCanvas = (RectTransform)board.transform;
            Assert.AreEqual(2200f, boardCanvas.rect.width, 0.5f, "The information board must stay as it is.");
            Assert.AreEqual(1000f, boardCanvas.rect.height, 0.5f, "The information board must stay as it is.");
            Color boardPanel = boardCanvas.GetComponent<Image>().color;
            Material boardFrame = boardCanvas.parent.Find("Frame").GetComponent<Renderer>().sharedMaterial;

            // Worst-case live content.
            var samples = Object.FindFirstObjectByType<SampleManager>();
            samples.SelectNext();
            var robotPanel = Object.FindFirstObjectByType<RobotControlPanel>();
            var robot = Object.FindFirstObjectByType<LabAssistantRobot>();
            robotPanel.GoToStation(robot.FindStationIndex("Laboratory Workbench"));
            Object.FindFirstObjectByType<LabDirectory>().LocateInstrument(0);
            yield return new WaitForSeconds(0.5f);

            foreach (string consoleName in new[] { "Sample Console", "Robot Console" })
            {
                GameObject console = GameObject.Find(consoleName);
                Assert.IsNotNull(console, consoleName + " is missing.");
                var canvas = (RectTransform)console.transform.Find("Canvas");
                Assert.IsNotNull(canvas, consoleName + " has no canvas.");

                // Same construction and colours as the information board.
                foreach (string part in new[] { "Frame", "Bezel", "Screen Backing", "Name Plaque" })
                {
                    Assert.IsNotNull(console.transform.Find(part), $"{consoleName}: 3D part '{part}' is missing.");
                }

                Assert.AreSame(boardFrame, console.transform.Find("Frame").GetComponent<Renderer>().sharedMaterial, consoleName + ": frame material differs from the information board.");
                Assert.AreEqual(boardPanel, canvas.GetComponent<Image>().color, consoleName + ": panel colour differs from the information board.");
                Assert.IsNotNull(canvas.Find("Header Band"), consoleName + " has no header band.");
                Assert.IsNotNull(canvas.Find("Emblem").GetComponent<RawImage>().texture, consoleName + " has no pictogram.");
                Assert.GreaterOrEqual(canvas.Find("Title").GetComponent<TMP_Text>().fontSize, 48f, consoleName + ": the title must be clearly the largest text.");

                // 1.20 m x 1.00 m, usable by mouse and by controller ray.
                Assert.AreEqual(1200f, canvas.rect.width, 0.5f);
                Assert.AreEqual(1000f, canvas.rect.height, 0.5f);
                Assert.AreEqual(0.001f, canvas.lossyScale.x, 0.00001f);
                Assert.IsNotNull(canvas.GetComponent<GraphicRaycaster>());

                int texts = 0;
                foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>(false))
                {
                    if (string.IsNullOrWhiteSpace(text.text)) continue;
                    texts++;
                    text.ForceMeshUpdate();
                    string label = $"[{consoleName}] '{text.name}' (\"{text.text}\")";
                    Assert.GreaterOrEqual(text.fontSize, MinimumFontSize - 0.01f, label + " is smaller than 24 mm.");
                    Assert.AreNotEqual(TextOverflowModes.Truncate, text.overflowMode, label + " can be truncated.");
                    Assert.AreNotEqual(TextOverflowModes.Ellipsis, text.overflowMode, label + " can be truncated.");
                    Assert.IsFalse(text.isTextTruncated, label + " is truncated.");
                    Assert.Greater(text.color.a, 0.95f, label + " is not fully opaque.");
                    Assert.LessOrEqual(text.preferredHeight, text.rectTransform.rect.height + 2f, label + " is taller than its box.");
                }

                Assert.GreaterOrEqual(texts, 18, consoleName + " lost some of its content.");

                // Every button is still wired.
                int buttons = 0;
                foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
                {
                    buttons++;
                    Assert.Greater(button.onClick.GetPersistentEventCount(), 0, $"{consoleName}: button '{button.name}' is not wired.");
                    Assert.IsNotNull(button.onClick.GetPersistentTarget(0), $"{consoleName}: button '{button.name}' lost its target.");
                }

                Assert.GreaterOrEqual(buttons, 13, consoleName + " lost some of its buttons.");
            }

            // Functions are unchanged: the buttons still drive the same scripts.
            int before = samples.SampleCount;
            Click(GameObject.Find("Sample Console").transform, "Create BEAKER");
            Assert.AreEqual(Mathf.Min(before + 1, samples.MaximumSamples), samples.SampleCount, "CREATE BEAKER no longer creates a sample.");
            Click(GameObject.Find("Robot Console").transform, "STOP ROBOT");
            Assert.AreEqual("STOP ROBOT", robotPanel.LastCommand, "STOP ROBOT no longer reaches the RobotControlPanel.");
        }

        private static void Click(Transform root, string buttonName)
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.name != buttonName) continue;
                ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
                return;
            }

            Assert.Fail($"Button '{buttonName}' not found.");
        }
    }
}
