using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using Unity.XR.CoreUtils;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using UnityEngine.XR.Management;

#if XR_HANDS_1_1_OR_NEWER
using UnityEngine.XR.Hands;
#endif

namespace ElectroLab.XR
{
    /// <summary>
    /// Master XR Runtime and Calibration Manager for Meta Quest 3S (and OpenXR VR devices).
    /// Enforces calibrated XR Origin base World Y position: exactly 0.0m (ground floor) in
    /// ElectroLab_Main, and 1.45m in ElectroLab_Menu.
    /// Preserves genuine 6DoF physical head tracking without artificial camera double-offsets.
    /// </summary>
    public class QuestXRRuntimeManager : MonoBehaviour
    {
        private static QuestXRRuntimeManager instance;
        public static QuestXRRuntimeManager Instance => instance;

        /// <summary>
        /// Exact mandated World Y elevation for the XR Origin base rig in Menu lobby (1.45m).
        /// Retained as public constant for backwards compatibility.
        /// </summary>
        public const float RequiredRigWorldY = 1.45f;
        public const float MenuRigWorldY = 1.45f;
        public const float MainLabRigWorldY = 0.0f;
        public const float DefaultDeviceStandingEyeHeight = 1.60f;

        [Header("XR Height & Calibration Settings")]
        [Tooltip("Target XR Origin World Y position (0.0m for Main Laboratory floor, 1.45m for Menu lobby).")]
        [SerializeField] private float targetRigWorldY = RequiredRigWorldY;
        [Tooltip("Maximum duration in seconds to poll for XR subsystem initialization.")]
        [SerializeField] private float subsystemTimeout = 5.0f;

