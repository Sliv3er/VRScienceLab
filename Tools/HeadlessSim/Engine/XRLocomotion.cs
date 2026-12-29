// HeadlessSim: XR Interaction Toolkit 3.x locomotion and teleportation stand-ins.
// Modelled on the 3.6.1 sources: TeleportationArea / BaseTeleportationInteractable,
// TeleportationProvider, LocomotionMediator, XRBodyTransformer, and the Starter Assets
// ControllerInputActionManager that shows the Teleport Interactor while the thumbstick is pushed
// forward. XRTeleportSim plays the user's side: push the stick, aim, release.
// Not part of the Unity project.
using System;
using System.Collections.Generic;
using System.Linq;
using HeadlessSim;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace UnityEngine.XR.Interaction.Toolkit.Locomotion
{
    public class XRBodyTransformer : MonoBehaviour
    {
        [SerializeField] private XROrigin m_XROrigin;
        public bool useCharacterControllerIfExists = true;
        public XROrigin xrOrigin
        {
            get => m_XROrigin != null ? m_XROrigin : Simulation.FindAll<XROrigin>(false).FirstOrDefault();
            set => m_XROrigin = value;
        }
    }

    public class LocomotionMediator : MonoBehaviour { }

    public abstract class LocomotionProvider : MonoBehaviour
    {
        [SerializeField] private LocomotionMediator m_Mediator;
        public int transformationPriority;

        public LocomotionMediator mediator
        {
            get
            {
                if (m_Mediator == null) m_Mediator = GetComponentInParent<LocomotionMediator>();
                if (m_Mediator == null) m_Mediator = Simulation.FindAll<LocomotionMediator>(false).FirstOrDefault();
                return m_Mediator;
            }
            set => m_Mediator = value;
        }

        /// <summary>Like XRI: a provider without a Locomotion Mediator logs an error and disables itself.</summary>
        protected virtual void OnEnable()
        {
            if (mediator != null) return;
            Debug.LogError($"Locomotion Provider requires a Locomotion Mediator in its parent hierarchy or in the scene: '{name}' was disabled.");
            enabled = false;
        }
    }
}

namespace UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation
{
    public enum MatchOrientation { WorldSpaceUp, TargetUp, TargetUpAndForward, None }

    public struct TeleportRequest
    {
        public Vector3 destinationPosition;
        public Quaternion destinationRotation;
        public float requestTime;
        public MatchOrientation matchOrientation;
    }

    public class TeleportingEventArgs : BaseInteractionEventArgs
    {
        public TeleportRequest teleportRequest { get; set; }
    }

    [Serializable] public sealed class TeleportingEvent : UnityEvent<TeleportingEventArgs> { }

    public class TeleportationProvider : LocomotionProvider
    {
        public float delayTime;
        protected TeleportRequest currentRequest { get; set; }
        protected bool validRequest { get; set; }

        /// <summary>Simulator: number of teleports applied since the scene was loaded.</summary>
        public int SimTeleportCount { get; private set; }

        /// <summary>Simulator: number of requests queued since the scene was loaded.</summary>
        public int SimQueuedCount { get; private set; }

        public virtual bool QueueTeleportRequest(TeleportRequest teleportRequest)
        {
            currentRequest = teleportRequest;
            validRequest = true;
            SimQueuedCount++;
            return true;
        }

        protected virtual void Update()
        {
            if (!validRequest) return;
            validRequest = false;

            LocomotionMediator locomotionMediator = mediator;
            XRBodyTransformer body = locomotionMediator != null ? locomotionMediator.GetComponent<XRBodyTransformer>() : null;
            XROrigin origin = body != null ? body.xrOrigin : null;
            if (origin == null || origin.Camera == null)
            {
                Debug.LogError("Teleportation Provider: no XR Body Transformer with an XR Origin; the teleport request was dropped.");
                return;
            }

            // Like XRI: the user's feet (the point of the floor below the camera) go to the destination.
            Vector3 heightAdjustment = origin.transform.up * origin.CameraInOriginSpacePos.y;
            origin.MoveCameraToWorldLocation(currentRequest.destinationPosition + heightAdjustment);
            SimTeleportCount++;
        }
    }

