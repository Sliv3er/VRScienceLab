// HeadlessSim harness: teleportation checks on the built, running laboratory scene.
// Static part: the floor is a teleportation surface the Starter Assets Teleport Interactor accepts.
// Gesture part (needs -StarterAssets): push the thumbstick, aim, release, and the XR Origin moves.
// Not part of the Unity project.
using System;
using System.Collections.Generic;
using System.Linq;
using HeadlessSim;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using VRScienceLab.Module2;

public static class TeleportChecks
{
    private const int TeleportLayerBit = 1 << 31;
    private const int StarterAssetsTeleportRaycastMask = unchecked((int)0x80000021); // physics layers 0, 5, 31

    public static void Run(CheckContext ctx)
    {
        ctx.Section("Teleportation: surface on the laboratory floor");

        List<BaseTeleportationInteractable> surfaces = ctx.FindAll<BaseTeleportationInteractable>(true);
        TeleportationArea area = surfaces.OfType<TeleportationArea>().FirstOrDefault(a => a.name == "Teleportation Area");
        if (!ctx.Check(area != null && surfaces.Count == 1, $"The scene has one teleportation surface, 'Teleportation Area' ({surfaces.Count} found)")) return;

        GameObject floorObject = ctx.FindObject("Floor");
        Collider floor = floorObject != null ? floorObject.GetComponent<Collider>() : null;
        ctx.Check(area.isActiveAndEnabled && area.transform.parent == null, "The surface is active and is its own root object (the environment is not modified)");
        ctx.Check(floor != null && area.colliders.Count == 1 && area.colliders[0] == floor, "It uses the collider of the laboratory floor");
        ctx.Check(floor != null && !floor.isTrigger && (StarterAssetsTeleportRaycastMask & (1 << floor.gameObject.layer)) != 0,
            $"The floor collider is solid and on physics layer {(floor != null ? floor.gameObject.layer : -1)}, which the Teleport Interactor raycasts (layers 0, 5, 31; triggers ignored)");
        ctx.Check(floorObject != null && floorObject.GetComponent<XRBaseInteractable>() == null && floorObject.GetComponents<Component>().Length == 4,
            "The Floor object is untouched (Transform, MeshFilter, MeshRenderer, BoxCollider)");
        ctx.Check(area.interactionLayers.value == TeleportLayerBit, "Interaction layer mask is layer 31 only, the layer of the Starter Assets Teleport Interactor");
        ctx.Check(area.teleportTrigger == BaseTeleportationInteractable.TeleportTrigger.OnSelectExited, "The teleport happens when the thumbstick is released (On Select Exited)");

        var manager = ctx.Find<XRInteractionManager>();
        IXRInteractable owner = null;
        bool mapped = manager != null && floor != null && manager.TryGetInteractableForCollider(floor, out owner);
        int claims = ctx.FindAll<XRBaseInteractable>(false).Count(i => { i.EnsureColliders(); return i.isActiveAndEnabled && i.colliders.Contains(floor); });
        ctx.Check(mapped && ReferenceEquals(owner, area) && claims == 1, "The XR Interaction Manager resolves the floor collider to the teleportation surface, and to nothing else");

        // Nothing else moved to the teleport layer, and the surface is invisible to the grab rays.
        List<XRBaseInteractable> others = ctx.FindAll<XRBaseInteractable>(true).Where(i => !(i is BaseTeleportationInteractable)).ToList();
        int onTeleportLayer = others.Count(i => (i.interactionLayers.value & TeleportLayerBit) != 0);
        int offDefault = others.Count(i => (i.interactionLayers.value & 1) == 0);
        ctx.Check(others.Count > 20 && onTeleportLayer == 0 && offDefault == 0, $"The {others.Count} other interactables (samples, labware, doors, buttons) stay on the Default interaction layer");

        XROrigin origin = ctx.Find<XROrigin>();
        GameObject rig = origin != null ? origin.gameObject : null;
        ControllerInputActionManager right = XRTeleportSim.FindController(rig, InteractorHandedness.Right);
        ControllerInputActionManager left = XRTeleportSim.FindController(rig, InteractorHandedness.Left);
        if (right == null)
        {
            ctx.Info("No Starter Assets rig in this run (run with -StarterAssets): the teleport gesture is not exercised.");
            ctx.Check(area.teleportationProvider == null, "Without the Starter Assets rig there is no provider to wire; the surface finds one at runtime if a rig is added");
            return;
        }

        ctx.Section("Teleportation: the gesture, with the Starter Assets rig");

        TeleportationProvider provider = rig.GetComponentInChildren<TeleportationProvider>(true);
        ctx.Check(provider != null && area.teleportationProvider == provider && provider.isActiveAndEnabled && provider.mediator != null,
            "The surface is wired to the rig's Teleportation Provider (Locomotion/Teleportation), which has its Locomotion Mediator");

        XRRayInteractor[] teleportInteractors = rig.GetComponentsInChildren<XRRayInteractor>(true).Where(i => (i.interactionLayers.value & TeleportLayerBit) != 0).ToArray();
        ctx.Check(teleportInteractors.Length == 2 && teleportInteractors.All(i => !i.gameObject.activeSelf), "Both controllers have a Teleport Interactor, hidden until the thumbstick is pushed");
        ctx.Check(teleportInteractors.All(i => (i.interactionLayers.value & area.interactionLayers.value) != 0 && (i.raycastMask.value & (1 << floor.gameObject.layer)) != 0),
            "Their interaction layer and raycast mask match the surface");
        NearFarInteractor[] grabRays = rig.GetComponentsInChildren<NearFarInteractor>(true);
        ctx.Check(grabRays.Length == 2 && grabRays.All(n => (n.interactionLayers.value & area.interactionLayers.value) == 0), "The Near-Far (grab and UI) interactors cannot select the floor");

        Vector3 start = rig.transform.position;
        float eyeHeight = origin.Camera.transform.position.y;

        // Left hand: its thumbstick is the smooth-motion stick in the Starter Assets rig.
        TeleportAttempt leftAttempt = XRTeleportSim.Teleport(rig, InteractorHandedness.Left, new Vector3(1.2f, 0f, -1.4f));
        ctx.Step(0.05f);
        ctx.Check(left != null && !leftAttempt.TeleportModeStarted && Flat(rig.transform.position, start) < 0.001f,
            "Left thumbstick: no teleport ray (that stick moves the player, as in the Starter Assets rig)");

        // Right hand: a walk around the laboratory, each jump aimed from where the previous one landed.
        var route = new (string Name, Vector3 Point)[]
        {
            ("open floor right of the start", new Vector3(1.2f, 0f, -1.4f)),
            ("in front of the analysis desk", new Vector3(2.3f, 0f, -2.9f)),
            ("rear of the laboratory", new Vector3(0.4f, 0f, -4.2f)),
            ("in front of the fume hood", new Vector3(-2.6f, 0f, -3.3f)),
            ("in front of the storage cabinet", new Vector3(-2.9f, 0f, -0.9f)),
            ("back at the workbench", new Vector3(0f, 0f, -0.35f)),
        };

        int moved = 0;
        foreach ((string name, Vector3 point) in route)
        {
            int before = provider.SimTeleportCount;
            TeleportAttempt attempt = XRTeleportSim.Teleport(rig, InteractorHandedness.Right, point);
            ctx.StepFrames(2);
            Vector3 feet = origin.Camera.transform.position;
            bool arrived = attempt.TeleportModeStarted && attempt.ValidTarget && attempt.Target == area && attempt.RequestSent
                && provider.SimTeleportCount == before + 1
                && Flat(feet, point) < 0.03f && Mathf.Abs(feet.y - eyeHeight) < 0.001f && Mathf.Abs(rig.transform.position.y - start.y) < 0.001f;
            if (arrived) moved++;
            ctx.Check(arrived, $"Right thumbstick forward, aim, release: the XR Origin lands {name} ({point.x:0.0}, {point.z:0.0})" + (arrived ? string.Empty : "  [" + attempt + "]"));
        }

        ctx.Check(moved == route.Length && teleportInteractors.All(i => !i.gameObject.activeSelf) && grabRays.All(n => n.gameObject.activeSelf),
            "After each teleport the teleport ray is hidden again and the Near-Far interactors are back");

        // Places the user must not land on.
        Vector3 here = rig.transform.position;
        var forbidden = new (string Name, Vector3 Point)[]
        {
            ("the workbench top", new Vector3(0.5f, 0.9f, 0.6f)),
            ("the wall behind the bench", new Vector3(-1.2f, 1.6f, 1.25f)),
            ("the island table", new Vector3(0f, 0.9f, -2.6f)),
        };
        foreach ((string name, Vector3 point) in forbidden)
        {
            int before = provider.SimTeleportCount;
            TeleportAttempt attempt = XRTeleportSim.Teleport(rig, InteractorHandedness.Right, point);
            ctx.StepFrames(2);
            ctx.Check(attempt.TeleportModeStarted && attempt.RayHit && !attempt.ValidTarget && provider.SimTeleportCount == before && Flat(rig.transform.position, here) < 0.001f,
                $"Aiming at {name}: the ray is not valid and the player stays ({(attempt.HitCollider != null ? "stopped by '" + attempt.HitCollider.name + "'" : attempt.Reason)})");
        }

        // Grip cancels a teleport that was already aimed at valid floor.
        {
            int before = provider.SimTeleportCount;
            TeleportAttempt attempt = XRTeleportSim.Teleport(rig, InteractorHandedness.Right, new Vector3(1.2f, 0f, -1.4f), true);
            ctx.StepFrames(2);
            ctx.Check(attempt.ValidTarget && !attempt.RequestSent && provider.SimTeleportCount == before && Flat(rig.transform.position, here) < 0.001f,
                "Pressing grip while aiming cancels the teleport");
        }

        // The other controller interactions still work after teleporting.
        XRGrabInteractable grabbable = ctx.FindAll<XRGrabInteractable>(false).FirstOrDefault(g => g.isActiveAndEnabled && g.GetComponentInParent<LabSample>() != null);
        bool grabbed = grabbable != null && XRSim.Grab(grabbable);
        ctx.Step(0.1f);
        bool released = grabbed && XRSim.Release(grabbable);
        ctx.Check(grabbed && released, "A sample can still be grabbed and released after teleporting");

        Coverage(ctx, floor, teleportInteractors[0]);

        rig.transform.position = start;
        ctx.Step(0.2f);
    }

