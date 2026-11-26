using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ElectroLab.XR
{
    /// <summary>
    /// Physical connector plug at the end of a laboratory circuit lead.
    /// Supports XR grab, move, terminal socket snapping, and visual feedback.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    [RequireComponent(typeof(Rigidbody))]
    public class XRLeadConnector : MonoBehaviour
    {
        [Header("Lead Assembly Reference")]
        [SerializeField] private XRLeadAssembly parentAssembly;
        [SerializeField] private string connectorLabel = "Connector";

        [Header("Visual Feedback")]
        [SerializeField] private MeshRenderer bodyRenderer;
        [SerializeField] private Color normalColor = Color.red;
        [SerializeField] private Color hoverColor = new Color(1.0f, 0.4f, 0.4f, 1.0f);
        [SerializeField] private Color selectColor = new Color(1.0f, 0.8f, 0.2f, 1.0f);

        private XRGrabInteractable grabInteractable;
        private Rigidbody rb;
        private Material dynamicMat;

        private XRTerminalSocket seatedSocket = null;
        private XRTerminalSocket currentTargetSocket = null;
        private bool isGrabbed = false;
        private Vector3 restingPosition;
        private Quaternion restingRotation;

        public XRLeadAssembly ParentAssembly => parentAssembly;
        public XRTerminalSocket SeatedSocket => seatedSocket;
        public XRTerminalSocket CurrentTargetSocket => currentTargetSocket;
        public bool IsPlugged => seatedSocket != null;
        public bool IsGrabbed => isGrabbed;
        public TerminalID ConnectedTerminalId => seatedSocket != null ? seatedSocket.TerminalId : TerminalID.None;

        public event Action<XRLeadConnector> OnGrabbed;
        public event Action<XRLeadConnector> OnReleased;

        private void Awake()
        {
            grabInteractable = GetComponent<XRGrabInteractable>();
            rb = GetComponent<Rigidbody>();
            restingPosition = transform.position;
            restingRotation = transform.rotation;

            if (grabInteractable != null)
            {
                // Disable throw on detach so XRIT never attempts to throw kinematic rigidbodies
                grabInteractable.throwOnDetach = false;
            }

            if (rb != null)
            {
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
                // Initially kinematic while resting in storage slot
                rb.isKinematic = true;
            }

            if (bodyRenderer == null)
                bodyRenderer = GetComponentInChildren<MeshRenderer>();

            if (bodyRenderer != null)
            {
                dynamicMat = new Material(bodyRenderer.sharedMaterial);
                bodyRenderer.material = dynamicMat;
                SetColor(normalColor);
            }
        }

        private void OnEnable()
        {
            if (grabInteractable != null)
            {
                grabInteractable.selectEntered.AddListener(OnSelectEntered);
                grabInteractable.selectExited.AddListener(OnSelectExited);
                grabInteractable.hoverEntered.AddListener(OnHoverEntered);
                grabInteractable.hoverExited.AddListener(OnHoverExited);
            }
        }

        private void OnDisable()
        {
            if (grabInteractable != null)
            {
                grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
                grabInteractable.selectExited.RemoveListener(OnSelectExited);
                grabInteractable.hoverEntered.RemoveListener(OnHoverEntered);
                grabInteractable.hoverExited.RemoveListener(OnHoverExited);
            }
        }

        private void Update()
        {
            // Safety: if connector drops below safe workbench level and is not currently held,
            // return it cleanly to its designated storage slot in the cable tray.
            // Workbench surface is at ~0.88m; below 0.70m indicates it has fallen off the bench.
            if (!isGrabbed && seatedSocket == null && transform.position.y < 0.70f)
            {
                ResetToRestingPosition();
            }
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            isGrabbed = true;

            // If plugged into a terminal, unplug from socket
            if (seatedSocket != null)
            {
                seatedSocket.UnplugConnector();
            }

            if (rb != null)
            {
                rb.isKinematic = false;
            }

            SetColor(selectColor);
            OnGrabbed?.Invoke(this);
        }

        private void OnSelectExited(SelectExitEventArgs args)
        {
            isGrabbed = false;

            // If hovering over a valid free socket, snap into position
            if (currentTargetSocket != null && !currentTargetSocket.IsOccupied)
            {
                currentTargetSocket.PlugConnector(this);
            }
            else
            {
                SetColor(normalColor);
            }

            OnReleased?.Invoke(this);
        }

        private void OnHoverEntered(HoverEnterEventArgs args)
        {
            if (!isGrabbed && seatedSocket == null)
            {
                SetColor(hoverColor);
            }
        }

        private void OnHoverExited(HoverExitEventArgs args)
        {
            if (!isGrabbed && seatedSocket == null)
            {
                SetColor(normalColor);
            }
        }

        public void NotifyTargetSocketHover(XRTerminalSocket socket)
        {
            currentTargetSocket = socket;
        }

        public void AttachToSocket(XRTerminalSocket socket)
        {
            seatedSocket = socket;
            if (rb != null)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
            }

            transform.position = socket.SnapTransform.position;
            transform.rotation = socket.SnapTransform.rotation;
            SetColor(normalColor);
            parentAssembly?.UpdateCableGeometry();
        }

        public void DetachFromSocket()
        {
            seatedSocket = null;
            if (rb != null)
            {
                rb.isKinematic = false;
            }
            SetColor(normalColor);
            parentAssembly?.UpdateCableGeometry();
        }

        public void ResetToRestingPosition()
        {
            if (seatedSocket != null)
            {
                seatedSocket.UnplugConnector();
            }

            if (rb != null)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
            }

            transform.position = restingPosition;
            transform.rotation = restingRotation;
            SetColor(normalColor);
            parentAssembly?.UpdateCableGeometry();
        }

        public void SetAssemblyReference(XRLeadAssembly assembly, Color col, string label)
        {
            parentAssembly = assembly;
            normalColor = col;
            connectorLabel = label;
            SetColor(normalColor);
        }

        public void SetRestingPose(Vector3 pos, Quaternion rot)
        {
            restingPosition = pos;
            restingRotation = rot;
        }

        private void SetColor(Color col)
        {
            if (dynamicMat != null)
            {
                if (dynamicMat.HasProperty("_BaseColor"))
                    dynamicMat.SetColor("_BaseColor", col);
                else if (dynamicMat.HasProperty("_Color"))
                    dynamicMat.SetColor("_Color", col);
            }
        }
    }
}