    public abstract class BaseTeleportationInteractable : XRBaseInteractable
    {
        public enum TeleportTrigger { OnSelectExited, OnSelectEntered, OnActivated, OnDeactivated }

        [SerializeField] private TeleportationProvider m_TeleportationProvider;
        [SerializeField] private MatchOrientation m_MatchOrientation = MatchOrientation.WorldSpaceUp;
        [SerializeField] private bool m_MatchDirectionalInput;
        [SerializeField] private TeleportTrigger m_TeleportTrigger = TeleportTrigger.OnSelectExited;
        [SerializeField] private bool m_FilterSelectionByHitNormal;
        [SerializeField] private float m_UpNormalToleranceDegrees = 30f;
        [SerializeField] private TeleportingEvent m_Teleporting = new TeleportingEvent();

        public TeleportationProvider teleportationProvider { get => m_TeleportationProvider; set => m_TeleportationProvider = value; }
        public MatchOrientation matchOrientation { get => m_MatchOrientation; set => m_MatchOrientation = value; }
        public bool matchDirectionalInput { get => m_MatchDirectionalInput; set => m_MatchDirectionalInput = value; }
        public TeleportTrigger teleportTrigger { get => m_TeleportTrigger; set => m_TeleportTrigger = value; }
        public bool filterSelectionByHitNormal { get => m_FilterSelectionByHitNormal; set => m_FilterSelectionByHitNormal = value; }
        public float upNormalToleranceDegrees { get => m_UpNormalToleranceDegrees; set => m_UpNormalToleranceDegrees = value; }
        public TeleportingEvent teleporting { get => m_Teleporting; set => m_Teleporting = value; }

        protected override void Awake()
        {
            base.Awake();
            if (m_TeleportationProvider == null) m_TeleportationProvider = FindProvider();
        }

        private static TeleportationProvider FindProvider()
        {
            return Simulation.FindAll<TeleportationProvider>(false).FirstOrDefault(p => p.isActiveAndEnabled);
        }

        protected virtual bool GenerateTeleportRequest(IXRInteractor interactor, RaycastHit raycastHit, ref TeleportRequest teleportRequest) => false;

        protected bool SendTeleportRequest(IXRInteractor interactor)
        {
            if (interactor == null) return false;
            if (m_TeleportationProvider == null) m_TeleportationProvider = FindProvider();
            if (m_TeleportationProvider == null)
            {
                Debug.LogWarning("Teleportation Provider was null and one could not be found in the scene: Teleport request failed.");
                return false;
            }

            // The ray's current hit must still resolve to this interactable.
            var rayInteractor = interactor as XRRayInteractor;
            var raycastHit = new RaycastHit();
            if (rayInteractor != null)
            {
                if (!rayInteractor.TryGetCurrent3DRaycastHit(out raycastHit)) return false;
                XRInteractionManager manager = interactionManager;
                if (manager == null || !manager.TryGetInteractableForCollider(raycastHit.collider, out IXRInteractable hitInteractable) || !ReferenceEquals(hitInteractable, this)) return false;
            }

            var teleportRequest = new TeleportRequest { matchOrientation = m_MatchOrientation, requestTime = Time.time };
            if (!GenerateTeleportRequest(interactor, raycastHit, ref teleportRequest)) return false;
            bool queued = m_TeleportationProvider.QueueTeleportRequest(teleportRequest);
            if (queued) m_Teleporting.Invoke(new TeleportingEventArgs { interactorObject = interactor, interactableObject = this, teleportRequest = teleportRequest });
            return queued;
        }

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (m_TeleportTrigger == TeleportTrigger.OnSelectEntered) SendTeleportRequest(args.interactorObject);
            base.OnSelectEntered(args);
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            if (m_TeleportTrigger == TeleportTrigger.OnSelectExited && !args.isCanceled) SendTeleportRequest(args.interactorObject);
            base.OnSelectExited(args);
        }
    }

    public class TeleportationArea : BaseTeleportationInteractable
    {
        protected override bool GenerateTeleportRequest(IXRInteractor interactor, RaycastHit raycastHit, ref TeleportRequest teleportRequest)
        {
            if (raycastHit.collider == null) return false;
            teleportRequest.destinationPosition = raycastHit.point;
            teleportRequest.destinationRotation = transform.rotation;
            return true;
        }
    }

    public class TeleportationAnchor : BaseTeleportationInteractable
    {
        [SerializeField] private Transform m_TeleportAnchorTransform;
        public Transform teleportAnchorTransform { get => m_TeleportAnchorTransform != null ? m_TeleportAnchorTransform : transform; set => m_TeleportAnchorTransform = value; }

        protected override bool GenerateTeleportRequest(IXRInteractor interactor, RaycastHit raycastHit, ref TeleportRequest teleportRequest)
        {
            teleportRequest.destinationPosition = teleportAnchorTransform.position;
            teleportRequest.destinationRotation = teleportAnchorTransform.rotation;
            return true;
        }
    }
}