        /// <summary>
        /// True if the current active scene is the Main Laboratory.
        /// </summary>
        public static bool IsMainLabScene => string.Equals(SceneManager.GetActiveScene().name, "ElectroLab_Main", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Resolves the intended base rig elevation: 0.0m for ElectroLab_Main floor, or targetRigWorldY (1.45m) for Menu.
        /// </summary>
        public float EffectiveTargetRigWorldY => IsMainLabScene ? MainLabRigWorldY : targetRigWorldY;

        // Runtime Subsystems & References
        private XROrigin xrOrigin;
        private Camera mainCamera;
        private UnityEngine.InputSystem.XR.TrackedPoseDriver cameraPoseDriver;
        private XRInputSubsystem inputSubsystem;
        private XRDisplaySubsystem displaySubsystem;

        // Controller References
        private UnityEngine.InputSystem.XR.TrackedPoseDriver leftControllerPoseDriver;
        private UnityEngine.InputSystem.XR.TrackedPoseDriver rightControllerPoseDriver;
        private Transform leftControllerTransform;
        private Transform rightControllerTransform;
        private Transform leftControllerVisual;
        private Transform rightControllerVisual;

        // Runtime Tracking State
        private bool isXrInitialized = false;
        private bool isDisplaySubsystemRunning = false;
        private bool isInputSubsystemRunning = false;
        private TrackingOriginModeFlags supportedTrackingModes = TrackingOriginModeFlags.Unknown;
        private TrackingOriginModeFlags currentTrackingMode = TrackingOriginModeFlags.Unknown;
        private bool floorRequestSucceeded = false;
        private bool hmdDetected = false;
        private bool hmdIsTracked = false;
        private bool hmdHasPosition = false;
        private bool hmdHasRotation = false;
        private Vector3 lastHmdPosition = Vector3.zero;
        private Quaternion lastHmdRotation = Quaternion.identity;

        private bool leftControllerTracked = false;
        private bool rightControllerTracked = false;
        private bool leftHandTracked = false;
        private bool rightHandTracked = false;
        private bool locomotionEnabled = false;

        private void Awake()
        {
            instance = this;
            LogState("XRBOOT", $"QuestXRRuntimeManager Awake on {gameObject.name}. Platform: {Application.platform}, DeviceModel: {SystemInfo.deviceModel}, Scene: {SceneManager.GetActiveScene().name}");

            // Immediately enforce appropriate rig height on Awake (0.0m for Main Lab, 1.45m for Menu)
            EnforceRequiredRigHeight();
        }

        private void OnDestroy()
        {
            if (xrOrigin != null)
            {
                var tele = xrOrigin.GetComponentInChildren<TeleportationProvider>(true);
                if (tele != null)
                {
                    tele.locomotionEnded -= OnTeleportLocomotionEnded;
                }
            }
            if (instance == this)
            {
                instance = null;
            }
        }

        private void Start()
        {
            InitializeForActiveScene();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            LogState("XRSCENE", $"Scene loaded: {scene.name}. Re-verifying XR Origin and tracking alignment.");
            InitializeForActiveScene();
        }

        public void InitializeForActiveScene()
        {
            FindSceneReferences();
            ConfigurePoseDrivers();
            EnforceRequiredRigHeight();
            StartCoroutine(RoutineInitializeXRSubsystems());
        }

        private void FindSceneReferences()
        {
            xrOrigin = UnityEngine.Object.FindFirstObjectByType<XROrigin>();
            if (xrOrigin != null)
            {
                mainCamera = xrOrigin.Camera;
                if (mainCamera == null)
                {
                    mainCamera = Camera.main;
                }

                if (mainCamera != null)
                {
                    cameraPoseDriver = mainCamera.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
                }

                var leftCtrl = xrOrigin.transform.Find("Camera Offset/Left Controller");
                if (leftCtrl != null)
                {
                    leftControllerTransform = leftCtrl;
                    leftControllerPoseDriver = leftCtrl.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
                    leftControllerVisual = leftCtrl.Find("Left Controller Visual");
                    if (leftControllerVisual != null && !leftControllerTracked)
                    {
                        leftControllerVisual.gameObject.SetActive(false);
                    }
                }

                var rightCtrl = xrOrigin.transform.Find("Camera Offset/Right Controller");
                if (rightCtrl != null)
                {
                    rightControllerTransform = rightCtrl;
                    rightControllerPoseDriver = rightCtrl.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
                    rightControllerVisual = rightCtrl.Find("Right Controller Visual");
                    if (rightControllerVisual != null && !rightControllerTracked)
                    {
                        rightControllerVisual.gameObject.SetActive(false);
                    }
                }

                // Initialize Hand Visual Mesh states: hide initial unposed static hand meshes until tracking is acquired
                var leftHandMesh = xrOrigin.transform.Find("Camera Offset/Left Hand/LeftHandQuestVisual/LeftHand");
                if (leftHandMesh != null)
                {
                    var smr = leftHandMesh.GetComponent<SkinnedMeshRenderer>();
                    if (smr != null && !leftHandTracked) smr.enabled = false;
                }
                var rightHandMesh = xrOrigin.transform.Find("Camera Offset/Right Hand/RightHandQuestVisual/RightHand");
                if (rightHandMesh != null)
                {
                    var smr = rightHandMesh.GetComponent<SkinnedMeshRenderer>();
                    if (smr != null && !rightHandTracked) smr.enabled = false;
                }
            }
            else
            {
                mainCamera = Camera.main;
                if (mainCamera != null)
                {
                    cameraPoseDriver = mainCamera.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
                }
            }

            LogState("XRBOOT", $"References found: XROrigin={(xrOrigin != null)}, Camera={(mainCamera != null)}, TPD={(cameraPoseDriver != null)}");
        }

        private void ConfigurePoseDrivers()
        {
            // Configure Main Camera TrackedPoseDriver: Ensure ignoreTrackingState = true so rotation is never discarded
            if (cameraPoseDriver != null)
            {
                cameraPoseDriver.trackingType = UnityEngine.InputSystem.XR.TrackedPoseDriver.TrackingType.RotationAndPosition;
                cameraPoseDriver.updateType = UnityEngine.InputSystem.XR.TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
                cameraPoseDriver.ignoreTrackingState = true;
                cameraPoseDriver.enabled = true;
                LogState("XRHMD", "Main Camera TrackedPoseDriver configured: RotationAndPosition, UpdateAndBeforeRender, ignoreTrackingState=true");
            }

            // Configure Controller Pose Drivers: Ensure ignoreTrackingState = true
            if (leftControllerPoseDriver != null)
            {
                leftControllerPoseDriver.ignoreTrackingState = true;
                leftControllerPoseDriver.enabled = true;
            }
            if (rightControllerPoseDriver != null)
            {
                rightControllerPoseDriver.ignoreTrackingState = true;
                rightControllerPoseDriver.enabled = true;
            }
        }

        private IEnumerator RoutineInitializeXRSubsystems()
        {
            float elapsed = 0f;
            LogState("XRBOOT", "Beginning XR Subsystems discovery and initialization routine...");

            // Poll until XR subsystems are registered or timeout
            while (elapsed < subsystemTimeout)
            {
                // 1. Check Display Subsystem
                var displaySubsystems = new List<XRDisplaySubsystem>();
                SubsystemManager.GetSubsystems(displaySubsystems);
                if (displaySubsystems.Count > 0)
                {
                    displaySubsystem = displaySubsystems[0];
                    isDisplaySubsystemRunning = displaySubsystem.running;
                }

                // 2. Check Input Subsystem
                var inputSubsystems = new List<XRInputSubsystem>();
                SubsystemManager.GetSubsystems(inputSubsystems);
                if (inputSubsystems.Count > 0)
                {
                    inputSubsystem = inputSubsystems[0];
                    isInputSubsystemRunning = inputSubsystem.running;
                    break;
                }

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            isXrInitialized = (inputSubsystem != null && displaySubsystem != null);
            LogState("XRBOOT", $"Subsystems discovery completed in {elapsed:F2}s. XR Initialized: {isXrInitialized}, " +
                              $"DisplayRunning: {isDisplaySubsystemRunning}, InputRunning: {isInputSubsystemRunning}");

            // Execute Tracking Origin Calibration
            ApplyTrackingOriginCalibration();

            // Verify Locomotion System readiness
            VerifyLocomotion();
        }

        /// <summary>
        /// Calibrates tracking origin and enforces the appropriate base World Y position on XR Origin.
        /// For Floor tracking in Main Lab: XR Origin sits on the laboratory floor (World Y = 0.0m),
        /// CameraFloorOffsetObject is strictly at Vector3.zero and CameraYOffset is 0 so physical HMD tracking
        /// provides the user's natural standing eye height.
        /// For Device tracking fallback: CameraYOffset provides standard standing eye height (1.60m)
        /// while keeping the XR Origin base grounded at the floor.
        /// In the Menu scene: preserves the floating lobby elevation (1.45m).
        /// </summary>
        public void ApplyTrackingOriginCalibration()
        {
            if (xrOrigin == null)
            {
                LogState("XRFLOOR", "ERROR: Cannot calibrate tracking origin — XROrigin is null!");
                return;
            }

            bool isMainLab = IsMainLabScene;
            float targetRigY = EffectiveTargetRigWorldY;

            if (inputSubsystem != null)
            {
                supportedTrackingModes = inputSubsystem.GetSupportedTrackingOriginModes();
                LogState("XRFLOOR", $"Supported Tracking Origin Modes reported by XRInputSubsystem: {supportedTrackingModes}");

                bool supportsFloor = (supportedTrackingModes & TrackingOriginModeFlags.Floor) != 0;
                floorRequestSucceeded = false;

                if (supportsFloor)
                {
                    LogState("XRFLOOR", "Floor tracking supported. Requesting TrackingOriginModeFlags.Floor...");
                    floorRequestSucceeded = inputSubsystem.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
                    currentTrackingMode = inputSubsystem.GetTrackingOriginMode();
                    LogState("XRFLOOR", $"TrySetTrackingOriginMode(Floor) result={floorRequestSucceeded}, ActiveMode={currentTrackingMode}");
                }
                else
                {
                    LogState("XRFLOOR", "Floor tracking NOT supported by XRInputSubsystem. Proceeding to Device mode.");
                    inputSubsystem.TrySetTrackingOriginMode(TrackingOriginModeFlags.Device);
                    currentTrackingMode = inputSubsystem.GetTrackingOriginMode();
                }

                bool isFloorActive = (currentTrackingMode & TrackingOriginModeFlags.Floor) != 0 || floorRequestSucceeded;

                if (isFloorActive)
                {
                    // Floor tracking active: physical HMD tracking provides the user's standing eye height above floor
                    xrOrigin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
                    xrOrigin.CameraYOffset = 0f;

                    if (xrOrigin.CameraFloorOffsetObject != null)
                    {
                        xrOrigin.CameraFloorOffsetObject.transform.localPosition = Vector3.zero;
                    }

                    LogState("XRFLOOR", $"Floor tracking active. CameraFloorOffset=(0,0,0), CameraYOffset=0. Base World Y locked at {targetRigY:F2}m.");
                }
                else
                {
                    // Device tracking fallback: provide natural standing eye height (1.60m in Main Lab) without floor tracking
                    xrOrigin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
                    float deviceOffset = isMainLab ? DefaultDeviceStandingEyeHeight : 0f;
                    xrOrigin.CameraYOffset = deviceOffset;

                    if (xrOrigin.CameraFloorOffsetObject != null)
                    {
                        xrOrigin.CameraFloorOffsetObject.transform.localPosition = new Vector3(0f, deviceOffset, 0f);
                    }

                    LogState("XRFLOOR", $"Device tracking fallback active. CameraFloorOffset=(0,{deviceOffset:F2},0), CameraYOffset={deviceOffset:F2}m. Base World Y locked at {targetRigY:F2}m.");
                }

                // Enforce appropriate base World Y position
                EnforceRequiredRigHeight();
            }
            else
            {
                // Non-XR simulation or PCVR Editor fallback
                LogState("XRFLOOR", "XRInputSubsystem unavailable. Applying safe Floor default with zero camera offset.");
                xrOrigin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
                xrOrigin.CameraYOffset = 0f;
                if (xrOrigin.CameraFloorOffsetObject != null)
                {
                    xrOrigin.CameraFloorOffsetObject.transform.localPosition = Vector3.zero;
                }
                EnforceRequiredRigHeight();
            }
        }

        /// <summary>
        /// Explicitly preserves the appropriate base World Y position (0.0m for Main Lab floor, 1.45m for Menu)
        /// without modifying X or Z coordinates.
        /// </summary>
        public void EnforceRequiredRigHeight()
        {
            if (xrOrigin == null)
            {
                xrOrigin = GetComponent<XROrigin>() ?? UnityEngine.Object.FindFirstObjectByType<XROrigin>();
            }

            if (xrOrigin != null)
            {
                float targetY = EffectiveTargetRigWorldY;
                var curPos = xrOrigin.transform.position;
                if (Mathf.Abs(curPos.y - targetY) > 0.001f)
                {
                    curPos.y = targetY;
                    xrOrigin.transform.position = curPos;
                    LogState("XRFLOOR", $"Enforced XR Origin World Y = {targetY:F2}m (Position: {curPos}) in scene '{SceneManager.GetActiveScene().name}'.");
                }
            }
        }

        private void Update()
        {
            UpdateTrackingStates();
            UpdateVisualVisibility();
        }

        /// <summary>
        /// Reads live device status from InputDevices for center eye and controllers.
        /// </summary>
        private void UpdateTrackingStates()
        {
            // 1. Center Eye / HMD
            var hmd = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
            hmdDetected = hmd.isValid;
            if (hmd.isValid)
            {
                hmd.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out hmdIsTracked);
                hmdHasPosition = hmd.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out lastHmdPosition);
                hmdHasRotation = hmd.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out lastHmdRotation);
            }
            else
            {
                hmdIsTracked = false;
                hmdHasPosition = false;
                hmdHasRotation = false;
            }

