using System;
using UnityEngine;

namespace ElectroLab.XR
{
    public enum TerminalID
    {
        None,
        PowerSupply_Pos,
        PowerSupply_Neg,
        Board_Vin_Pos,
        Board_Vin_Neg,
        Board_I_In,
        Board_I_Out,
        Board_TP_Anode,
        Board_TP_Cathode,
        Ammeter_Pos,
        Ammeter_Neg,
        Voltmeter_Pos,
        Voltmeter_Neg,
        RLC_Gen_Pos,
        RLC_Gen_Neg,
        RLC_Board_In_Pos,
        RLC_Board_Return,
        RLC_Meter_Pos,
        RLC_Meter_Neg,
        RLC_Board_TP_In_Pos,
        RLC_Board_TP_In_Neg,
        RLC_Scope_CH1_Pos,
        RLC_Scope_CH1_Neg,
        RLC_Board_TP_Cap_Pos,
        RLC_Board_TP_Cap_Neg,
        RLC_Scope_CH2_Pos,
        RLC_Scope_CH2_Neg
    }

    public enum TerminalPolarity
    {
        Positive,
        Negative,
        Neutral
    }

    /// <summary>
    /// Physical terminal socket on laboratory instruments or circuit boards.
    /// Detects approaching lead connectors, provides visual snapping feedback,
    /// and tracks physical electrical contact.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class XRTerminalSocket : MonoBehaviour
    {
        [Header("Terminal Identity")]
        [SerializeField] private TerminalID terminalId = TerminalID.None;
        [SerializeField] private TerminalPolarity polarity = TerminalPolarity.Positive;
        [SerializeField] private string terminalLabel = "Terminal";

        [Header("Snapping Configuration")]
        [SerializeField] private Transform snapTransform;
        [SerializeField] private float snapRadius = 0.08f;

        [Header("Visual Feedback")]
        [SerializeField] private MeshRenderer socketIndicatorRenderer;
        [SerializeField] private Color normalColor = Color.gray;
        [SerializeField] private Color hoverColor = new Color(0.0f, 0.9f, 1.0f, 1.0f);
        [SerializeField] private Color connectedColor = new Color(0.0f, 1.0f, 0.4f, 1.0f);

        private XRLeadConnector currentConnector = null;
        private Material dynamicMat;

        public TerminalID TerminalId => terminalId;
        public TerminalPolarity Polarity => polarity;
        public string TerminalLabel => terminalLabel;
        public bool IsOccupied => currentConnector != null;
        public XRLeadConnector CurrentConnector => currentConnector;
        public Transform SnapTransform => snapTransform != null ? snapTransform : transform;

        public event Action<XRTerminalSocket, XRLeadConnector> OnPlugged;
        public event Action<XRTerminalSocket, XRLeadConnector> OnUnplugged;

        private void Awake()
        {
            var col = GetComponent<SphereCollider>();
            if (col != null)
            {
                col.isTrigger = true;
                col.radius = snapRadius;
            }

            if (snapTransform == null)
            {
                snapTransform = transform;
            }

            if (socketIndicatorRenderer != null)
            {
                dynamicMat = new Material(socketIndicatorRenderer.sharedMaterial);
                socketIndicatorRenderer.material = dynamicMat;
                SetColor(normalColor);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsOccupied) return;

            var connector = other.GetComponentInParent<XRLeadConnector>();
            if (connector != null && connector.IsGrabbed)
            {
                connector.NotifyTargetSocketHover(this);
                SetColor(hoverColor);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            var connector = other.GetComponentInParent<XRLeadConnector>();
            if (connector != null)
            {
                if (connector.CurrentTargetSocket == this)
                {
                    connector.NotifyTargetSocketHover(null);
                }

                if (!IsOccupied)
                {
                    SetColor(normalColor);
                }
            }
        }

        /// <summary>
        /// Plugs a connector into this terminal socket.
        /// </summary>
        public bool PlugConnector(XRLeadConnector connector)
        {
            if (connector == null) return false;

            // If already occupied, reject or unplug previous
            if (currentConnector != null && currentConnector != connector)
            {
                UnplugConnector();
            }

            currentConnector = connector;
            connector.AttachToSocket(this);

            SetColor(connectedColor);
            OnPlugged?.Invoke(this, connector);
            return true;
        }

        /// <summary>
        /// Unplugs the currently seated connector.
        /// </summary>
        public void UnplugConnector()
        {
            if (currentConnector != null)
            {
                var old = currentConnector;
                currentConnector = null;
                old.DetachFromSocket();

                SetColor(normalColor);
                OnUnplugged?.Invoke(this, old);
            }
        }

        private void SetColor(Color col)
        {
            if (dynamicMat != null)
            {
                if (dynamicMat.HasProperty("_BaseColor"))
                    dynamicMat.SetColor("_BaseColor", col);
                else if (dynamicMat.HasProperty("_Color"))
                    dynamicMat.SetColor("_Color", col);
                
                if (dynamicMat.HasProperty("_EmissionColor"))
                {
                    dynamicMat.EnableKeyword("_EMISSION");
                    dynamicMat.SetColor("_EmissionColor", col * 0.8f);
                }
            }
        }

        public void SetIdentity(TerminalID id, TerminalPolarity pol, string label)
        {
            terminalId = id;
            polarity = pol;
            terminalLabel = label;
        }
    }
}
