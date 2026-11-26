using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElectroLab.XR
{
    public enum RLCCoreCircuitState
    {
        Valid,
        OpenCircuit,
        CheckConnections,
        PolarityError
    }

    [System.Serializable]
    public struct RLCProbeState
    {
        public bool isCh1Connected;
        public bool isCh2Connected;
        public string ch1Status;
        public string ch2Status;
    }

    /// <summary>
    /// Circuit connection and topology validator for the R-L-C Series Circuit practical.
    /// Explicitly tracks the 3 required series loop connections and the 2 oscilloscope probe pairs.
    /// Evaluates disconnection states, open circuits, and invalid terminal routing independently.
    /// </summary>
    [ExecuteAlways]
    public class XRRLCConnectionValidator : MonoBehaviour
    {
        [Header("Circuit Leads & Sockets")]
        [SerializeField] private List<XRLeadAssembly> leadAssemblies = new List<XRLeadAssembly>();
        [SerializeField] private List<XRTerminalSocket> terminalSockets = new List<XRTerminalSocket>();

        [Header("State")]
        [SerializeField] private RLCCoreCircuitState coreCircuitState = RLCCoreCircuitState.OpenCircuit;
        [SerializeField] private string coreStatusMessage = "OPEN CIRCUIT: Connect the series circuit loop.";
        [SerializeField] private RLCProbeState probeState;

        public RLCCoreCircuitState CoreCircuitState => coreCircuitState;
        public bool IsCoreLoopValid => coreCircuitState == RLCCoreCircuitState.Valid;
        public string CoreStatusMessage => coreStatusMessage;
        public RLCProbeState ProbeState => probeState;

        public event Action<RLCCoreCircuitState, RLCProbeState> OnValidationChanged;

        private void OnEnable()
        {
            SubscribeSockets();
            ValidateConnections();
        }

        private void OnDisable()
        {
            UnsubscribeSockets();
        }

        private void Start()
        {
            ValidateConnections();
        }

        public void RegisterSocket(XRTerminalSocket socket)
        {
            if (socket != null && !terminalSockets.Contains(socket))
            {
                terminalSockets.Add(socket);
                socket.OnPlugged += OnSocketActivity;
                socket.OnUnplugged += OnSocketActivity;
            }
        }

        public void RegisterLead(XRLeadAssembly lead)
        {
            if (lead != null && !leadAssemblies.Contains(lead))
            {
                leadAssemblies.Add(lead);
            }
        }

        private void SubscribeSockets()
        {
            foreach (var socket in terminalSockets)
            {
                if (socket != null)
                {
                    socket.OnPlugged -= OnSocketActivity;
                    socket.OnPlugged += OnSocketActivity;
                    socket.OnUnplugged -= OnSocketActivity;
                    socket.OnUnplugged += OnSocketActivity;
                }
            }
        }

        private void UnsubscribeSockets()
        {
            foreach (var socket in terminalSockets)
            {
                if (socket != null)
                {
                    socket.OnPlugged -= OnSocketActivity;
                    socket.OnUnplugged -= OnSocketActivity;
                }
            }
        }

        private void OnSocketActivity(XRTerminalSocket s, XRLeadConnector c)
        {
            ValidateConnections();
        }

        public void ValidateConnections()
        {
            // 1. Verify Core Series Loop:
            // Connection 1: Function Generator Pos -> Board In Pos
            bool hasLoop1 = IsPairConnected(TerminalID.RLC_Gen_Pos, TerminalID.RLC_Board_In_Pos);
            // Connection 2: Board Return -> AC Meter Pos
            bool hasLoop2 = IsPairConnected(TerminalID.RLC_Board_Return, TerminalID.RLC_Meter_Pos);
            // Connection 3: AC Meter Neg -> Function Generator Neg
            bool hasLoop3 = IsPairConnected(TerminalID.RLC_Meter_Neg, TerminalID.RLC_Gen_Neg);

            // Polarity checks / inverted loops
            bool invertedLoop2 = IsPairConnected(TerminalID.RLC_Board_Return, TerminalID.RLC_Meter_Neg);
            bool parallelBridge = IsPairConnected(TerminalID.RLC_Gen_Pos, TerminalID.RLC_Gen_Neg) ||
                                  IsPairConnected(TerminalID.RLC_Board_In_Pos, TerminalID.RLC_Board_Return);

            int coreCount = (hasLoop1 ? 1 : 0) + (hasLoop2 ? 1 : 0) + (hasLoop3 ? 1 : 0);

            if (parallelBridge)
            {
                coreCircuitState = RLCCoreCircuitState.CheckConnections;
                coreStatusMessage = "CHECK CONNECTIONS: Short circuit / parallel loop bridge detected.";
            }
            else if (invertedLoop2)
            {
                coreCircuitState = RLCCoreCircuitState.PolarityError;
                coreStatusMessage = "CHECK POLARITY: Inverted AC meter polarity detected.";
            }
            else if (hasLoop1 && hasLoop2 && hasLoop3)
            {
                coreCircuitState = RLCCoreCircuitState.Valid;
                coreStatusMessage = "CORE LOOP: 3/3 CONNECTED [READY]";
            }
            else
            {
                coreCircuitState = RLCCoreCircuitState.OpenCircuit;
                if (coreCount == 0)
                    coreStatusMessage = "GENERATOR OUTPUT OFF — CONNECT LEADS (CORE LOOP: 0/3 CONNECTED)";
                else
                    coreStatusMessage = string.Format("OPEN CIRCUIT: CORE LOOP {0}/3 CONNECTED (Check remaining loop leads)", coreCount);
            }

            // 2. Verify Oscilloscope Probes Independently:
            // Channel 1: Source Voltage across RLC input test points
            bool hasCh1Pos = IsPairConnected(TerminalID.RLC_Board_TP_In_Pos, TerminalID.RLC_Scope_CH1_Pos);
            bool hasCh1Neg = IsPairConnected(TerminalID.RLC_Board_TP_In_Neg, TerminalID.RLC_Scope_CH1_Neg);
            probeState.isCh1Connected = hasCh1Pos && hasCh1Neg;
            probeState.ch1Status = probeState.isCh1Connected ? "CH1: CONNECTED" : "CH1: DISCONNECTED";

            // Channel 2: Capacitor Voltage across C test points
            bool hasCh2Pos = IsPairConnected(TerminalID.RLC_Board_TP_Cap_Pos, TerminalID.RLC_Scope_CH2_Pos);
            bool hasCh2Neg = IsPairConnected(TerminalID.RLC_Board_TP_Cap_Neg, TerminalID.RLC_Scope_CH2_Neg);
            probeState.isCh2Connected = hasCh2Pos && hasCh2Neg;
            probeState.ch2Status = probeState.isCh2Connected ? "CH2: CONNECTED" : "CH2: DISCONNECTED";

            OnValidationChanged?.Invoke(coreCircuitState, probeState);
        }

        public bool IsPairConnected(TerminalID id1, TerminalID id2)
        {
            foreach (var lead in leadAssemblies)
            {
                if (lead != null && lead.IsConnecting(id1, id2))
                    return true;
            }
            return false;
        }

        public XRTerminalSocket FindSocket(TerminalID id)
        {
            foreach (var s in terminalSockets)
            {
                if (s != null && s.TerminalId == id) return s;
            }
            return null;
        }

        /// <summary>
        /// Convenience method for instructor / developer fast wiring.
        /// </summary>
        public void QuickWireAll()
        {
            if (leadAssemblies.Count < 7) return;

            // Lead 0: Gen Pos -> Board In Pos
            leadAssemblies[0]?.Plug(FindSocket(TerminalID.RLC_Gen_Pos), FindSocket(TerminalID.RLC_Board_In_Pos));
            // Lead 1: Board Return -> Meter Pos
            leadAssemblies[1]?.Plug(FindSocket(TerminalID.RLC_Board_Return), FindSocket(TerminalID.RLC_Meter_Pos));
            // Lead 2: Meter Neg -> Gen Neg
            leadAssemblies[2]?.Plug(FindSocket(TerminalID.RLC_Meter_Neg), FindSocket(TerminalID.RLC_Gen_Neg));

            // Lead 3: Scope CH1 Pos -> Board TP In Pos
            leadAssemblies[3]?.Plug(FindSocket(TerminalID.RLC_Board_TP_In_Pos), FindSocket(TerminalID.RLC_Scope_CH1_Pos));
            // Lead 4: Scope CH1 Neg -> Board TP In Neg
            leadAssemblies[4]?.Plug(FindSocket(TerminalID.RLC_Board_TP_In_Neg), FindSocket(TerminalID.RLC_Scope_CH1_Neg));

            // Lead 5: Scope CH2 Pos -> Board TP Cap Pos
            leadAssemblies[5]?.Plug(FindSocket(TerminalID.RLC_Board_TP_Cap_Pos), FindSocket(TerminalID.RLC_Scope_CH2_Pos));
            // Lead 6: Scope CH2 Neg -> Board TP Cap Neg
            leadAssemblies[6]?.Plug(FindSocket(TerminalID.RLC_Board_TP_Cap_Neg), FindSocket(TerminalID.RLC_Scope_CH2_Neg));

            ValidateConnections();
        }

        /// <summary>
        /// Convenience method to unplug all leads.
        /// </summary>
        public void UnplugAllLeads()
        {
            ResetAllLeads();
        }

        /// <summary>
        /// Master idempotent reset: unplugs all sockets, returns all connector ends
        /// to their designated storage tray slots, clears probe channels, and sets OPEN CIRCUIT.
        /// </summary>
        public void ResetAllLeads()
        {
            foreach (var socket in terminalSockets)
            {
                if (socket != null && socket.IsOccupied)
                {
                    socket.UnplugConnector();
                }
            }

            foreach (var lead in leadAssemblies)
            {
                if (lead != null)
                {
                    lead.UnplugAll();
                }
            }

            probeState.isCh1Connected = false;
            probeState.isCh2Connected = false;
            probeState.ch1Status = "CH1: DISCONNECTED";
            probeState.ch2Status = "CH2: DISCONNECTED";

            ValidateConnections();
        }

        /// <summary>
        /// Restores all 7 demonstration lead connections cleanly.
        /// </summary>
        public void RestoreDemoSetup()
        {
            foreach (var socket in terminalSockets)
            {
                if (socket != null && socket.IsOccupied)
                {
                    socket.UnplugConnector();
                }
            }

            QuickWireAll();
        }

        public void SetReferences(List<XRLeadAssembly> leads, List<XRTerminalSocket> sockets)
        {
            leadAssemblies = leads ?? new List<XRLeadAssembly>();
            terminalSockets = sockets ?? new List<XRTerminalSocket>();
            SubscribeSockets();
            ValidateConnections();
        }
    }
}