            // 2. Left Controller
            var leftCtrl = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            if (leftCtrl.isValid)
            {
                leftCtrl.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out leftControllerTracked);
            }
            else
            {
                leftControllerTracked = false;
            }

            // 3. Right Controller
            var rightCtrl = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            if (rightCtrl.isValid)
            {
                rightCtrl.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out rightControllerTracked);
            }
            else
            {
                rightControllerTracked = false;
            }

            // 4. Hand Tracking
#if XR_HANDS_1_1_OR_NEWER
            var handSubsystemList = new List<XRHandSubsystem>();
            SubsystemManager.GetSubsystems(handSubsystemList);
            if (handSubsystemList.Count > 0 && handSubsystemList[0].running)
            {
                leftHandTracked = handSubsystemList[0].leftHand.isTracked;
                rightHandTracked = handSubsystemList[0].rightHand.isTracked;
            }
            else
            {
                leftHandTracked = false;
                rightHandTracked = false;
            }
#else
            leftHandTracked = false;
            rightHandTracked = false;
#endif

            // Locomotion check
            if (xrOrigin != null)
            {
                var move = xrOrigin.GetComponentInChildren<DynamicMoveProvider>(true);
                locomotionEnabled = (move != null && move.enabled && move.gameObject.activeInHierarchy);
            }
        }

        /// <summary>
        /// Controls controller visual representations so they are never displayed frozen
        /// at the XR Origin root when controller tracking is unavailable.
        /// </summary>
        private void UpdateVisualVisibility()
        {
            if (leftControllerVisual != null)
            {
                bool showLeft = leftControllerTracked;
                if (leftControllerVisual.gameObject.activeSelf != showLeft)
                    leftControllerVisual.gameObject.SetActive(showLeft);
            }
            if (rightControllerVisual != null)
            {
                bool showRight = rightControllerTracked;
                if (rightControllerVisual.gameObject.activeSelf != showRight)
                    rightControllerVisual.gameObject.SetActive(showRight);
            }
        }

        private void VerifyLocomotion()
        {
            if (xrOrigin == null) return;

            var locomotionRoot = xrOrigin.transform.Find("Locomotion");
            if (locomotionRoot != null)
            {
                // In ElectroLab_Main, ensure Locomotion root is active if player is standing
                string sceneName = SceneManager.GetActiveScene().name;
                if (sceneName == "ElectroLab_Main")
                {
                    if (XRLabChair.CurrentlySeatedChair == null)
                    {
                        locomotionRoot.gameObject.SetActive(true);
                        var move = locomotionRoot.GetComponentInChildren<DynamicMoveProvider>(true);
                        if (move != null)
                        {
                            move.useGravity = false; // Prevent downward gravitational drift below floor
                            move.enabled = true;
                        }
                        var turn = locomotionRoot.GetComponentInChildren<SnapTurnProvider>(true);
                        if (turn != null) turn.enabled = true;
                        var tele = locomotionRoot.GetComponentInChildren<TeleportationProvider>(true);
                        if (tele != null)
                        {
                            tele.locomotionEnded -= OnTeleportLocomotionEnded;
                            tele.locomotionEnded += OnTeleportLocomotionEnded;
                            tele.enabled = true;
                        }
                        var grav = locomotionRoot.GetComponentInChildren<GravityProvider>(true);
                        if (grav != null)
                        {
                            grav.useGravity = false; // Floor tracking aligns physical room floor to virtual floor Y=0; disable gravity provider to prevent origin drift
                        }
                        locomotionEnabled = true;
                        LogState("XRLOCOMOTION", "Locomotion providers validated (Floor-aligned at 0.0m).");
                    }
                }
                else
                {
                    // Menu scene locomotion
                    var tele = locomotionRoot.GetComponentInChildren<TeleportationProvider>(true);
                    if (tele != null)
                    {
                        tele.locomotionEnded -= OnTeleportLocomotionEnded;
                        tele.locomotionEnded += OnTeleportLocomotionEnded;
                    }
                    var grav = locomotionRoot.GetComponentInChildren<GravityProvider>(true);
                    if (grav != null)
                    {
                        grav.useGravity = false;
                    }
                    var move = locomotionRoot.GetComponentInChildren<DynamicMoveProvider>(true);
                    if (move != null)
                    {
                        move.useGravity = false;
                    }
                }
            }
        }

        /// <summary>
        /// Callback fired whenever a teleport completes, ensuring the rig retains the calibrated floor/lobby height.
        /// </summary>
        private void OnTeleportLocomotionEnded(LocomotionProvider provider)
        {
            if (xrOrigin != null)
            {
                float targetY = EffectiveTargetRigWorldY;
                var pos = xrOrigin.transform.position;
                if (Mathf.Abs(pos.y - targetY) > 0.001f)
                {
                    pos.y = targetY;
                    xrOrigin.transform.position = pos;
                    LogState("XRLOCOMOTION", $"Teleportation completed: Re-anchored XR Origin World Y to {targetY:F2}m.");
                }
            }
        }

        private void LogState(string tag, string message)
        {
            Debug.Log($"[{tag}] {message}");
        }
    }
}