namespace UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets
{
    /// <summary>
    /// Stand-in for the Starter Assets script of the same name: one per controller. It keeps the
    /// Teleport Interactor switched off and shows it while the "Teleport Mode" action is performed
    /// (thumbstick pushed forward), unless that hand's thumbstick is used for smooth motion.
    /// </summary>
    public class ControllerInputActionManager : MonoBehaviour
    {
        [SerializeField] private NearFarInteractor m_NearFarInteractor;
        [SerializeField] private XRRayInteractor m_TeleportInteractor;
        [SerializeField] private bool m_SmoothMotionEnabled;
        [SerializeField] private bool m_SmoothTurnEnabled;

        public NearFarInteractor nearFarInteractor { get => m_NearFarInteractor; set => m_NearFarInteractor = value; }
        public XRRayInteractor teleportInteractor { get => m_TeleportInteractor; set => m_TeleportInteractor = value; }
        public bool smoothMotionEnabled { get => m_SmoothMotionEnabled; set => m_SmoothMotionEnabled = value; }
        public bool smoothTurnEnabled { get => m_SmoothTurnEnabled; set => m_SmoothTurnEnabled = value; }

        /// <summary>The "Teleport Mode" action is only enabled when the thumbstick is not used for smooth motion.</summary>
        public bool TeleportModeEnabled => isActiveAndEnabled && !m_SmoothMotionEnabled && m_TeleportInteractor != null;

        private void OnEnable()
        {
            if (m_TeleportInteractor != null) m_TeleportInteractor.gameObject.SetActive(false);
        }

        /// <summary>Thumbstick pushed forward ("Teleport Mode" performed).</summary>
        public bool SimStartTeleport()
        {
            if (!TeleportModeEnabled) return false;
            m_TeleportInteractor.gameObject.SetActive(true);
            if (m_NearFarInteractor != null && !m_NearFarInteractor.hasSelection) m_NearFarInteractor.gameObject.SetActive(false);
            return true;
        }

        /// <summary>Thumbstick released, or grip pressed ("Teleport Mode Cancel").</summary>
        public void SimEndTeleport()
        {
            if (m_TeleportInteractor != null) m_TeleportInteractor.gameObject.SetActive(false);
            if (m_NearFarInteractor != null) m_NearFarInteractor.gameObject.SetActive(true);
        }
    }
}

namespace UnityEngine.XR.Interaction.Toolkit
{
    /// <summary>What happened during one simulated teleport gesture.</summary>
    public sealed class TeleportAttempt
    {
        public bool TeleportModeStarted;
        public bool RayHit;
        public Collider HitCollider;
        public Vector3 HitPoint;
        public bool ValidTarget;
        public BaseTeleportationInteractable Target;
        public bool RequestSent;
        public string Reason = "";

