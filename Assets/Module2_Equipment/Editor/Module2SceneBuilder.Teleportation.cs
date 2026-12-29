using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace VRScienceLab.Module2.EditorTools
{
    // Teleportation.
    //
    // The Starter Assets rig already carries everything on the player's side: a Teleport Interactor
    // on each controller (an XRRayInteractor with a projectile curve, interaction layer 31), the
    // ControllerInputActionManager that shows it while the right thumbstick is pushed forward, and
    // the Teleportation Provider under "Locomotion". None of that is touched here.
    //
    // What the scene has to provide is a teleportation surface: an interactable on interaction
    // layer 31 that owns the collider the teleport ray lands on. Without one the ray appears but
    // stays invalid and releasing the stick does nothing. This file creates that surface:
    //
    //   Teleportation Area (root object)
    //     TeleportationArea    colliders = the floor's BoxCollider, interaction layer 31,
    //                          teleportation provider = the rig's provider
    //
    // The floor object itself is not modified: the area only references its collider. Furniture,
    // walls and the screens' stands keep blocking the ray, so the user can only land on open floor.
    public static partial class Module2SceneBuilder
    {
        public const string TeleportAreaName = "Teleportation Area";

        /// <summary>Interaction layer used by the Starter Assets Teleport Interactor (named "Teleport" by XRI's project validation).</summary>
        public const int TeleportInteractionLayer = 31;

        /// <summary>
        /// Makes sure the open scene has a teleportation surface on the laboratory floor, wired to
        /// the rig. Safe to run again: it replaces its own object and repairs, without replacing
        /// them, teleportation interactables that somebody added by hand.
        /// </summary>
        private static TeleportationArea BuildTeleportation(GameObject rig)
        {
            Collider floor = FindFloorCollider();
            if (floor == null)
            {
                Debug.LogError("[Module2SceneBuilder] Teleportation: no 'Floor' collider found under 'Environment'. No teleportation surface was created.");
                return null;
            }

            TeleportationProvider provider = rig != null ? rig.GetComponentInChildren<TeleportationProvider>(true) : null;
            if (provider == null) provider = Object.FindFirstObjectByType<TeleportationProvider>(FindObjectsInactive.Include);
            InteractionLayerMask teleportLayer = 1 << TeleportInteractionLayer;

            // Remove the surface of a previous run, then look at what else is in the scene.
            bool floorAlreadyCovered = false;
            foreach (BaseTeleportationInteractable existing in Object.FindObjectsByType<BaseTeleportationInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (existing.gameObject.name == TeleportAreaName && existing.transform.parent == null)
                {
                    Object.DestroyImmediate(existing.gameObject);
                    continue;
                }

                // A surface added by hand: keep it, and repair the two settings that make the
                // teleport ray ignore it (wrong interaction layer, no provider).
                bool changed = false;
                if ((existing.interactionLayers.value & teleportLayer.value) == 0)
                {
                    existing.interactionLayers = existing.interactionLayers.value | teleportLayer.value;
                    changed = true;
                }

                if (existing.teleportationProvider == null && provider != null)
                {
                    existing.teleportationProvider = provider;
                    changed = true;
                }

                if (changed)
                {
                    EditorUtility.SetDirty(existing);
                    Debug.Log($"[Module2SceneBuilder] Teleportation: repaired '{existing.name}' (interaction layer {TeleportInteractionLayer}, provider).");
                }

                if (OwnsCollider(existing, floor)) floorAlreadyCovered = true;
            }

            TeleportationArea area = null;
            if (floorAlreadyCovered)
            {
                Debug.Log("[Module2SceneBuilder] Teleportation: the floor already belongs to a teleportation interactable of the scene; it was kept.");
            }
            else
            {
                // Built inactive so the collider list is complete before the component registers.
                var areaObject = new GameObject(TeleportAreaName);
                areaObject.SetActive(false);
                areaObject.transform.position = new Vector3(floor.bounds.center.x, floor.bounds.max.y, floor.bounds.center.z);
                area = areaObject.AddComponent<TeleportationArea>();
                area.colliders.Clear();
                area.colliders.Add(floor);
                area.interactionLayers = teleportLayer;
                area.selectMode = InteractableSelectMode.Multiple; // either hand, like the component's own default
                area.teleportationProvider = provider;
                areaObject.SetActive(true);
                EditorUtility.SetDirty(area);
            }

            ReportTeleportationSetup(rig, provider, floor);
            return area;
        }

        /// <summary>Collider of the laboratory floor (Environment/.../Floor).</summary>
        private static Collider FindFloorCollider()
        {
            GameObject environment = GameObject.Find("Environment");
            Transform floor = environment != null ? FindDeep(environment.transform, "Floor") : null;
            if (floor == null)
            {
                GameObject byName = GameObject.Find("Floor");
                floor = byName != null ? byName.transform : null;
            }

            if (floor == null) return null;
            foreach (Collider collider in floor.GetComponents<Collider>())
            {
                if (!collider.isTrigger) return collider;
            }

            return null;
        }

        /// <summary>True when the interactable uses <paramref name="collider"/> (explicit list, or its own and its children's colliders when the list is empty, like XRI).</summary>
        private static bool OwnsCollider(XRBaseInteractable interactable, Collider collider)
        {
            List<Collider> colliders = interactable.colliders;
            bool anyAssigned = false;
            for (int i = 0; i < colliders.Count; i++)
            {
                if (colliders[i] == null) continue;
                anyAssigned = true;
                if (colliders[i] == collider) return true;
            }

            return !anyAssigned && collider.transform.IsChildOf(interactable.transform);
        }

        /// <summary>Checks the player's side of teleportation and says in the Console what is missing. Changes nothing.</summary>
        private static void ReportTeleportationSetup(GameObject rig, TeleportationProvider provider, Collider floor)
        {
            int teleportInteractors = 0, blind = 0;
            if (rig != null)
            {
                foreach (XRRayInteractor interactor in rig.GetComponentsInChildren<XRRayInteractor>(true))
                {
                    if ((interactor.interactionLayers.value & (1 << TeleportInteractionLayer)) == 0) continue;
                    teleportInteractors++;
                    if ((interactor.raycastMask.value & (1 << floor.gameObject.layer)) == 0) blind++;
                }
            }

            if (provider == null)
            {
                Debug.LogWarning("[Module2SceneBuilder] Teleportation: the XR rig has no Teleportation Provider. The floor is ready, but nothing can move the player. Import the Starter Assets sample (VR Science Lab > Module 2 > Set Up Project) and build again.");
            }

            if (teleportInteractors == 0)
            {
                Debug.LogWarning("[Module2SceneBuilder] Teleportation: the XR rig has no Teleport Interactor (a ray interactor on interaction layer 31). The floor is ready, but no controller can aim at it. Import the Starter Assets sample (VR Science Lab > Module 2 > Set Up Project) and build again.");
            }
            else if (blind > 0)
            {
                Debug.LogWarning($"[Module2SceneBuilder] Teleportation: {blind} Teleport Interactor(s) do not raycast against physics layer {floor.gameObject.layer} ('{LayerMask.LayerToName(floor.gameObject.layer)}'), the layer of the floor. Add that layer to their Raycast Mask.");
            }

            if (provider != null && teleportInteractors > 0 && blind == 0)
            {
                Debug.Log($"[Module2SceneBuilder] Teleportation ready: floor surface on interaction layer {TeleportInteractionLayer}, {teleportInteractors} Teleport Interactor(s), provider '{provider.name}'. Push the right thumbstick forward, aim at the floor, release.");
            }
        }

        // ------------------------------------------------------------------
        // In-place update of an existing scene
        // ------------------------------------------------------------------

        /// <summary>
        /// Applies the teleportation surface and the redesigned side boards to the scene that is
        /// open, without rebuilding it: everything else in the scene is left exactly as it is.
        /// </summary>
        [MenuItem("VR Science Lab/Module 2/Update Open Scene (Teleport + Side Boards)", false, 2)]
        public static void UpdateOpenScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            GameObject interfaceRoot = GameObject.Find("Interface");
            var context = new BuildContext
            {
                SampleManager = Object.FindFirstObjectByType<SampleManager>(FindObjectsInactive.Include),
                Robot = Object.FindFirstObjectByType<LabAssistantRobot>(FindObjectsInactive.Include),
                Directory = Object.FindFirstObjectByType<LabDirectory>(FindObjectsInactive.Include),
            };
            XROrigin origin = Object.FindFirstObjectByType<XROrigin>(FindObjectsInactive.Include);
            context.XRRig = origin != null ? origin.gameObject : null;

            bool stationsMatch = context.Robot != null && new SerializedObject(context.Robot).FindProperty("stations").arraySize == RobotStationSpecs.Length;
            if (interfaceRoot == null || context.SampleManager == null || context.Robot == null || context.Directory == null || !stationsMatch)
            {
                const string message = "The open scene is not the current Module 2 laboratory scene (Interface, SampleManager, robot with its seven stations or LabDirectory not found). Open Module2_Lab, or run VR Science Lab > Module 2 > Build Lab Scene.";
                if (Application.isBatchMode) Debug.LogError("[Module2SceneBuilder] " + message);
                else EditorUtility.DisplayDialog("Module 2", message, "OK");
                return;
            }

            if (!CheckTextMeshProResources()) return;
            EnsureFolders();
            ProceduralMeshFactory.BeginBuild();
            context.Palette = CreateMaterials();

            // ---- Side boards: remove the two old consoles and their stands, then build the new ones.
            Transform root = interfaceRoot.transform;
            var obsolete = new List<GameObject>();
            foreach (Transform child in root)
            {
                if (child.name == "Sample Console" || child.name == "Robot Console" || child.name == "Stand") obsolete.Add(child.gameObject);
            }

            // The search report of the old robot console listens to the directory: drop that link.
            for (int i = context.Directory.onSearchCompleted.GetPersistentEventCount() - 1; i >= 0; i--)
            {
                Object target = context.Directory.onSearchCompleted.GetPersistentTarget(i);
                var component = target as Component;
                bool dead = target == null;
                if (!dead && component != null)
                {
                    foreach (GameObject old in obsolete)
                    {
                        if (component.transform.IsChildOf(old.transform)) dead = true;
                    }
                }

                if (dead) UnityEventTools.RemovePersistentListener(context.Directory.onSearchCompleted, i);
            }

            foreach (GameObject old in obsolete) Object.DestroyImmediate(old);

            PrepareInterface(context);
            BuildSideBoards(context, root);

            // ---- Teleportation surface.
            BuildTeleportation(context.XRRig);

            EditorUtility.SetDirty(context.Directory);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!string.IsNullOrEmpty(scene.path) && EditorSceneManager.SaveScene(scene))
            {
                Debug.Log($"[Module2SceneBuilder] Open scene updated and saved ({scene.path}): teleportation surface and the two side boards. Nothing else was changed.");
            }
            else
            {
                Debug.Log("[Module2SceneBuilder] Open scene updated: teleportation surface and the two side boards. Save the scene (Ctrl+S) to keep the changes.");
            }
        }
    }
}