    /// <summary>Which part of the room is open floor for the teleport ray, and whether something flat on the floor makes dead spots.</summary>
    private static void Coverage(CheckContext ctx, Collider floor, XRRayInteractor interactor)
    {
        const float minX = -4.4f, maxX = 4.4f, minZ = -4.9f, maxZ = 1.15f, step = 0.2f;
        int samples = 0, open = 0;
        var flatBlockers = new Dictionary<string, int>();
        for (float x = minX; x <= maxX + 0.001f; x += step)
        {
            for (float z = minZ; z <= maxZ + 0.001f; z += step)
            {
                samples++;
                if (!Physics.Raycast(new Vector3(x, 2.6f, z), Vector3.down, out RaycastHit hit, 5f, interactor.raycastMask.value, interactor.raycastTriggerInteraction)) continue;
                if (hit.collider == floor) { open++; continue; }
                if (hit.collider.bounds.max.y < 0.08f)
                {
                    flatBlockers.TryGetValue(hit.collider.name, out int count);
                    flatBlockers[hit.collider.name] = count + 1;
                }
            }
        }

        float percent = 100f * open / samples;
        ctx.Check(percent > 45f, $"{open} of {samples} points of a 0.2 m grid ({percent:0} %) are open floor the user can teleport to; the rest is under furniture and equipment");
        ctx.Check(flatBlockers.Count == 0, flatBlockers.Count == 0
            ? "Nothing flat lies on the floor that would block the teleport ray (no dead spots)"
            : "Flat colliders on the floor block the teleport ray: " + string.Join(", ", flatBlockers.Select(p => $"{p.Key} x{p.Value}")));
    }

    private static float Flat(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }
}