        public override string ToString()
        {
            string hit = RayHit ? $"ray hit '{(HitCollider != null ? HitCollider.name : "?")}' at {HitPoint.ToString("0.00")}" : "ray hit nothing";
            return $"{(RequestSent ? "request sent" : "no request")}; {hit}{(Reason.Length > 0 ? "; " + Reason : "")}";
        }
    }

    /// <summary>Simulator: plays the teleport gesture of the Starter Assets rig.</summary>
    public static class XRTeleportSim
    {
        /// <summary>The controller's teleport manager for one hand, or null.</summary>
        public static Samples.StarterAssets.ControllerInputActionManager FindController(GameObject rig, InteractorHandedness hand)
        {
            if (rig == null) return null;
            return rig.GetComponentsInChildren<Samples.StarterAssets.ControllerInputActionManager>(true)
                .FirstOrDefault(m => m.teleportInteractor != null && m.teleportInteractor.handedness == hand);
        }

        /// <summary>
        /// Push the thumbstick forward on <paramref name="hand"/>, aim the teleport curve at
        /// <paramref name="aimPoint"/>, then release the stick (or press grip to cancel). The
        /// teleport itself is applied by the Teleportation Provider on the next frame.
        /// </summary>
        public static TeleportAttempt Teleport(GameObject rig, InteractorHandedness hand, Vector3 aimPoint, bool cancelWithGrip = false)
        {
            var attempt = new TeleportAttempt();
            if (!Application.isPlaying) { attempt.Reason = "XR interactions need play mode"; return attempt; }

            Samples.StarterAssets.ControllerInputActionManager controller = FindController(rig, hand);
            if (controller == null) { attempt.Reason = $"no Teleport Interactor on the {hand} controller"; return attempt; }
            if (!controller.SimStartTeleport())
            {
                attempt.Reason = controller.smoothMotionEnabled
                    ? $"the {hand} thumbstick is used for smooth motion: Teleport Mode is disabled on that hand"
                    : "Teleport Mode is disabled";
                return attempt;
            }

            attempt.TeleportModeStarted = true;
            XRRayInteractor interactor = controller.teleportInteractor;
            XRInteractionManager manager = interactor.interactionManager;

            // Aim, cast, and resolve the first collider on the curve to an interactable.
            interactor.SimAimAt(aimPoint);
            if (interactor.SimCast(out RaycastHit hit))
            {
                attempt.RayHit = true;
                attempt.HitCollider = hit.collider;
                attempt.HitPoint = hit.point;
                if (manager == null) attempt.Reason = "no XR Interaction Manager";
                else if (!manager.TryGetInteractableForCollider(hit.collider, out IXRInteractable interactable)) attempt.Reason = "the collider belongs to no interactable (it blocks the ray)";
                else if ((interactor.interactionLayers.value & interactable.interactionLayers.value) == 0) attempt.Reason = "interaction layers do not overlap";
                else if (!(interactable is BaseTeleportationInteractable)) attempt.Reason = "not a teleportation interactable";
                else
                {
                    attempt.Target = (BaseTeleportationInteractable)interactable;
                    attempt.ValidTarget = attempt.Target.IsSelectableBy(interactor);
                }
            }
            else attempt.Reason = "the curve ends without touching a collider";

            if (attempt.ValidTarget)
            {
                TeleportationProvider provider = attempt.Target.teleportationProvider;
                int before = provider != null ? provider.SimQueuedCount : 0;

                // Select is held while the stick is forward (State trigger) and exits on release.
                XRSim.SelectEnter(interactor, attempt.Target);
                XRSim.SelectExit(interactor, attempt.Target, cancelWithGrip);

                provider = attempt.Target.teleportationProvider;
                attempt.RequestSent = provider != null && provider.SimQueuedCount > before;
                if (cancelWithGrip) attempt.Reason = "cancelled with the grip button";
                else if (!attempt.RequestSent) attempt.Reason = provider == null ? "no Teleportation Provider" : "the interactable did not send a request";
            }

            controller.SimEndTeleport();
            return attempt;
        }
    }
}
