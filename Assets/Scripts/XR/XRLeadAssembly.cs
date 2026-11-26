using System;
using UnityEngine;

namespace ElectroLab.XR
{
    /// <summary>
    /// Complete physical laboratory lead assembly consisting of two connector ends
    /// and a dynamically rendered flexible cable connecting them.
    /// </summary>
    public class XRLeadAssembly : MonoBehaviour
    {
        [Header("Connectors")]
        [SerializeField] private XRLeadConnector connectorA;
        [SerializeField] private XRLeadConnector connectorB;

        [Header("Cable Rendering")]
        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField] private Color leadColor = Color.red;
        [SerializeField] private float cableWidth = 0.012f;
        [SerializeField] private int segmentCount = 16;
        [SerializeField] private float cableSlack = 0.08f;

        [Header("Identity")]
        [SerializeField] private string leadName = "Lead";

        public XRLeadConnector ConnectorA => connectorA;
        public XRLeadConnector ConnectorB => connectorB;
        public Color LeadColor => leadColor;
        public string LeadName => leadName;

        public bool IsFullyConnected => connectorA != null && connectorA.IsPlugged && connectorB != null && connectorB.IsPlugged;

        private void Awake()
        {
            if (lineRenderer == null)
            {
                lineRenderer = GetComponent<LineRenderer>();
                if (lineRenderer == null)
                    lineRenderer = gameObject.AddComponent<LineRenderer>();
            }

            ConfigureLineRenderer();
        }

        private void Start()
        {
            UpdateCableGeometry();
        }

        private void LateUpdate()
        {
            UpdateCableGeometry();
        }

        private void ConfigureLineRenderer()
        {
            if (lineRenderer == null) return;

            lineRenderer.useWorldSpace = true;
            lineRenderer.positionCount = segmentCount;
            lineRenderer.startWidth = cableWidth;
            lineRenderer.endWidth = cableWidth;

            // Load URP Lit or Default-Line material
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            if (mat != null)
            {
                mat.color = leadColor;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", leadColor);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.4f);
                lineRenderer.material = mat;
            }
        }

        public void UpdateCableGeometry()
        {
            if (lineRenderer == null || connectorA == null || connectorB == null) return;

            Vector3 p0 = connectorA.transform.position;
            Vector3 p2 = connectorB.transform.position;

            float dist = Vector3.Distance(p0, p2);
            // Sag calculation: deeper sag when connectors are close together
            float sagAmount = Mathf.Clamp(cableSlack * (1.2f - Mathf.Clamp01(dist / 1.5f)), 0.02f, 0.25f);

            // Midpoint with gravity droop
            Vector3 p1 = 0.5f * (p0 + p2) + Vector3.down * sagAmount;

            // If both connectors are on or above workbench (tabletop ~0.88m), keep cable above tabletop
            float minY = Mathf.Min(p0.y, p2.y);
            if (minY >= 0.85f)
            {
                p1.y = Mathf.Max(p1.y, 0.885f);
            }

            // Quadratic Bezier interpolation
            for (int i = 0; i < segmentCount; i++)
            {
                float t = i / (float)(segmentCount - 1);
                float oneMinusT = 1.0f - t;
                Vector3 pt = (oneMinusT * oneMinusT * p0) + (2.0f * oneMinusT * t * p1) + (t * t * p2);
                lineRenderer.SetPosition(i, pt);
            }
        }

        /// <summary>
        /// Checks if this lead connects the two specified terminals (in either direction).
        /// </summary>
        public bool IsConnecting(TerminalID id1, TerminalID id2)
        {
            if (connectorA == null || connectorB == null) return false;
            if (!connectorA.IsPlugged || !connectorB.IsPlugged) return false;

            TerminalID a = connectorA.ConnectedTerminalId;
            TerminalID b = connectorB.ConnectedTerminalId;

            return (a == id1 && b == id2) || (a == id2 && b == id1);
        }

        /// <summary>
        /// Plugs this lead into two specific sockets.
        /// </summary>
        public void Plug(XRTerminalSocket socketA, XRTerminalSocket socketB)
        {
            if (connectorA != null && socketA != null)
                socketA.PlugConnector(connectorA);

            if (connectorB != null && socketB != null)
                socketB.PlugConnector(connectorB);

            UpdateCableGeometry();
        }

        /// <summary>
        /// Unplugs both connectors and resets to resting positions.
        /// </summary>
        public void UnplugAll()
        {
            if (connectorA != null) connectorA.ResetToRestingPosition();
            if (connectorB != null) connectorB.ResetToRestingPosition();
            UpdateCableGeometry();
        }

        public void SetReferences(XRLeadConnector endA, XRLeadConnector endB, Color col, string name)
        {
            connectorA = endA;
            connectorB = endB;
            leadColor = col;
            leadName = name;
            ConfigureLineRenderer();
        }
    }
}
