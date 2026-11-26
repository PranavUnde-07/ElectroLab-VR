using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Unity.XR.CoreUtils;

namespace ElectroLab.XR
{
    public enum WorkstationChairType
    {
        AutoDetect,
        DiodeStation,
        RLCStation
    }

    /// <summary>
    /// Manages VR sit/stand interactions for laboratory workstation chairs in ElectroLab.
    /// Handles XR Origin calibration, floating world-space prompts, raycast button selection,
    /// and locomotion/character controller state transitions.
    /// </summary>
    public class XRLabChair : MonoBehaviour
    {
        [Header("Chair Identification")]
        [SerializeField] private string chairName = "Workstation Chair";
        [SerializeField] private WorkstationChairType stationType = WorkstationChairType.AutoDetect;

        public string ChairName => chairName;
        public WorkstationChairType StationType
        {
            get
            {
                if (stationType == WorkstationChairType.AutoDetect)
                {
                    if (chairName.IndexOf("Diode", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        (transform.parent != null && transform.parent.name.IndexOf("Diode", System.StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        return WorkstationChairType.DiodeStation;
                    }
                    if (chairName.IndexOf("RLC", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        chairName.IndexOf("R-L-C", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        (transform.parent != null && transform.parent.name.IndexOf("RLC", System.StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        return WorkstationChairType.RLCStation;
                    }
                }
                return stationType;
            }
            set => stationType = value;
        }

        public event System.Action<XRLabChair> OnPlayerSeated;
        public event System.Action<XRLabChair> OnPlayerStood;

        [Header("Seated Calibration")]
        [Tooltip("Transform representing the seat center (e.g., Stool Seat).")]
        [SerializeField] private Transform seatAnchor;
        [Tooltip("Eye height above the seat anchor surface (default 0.67m).")]
        [SerializeField] private float seatedEyeHeight = 0.67f;
        [Tooltip("Forward direction for the seated player (towards the table).")]
        [SerializeField] private Vector3 seatedForward = Vector3.forward;

        [Header("Standing Position")]
        [Tooltip("Safe world position beside the chair for standing up.")]
        [SerializeField] private Vector3 safeStandPosition;
        [Tooltip("Forward direction when standing up.")]
        [SerializeField] private Vector3 safeStandForward = Vector3.forward;

        [Header("Approach Detection")]
        [Tooltip("Distance from seat anchor at which the Sit prompt becomes visible.")]
        [SerializeField] private float approachDistance = 2.2f;

        [Header("UI Prompts")]
        [SerializeField] private GameObject sitPromptCanvas;
        [SerializeField] private Button sitButton;
        [SerializeField] private GameObject standPromptCanvas;
        [SerializeField] private Button standButton;

        // Static tracking so only one chair can be seated at a time
        public static XRLabChair CurrentlySeatedChair { get; private set; }

        private XROrigin xrOrigin;
        private CharacterController characterController;
        private Transform locomotionRoot;
        private Vector3 defaultCameraFloorOffset = Vector3.zero;
        private bool hasCachedDefaultCameraOffset = false;
        private bool isSeated = false;

        public bool IsSeated => isSeated;

        private void Awake()
        {
            if (seatAnchor == null)
            {
                var seat = transform.Find("Seat");
                seatAnchor = seat != null ? seat : transform;
            }

            if (sitButton != null)
                sitButton.onClick.AddListener(Sit);

            if (sitPromptCanvas != null)
            {
                var sitInteractable = sitPromptCanvas.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>(true);
                if (sitInteractable != null)
                    sitInteractable.selectEntered.AddListener(args => Sit());
            }

            if (standButton != null)
                standButton.onClick.AddListener(Stand);

            if (standPromptCanvas != null)
            {
                var standInteractable = standPromptCanvas.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>(true);
                if (standInteractable != null)
                    standInteractable.selectEntered.AddListener(args => Stand());
            }
        }

        private void Start()
        {
            FindXROrigin();

            // Initial UI state
            if (standPromptCanvas != null)
                standPromptCanvas.SetActive(false);

            if (sitPromptCanvas != null)
                sitPromptCanvas.SetActive(false);
        }

        private void FindXROrigin()
        {
            if (xrOrigin == null)
            {
                xrOrigin = Object.FindFirstObjectByType<XROrigin>();
                if (xrOrigin != null)
                {
                    characterController = xrOrigin.GetComponent<CharacterController>();
                    locomotionRoot = xrOrigin.transform.Find("Locomotion");

                    if (!hasCachedDefaultCameraOffset && xrOrigin.CameraFloorOffsetObject != null)
                    {
                        defaultCameraFloorOffset = xrOrigin.CameraFloorOffsetObject.transform.localPosition;
                        hasCachedDefaultCameraOffset = true;
                    }
                }
            }
        }

        private void Update()
        {
            FindXROrigin();

            // Desktop testing shortcut: C key toggles sit/stand if near chair or seated
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.cKey.wasPressedThisFrame)
            {
                if (isSeated)
                {
                    Stand();
                }
                else if (IsPlayerNear())
                {
                    Sit();
                }
            }

            // Safety guard while seated: strictly lock Origin Y to floor (0f)
            if (isSeated && xrOrigin != null)
            {
                if (xrOrigin.transform.position.y != 0f)
                {
                    var p = xrOrigin.transform.position;
                    p.y = 0f;
                    xrOrigin.transform.position = p;
                }
            }

            // Manage Sit Prompt visibility when not seated
            if (!isSeated)
            {
                bool shouldShowSit = (CurrentlySeatedChair == null) && IsPlayerNear();
                if (sitPromptCanvas != null && sitPromptCanvas.activeSelf != shouldShowSit)
                {
                    sitPromptCanvas.SetActive(shouldShowSit);
                }
            }
            else
            {
                // When seated, ensure stand prompt remains visible
                if (standPromptCanvas != null && !standPromptCanvas.activeSelf)
                {
                    standPromptCanvas.SetActive(true);
                }
            }
        }

        private bool IsPlayerNear()
        {
            if (xrOrigin == null || xrOrigin.Camera == null)
                return false;

            Vector3 chairPos = seatAnchor != null ? seatAnchor.position : transform.position;
            Vector3 camPos = xrOrigin.Camera.transform.position;

            float dx = camPos.x - chairPos.x;
            float dz = camPos.z - chairPos.z;
            float distXZ = Mathf.Sqrt(dx * dx + dz * dz);
            float distY = Mathf.Abs(camPos.y - chairPos.y);

            return distXZ <= approachDistance && distY <= 2.2f;
        }

        /// <summary>
        /// Transition player to the seated position at this workstation.
        /// </summary>
        public void Sit()
        {
            if (isSeated) return;
            FindXROrigin();
            if (xrOrigin == null) return;

            // If seated at another chair, stand up from it first
            if (CurrentlySeatedChair != null && CurrentlySeatedChair != this)
            {
                CurrentlySeatedChair.Stand();
            }

            isSeated = true;
            CurrentlySeatedChair = this;

            // 1. Safely pause Locomotion root and disable CharacterController so gravity and movement cannot run
            if (locomotionRoot != null)
            {
                locomotionRoot.gameObject.SetActive(false);
            }
            if (characterController != null)
            {
                characterController.enabled = false;
            }

            // 2. Align camera forward towards workstation table
            xrOrigin.MatchOriginUpCameraForward(Vector3.up, seatedForward.normalized);

            // 3. Calibrated Seated Positioning:
            // Adjust camera floor offset for comfortable eye height without moving Origin Y below floor
            Vector3 seatPos = seatAnchor != null ? seatAnchor.position : transform.position;
            float targetEyeY = seatPos.y + seatedEyeHeight;

            if (xrOrigin.CameraFloorOffsetObject != null && xrOrigin.Camera != null)
            {
                float headLocalY = xrOrigin.Camera.transform.localPosition.y;
                xrOrigin.CameraFloorOffsetObject.transform.localPosition = new Vector3(0f, targetEyeY - headLocalY, 0f);
            }

            // 4. Center player horizontally over seat cushion, locking XR Origin strictly to the lab floor (Y = 0)
            if (xrOrigin.Camera != null)
            {
                Vector3 headOffset = xrOrigin.Camera.transform.position - xrOrigin.transform.position;
                xrOrigin.transform.position = new Vector3(
                    seatPos.x - headOffset.x,
                    0f,
                    seatPos.z - headOffset.z
                );
            }

            // 5. Update UI Prompts
            if (sitPromptCanvas != null)
                sitPromptCanvas.SetActive(false);

            if (standPromptCanvas != null)
                standPromptCanvas.SetActive(true);

            Debug.Log($"[XRLabChair] Player seated at {chairName}. Origin: {xrOrigin.transform.position}, Cam: {xrOrigin.Camera.transform.position}");

            // Voice Guidance Notification
            OnPlayerSeated?.Invoke(this);
            if (VoiceAssistantManager.Instance != null)
            {
                VoiceAssistantManager.Instance.OnChairSeated(this);
            }
        }

        /// <summary>
        /// Restore player to safe standing position beside the chair.
        /// </summary>
        public void Stand()
        {
            if (!isSeated) return;
            FindXROrigin();
            if (xrOrigin == null) return;

            isSeated = false;
            if (CurrentlySeatedChair == this)
                CurrentlySeatedChair = null;

            // 1. Align camera forward
            xrOrigin.MatchOriginUpCameraForward(Vector3.up, safeStandForward.normalized);

            // 2. Restore default camera floor offset
            if (xrOrigin.CameraFloorOffsetObject != null)
            {
                xrOrigin.CameraFloorOffsetObject.transform.localPosition = defaultCameraFloorOffset;
            }

            // 3. Position player feet at safe standing spot on the laboratory floor (safeStandPosition.y = 0.0m)
            if (xrOrigin.Camera != null)
            {
                Vector3 headOffset = xrOrigin.Camera.transform.position - xrOrigin.transform.position;
                xrOrigin.transform.position = new Vector3(
                    safeStandPosition.x - headOffset.x,
                    safeStandPosition.y,
                    safeStandPosition.z - headOffset.z
                );
            }

            // 4. Re-enable CharacterController with standard upright center
            if (characterController != null)
            {
                characterController.center = new Vector3(0f, 0.76f, 0f);
                characterController.enabled = true;
            }

            // 5. Reactivate Locomotion root and ensure providers are active with reset gravity
            if (locomotionRoot != null)
            {
                locomotionRoot.gameObject.SetActive(true);

                var grav = xrOrigin.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity.GravityProvider>(true);
                if (grav != null)
                {
                    grav.useGravity = false;
                    grav.enabled = true;
                    var fiVel = grav.GetType().GetField("m_CurrentFallVelocity", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (fiVel != null) fiVel.SetValue(grav, Vector3.zero);
                }

                var move = xrOrigin.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets.DynamicMoveProvider>(true);
                if (move != null) move.enabled = true;

                var tele = xrOrigin.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationProvider>(true);
                if (tele != null) tele.enabled = true;
            }

            // 6. Update UI Prompts
            if (standPromptCanvas != null)
                standPromptCanvas.SetActive(false);

            if (sitPromptCanvas != null)
                sitPromptCanvas.SetActive(IsPlayerNear());

            Debug.Log($"[XRLabChair] Player stood up from {chairName} to {safeStandPosition}. Origin: {xrOrigin.transform.position}");

            // Voice Guidance Notification
            OnPlayerStood?.Invoke(this);
            if (VoiceAssistantManager.Instance != null)
            {
                VoiceAssistantManager.Instance.OnChairStood(this);
            }
        }

        private void OnDisable()
        {
            if (isSeated)
            {
                Stand();
            }
        }
    }
}
