using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using ElectroLab.Simulation;
using ElectroLab.UI;

namespace ElectroLab.XR
{
    public enum CircuitConnectionState
    {
        Valid,
        OpenCircuit,
        PolarityError,
        IncorrectWiring
    }

    /// <summary>
    /// Master circuit validation and electrical simulation bridge for the XR Diode practical.
    /// Tracks all terminal socket states, validates the 6 required connections,
    /// evaluates the DiodeSimulationModel, and updates physical instruments and the world-space graph.
    /// </summary>
    [ExecuteAlways]
    public class XRCircuitValidationManager : MonoBehaviour
    {
        [Header("Instrument & Apparatus Controllers")]
        [SerializeField] private XRPowerSupplyController powerSupply;
        [SerializeField] private XRDiodeBoardSelector diodeSelector;
        [SerializeField] private XRInstrumentDisplay ammeterDisplay;
        [SerializeField] private XRInstrumentDisplay voltmeterDisplay;
        [SerializeField] private DiodeIVGraphGraphic ivGraph;
        [SerializeField] private XRDiodePracticalGuide practicalGuide;
        [SerializeField] private XRDiodeLiveTelemetry liveTelemetry;

        [Header("Circuit Leads & Sockets")]
        [SerializeField] private List<XRLeadAssembly> leadAssemblies = new List<XRLeadAssembly>();
        [SerializeField] private List<XRTerminalSocket> terminalSockets = new List<XRTerminalSocket>();

        [Header("Status Displays")]
        [SerializeField] private TextMeshPro textCircuitStatus;

        [Header("Physical Reset Button")]
        [SerializeField] private XRPhysicalButton btnResetLeads;

        [Header("Convenience Buttons (Instructor / Debug Aid)")]
        [SerializeField] private bool showInstructorDebugBar = false;
        [SerializeField] private XRPhysicalButton btnQuickWire;
        [SerializeField] private XRPhysicalButton btnUnplugAll;
        [SerializeField] private XRPhysicalButton btnPresetPN5V;
        [SerializeField] private XRPhysicalButton btnPresetZener10V;

        // Current validation state
        private CircuitConnectionState connectionState = CircuitConnectionState.OpenCircuit;
        private string statusMessage = "OPEN CIRCUIT: Connect the required circuit leads.";
        private DiodeSimulationResult lastSimulationResult;

        private float lastObservedVoltage = -1f;
        private bool lastObservedOutputOn = false;
        private DiodeOperatingMode lastObservedMode = (DiodeOperatingMode)(-1);

        public CircuitConnectionState ConnectionState => connectionState;
        public string StatusMessage => statusMessage;
        public bool IsCircuitValid => connectionState == CircuitConnectionState.Valid;
        public DiodeSimulationResult LastResult => lastSimulationResult;

        public event Action<CircuitConnectionState, string> OnCircuitStateChanged;

        private void Update()
        {
            bool needUpdate = false;
            if (powerSupply != null)
            {
                if (Mathf.Abs(powerSupply.SetVoltageValue - lastObservedVoltage) > 0.001f ||
                    powerSupply.IsOutputOn != lastObservedOutputOn)
                {
                    lastObservedVoltage = powerSupply.SetVoltageValue;
                    lastObservedOutputOn = powerSupply.IsOutputOn;
                    needUpdate = true;
                }
            }

            if (diodeSelector != null)
            {
                if (diodeSelector.CurrentMode != lastObservedMode)
                {
                    lastObservedMode = diodeSelector.CurrentMode;
                    needUpdate = true;
                }
            }

            if (needUpdate)
            {
                ValidateAndRecalculate();
            }
        }

        private void OnEnable()
        {
            if (powerSupply != null)
                powerSupply.OnPowerSupplyChanged += OnPowerSupplyUpdated;

            if (diodeSelector != null)
                diodeSelector.OnModeChanged += OnDiodeModeUpdated;

            foreach (var socket in terminalSockets)
            {
                if (socket != null)
                {
                    socket.OnPlugged += OnSocketChanged;
                    socket.OnUnplugged += OnSocketChanged;
                }
            }

            SubscribeButtons();
        }

        private void OnDisable()
        {
            if (powerSupply != null)
                powerSupply.OnPowerSupplyChanged -= OnPowerSupplyUpdated;

            if (diodeSelector != null)
                diodeSelector.OnModeChanged -= OnDiodeModeUpdated;

            foreach (var socket in terminalSockets)
            {
                if (socket != null)
                {
                    socket.OnPlugged -= OnSocketChanged;
                    socket.OnUnplugged -= OnSocketChanged;
                }
            }
        }

        private void Start()
        {
            SubscribeButtons();
            RestoreDemoSetup();
        }

        public void WireButtons(XRPhysicalButton qw, XRPhysicalButton up, XRPhysicalButton pn, XRPhysicalButton zn)
        {
            btnQuickWire = qw;
            btnUnplugAll = up;
            btnPresetPN5V = pn;
            btnPresetZener10V = zn;
            SubscribeButtons();
        }

        private void SubscribeButtons()
        {
            var btnBar = GameObject.Find("DiodeStation/DisplayBoard/ActionBar_Convenience");
            if (btnBar != null)
            {
                btnBar.SetActive(showInstructorDebugBar);
                if (btnQuickWire == null) btnQuickWire = btnBar.transform.Find("Btn_QuickWire")?.GetComponent<XRPhysicalButton>();
                if (btnUnplugAll == null) btnUnplugAll = btnBar.transform.Find("Btn_UnplugAll")?.GetComponent<XRPhysicalButton>();
                if (btnPresetPN5V == null) btnPresetPN5V = btnBar.transform.Find("Btn_PresetPN5V")?.GetComponent<XRPhysicalButton>();
                if (btnPresetZener10V == null) btnPresetZener10V = btnBar.transform.Find("Btn_PresetZener10V")?.GetComponent<XRPhysicalButton>();
            }

            if (btnResetLeads == null)
            {
                var rBtnObj = GameObject.Find("ElectroLab_Environment/Workstations/DiodeStation/EquipmentLayout/CableStorageTray/Btn_RestoreDemoSetup");
                if (rBtnObj == null) rBtnObj = GameObject.Find("ElectroLab_Environment/Workstations/DiodeStation/EquipmentLayout/CableStorageTray/Btn_ResetLeads");
                if (rBtnObj != null) btnResetLeads = rBtnObj.GetComponent<XRPhysicalButton>();
            }

            if (btnResetLeads != null)
            {
                btnResetLeads.onClick.RemoveAllListeners();
                btnResetLeads.onClick.AddListener(RestoreDemoSetup);
            }

            if (btnQuickWire != null) { btnQuickWire.onClick.RemoveAllListeners(); btnQuickWire.onClick.AddListener(QuickWireAll); }
            if (btnUnplugAll != null) { btnUnplugAll.onClick.RemoveAllListeners(); btnUnplugAll.onClick.AddListener(UnplugAllLeads); }
            if (btnPresetPN5V != null) { btnPresetPN5V.onClick.RemoveAllListeners(); btnPresetPN5V.onClick.AddListener(SetPresetPNForward5V); }
            if (btnPresetZener10V != null) { btnPresetZener10V.onClick.RemoveAllListeners(); btnPresetZener10V.onClick.AddListener(SetPresetZener10V); }
        }

        public void WireResetButton(XRPhysicalButton rBtn)
        {
            btnResetLeads = rBtn;
            if (btnResetLeads != null)
            {
                btnResetLeads.onClick.RemoveAllListeners();
                btnResetLeads.onClick.AddListener(RestoreDemoSetup);
            }
        }

        /// <summary>
        /// Restores the demonstration-ready setup: turns supply off, resets to 5V PN Forward,
        /// and connects all 6 leads to their correct terminal sockets cleanly.
        /// </summary>
        public void RestoreDemoSetup()
        {
            if (powerSupply != null)
            {
                powerSupply.SetOutput(false);
                powerSupply.SetVoltage(5.0f);
            }

            if (diodeSelector != null)
            {
                diodeSelector.SetMode(DiodeOperatingMode.PNForward);
            }

            foreach (var socket in terminalSockets)
            {
                if (socket != null && socket.IsOccupied)
                {
                    socket.UnplugConnector();
                }
            }

            QuickWireAll();
            ValidateAndRecalculate();
        }

        /// <summary>
        /// Idempotent master lead reset: turns supply off, unplugs all sockets,
        /// returns all connector ends to their designated tray slots, and sets OPEN CIRCUIT.
        /// </summary>
        public void ResetAllLeads()
        {
            if (powerSupply != null)
            {
                powerSupply.SetOutput(false);
            }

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

            ValidateAndRecalculate();
        }

        private void OnSocketChanged(XRTerminalSocket socket, XRLeadConnector connector)
        {
            ValidateAndRecalculate();
        }

        private void OnPowerSupplyUpdated(float voltage, bool outputOn)
        {
            ValidateAndRecalculate();
        }

        private void OnDiodeModeUpdated(DiodeOperatingMode mode)
        {
            ValidateAndRecalculate();
        }

        /// <summary>
        /// Evaluates physical connection topology against the 6 required experimental pairs:
        /// A: PS_Pos <-> Board_Vin_Pos
        /// B: PS_Neg <-> Board_Vin_Neg
        /// C: Board_I_In <-> Ammeter_Pos
        /// D: Ammeter_Neg <-> Board_I_Out
        /// E: Board_TP_Anode <-> Voltmeter_Pos
        /// F: Board_TP_Cathode <-> Voltmeter_Neg
        /// </summary>
        public void ValidateAndRecalculate()
        {
            bool hasPairA = IsPairConnected(TerminalID.PowerSupply_Pos, TerminalID.Board_Vin_Pos);
            bool hasPairB = IsPairConnected(TerminalID.PowerSupply_Neg, TerminalID.Board_Vin_Neg);
            bool hasPairC = IsPairConnected(TerminalID.Board_I_In, TerminalID.Ammeter_Pos);
            bool hasPairD = IsPairConnected(TerminalID.Ammeter_Neg, TerminalID.Board_I_Out);
            bool hasPairE = IsPairConnected(TerminalID.Board_TP_Anode, TerminalID.Voltmeter_Pos);
            bool hasPairF = IsPairConnected(TerminalID.Board_TP_Cathode, TerminalID.Voltmeter_Neg);

            int connectedCount = (hasPairA ? 1 : 0) + (hasPairB ? 1 : 0) + (hasPairC ? 1 : 0) +
                                 (hasPairD ? 1 : 0) + (hasPairE ? 1 : 0) + (hasPairF ? 1 : 0);

            // Check for inverted polarity across power supply or voltmeter
            bool reversedSupply = IsPairConnected(TerminalID.PowerSupply_Pos, TerminalID.Board_Vin_Neg) ||
                                  IsPairConnected(TerminalID.PowerSupply_Neg, TerminalID.Board_Vin_Pos);

            bool reversedVoltmeter = IsPairConnected(TerminalID.Board_TP_Anode, TerminalID.Voltmeter_Neg) ||
                                     IsPairConnected(TerminalID.Board_TP_Cathode, TerminalID.Voltmeter_Pos);

            bool reversedAmmeter = IsPairConnected(TerminalID.Board_I_In, TerminalID.Ammeter_Neg) ||
                                   IsPairConnected(TerminalID.Ammeter_Pos, TerminalID.Board_I_Out);

            bool isOutputOn = powerSupply != null && powerSupply.IsOutputOn;

            if (reversedSupply || reversedVoltmeter || reversedAmmeter)
            {
                connectionState = CircuitConnectionState.PolarityError;
                statusMessage = "CHECK POLARITY: Reverse polarity detected on measuring leads.";
            }
            else if (connectedCount < 6)
            {
                connectionState = CircuitConnectionState.OpenCircuit;
                if (!isOutputOn)
                {
                    statusMessage = string.Format("POWER SUPPLY OUTPUT OFF — CONNECT LEADS (DIODE CIRCUIT: {0}/6 CONNECTED)", connectedCount);
                }
                else
                {
                    statusMessage = string.Format("OPEN CIRCUIT: DIODE CIRCUIT {0}/6 CONNECTED (Turn supply OFF and verify wiring)", connectedCount);
                }
            }
            else
            {
                connectionState = CircuitConnectionState.Valid;
                if (!isOutputOn)
                {
                    statusMessage = "WIRING COMPLETE (6/6) — TURN POWER SUPPLY OUTPUT ON";
                }
                else
                {
                    statusMessage = "CIRCUIT ACTIVE (6/6) — MEASURING I-V CHARACTERISTICS";
                }
            }

            // Update UI status banner
            if (textCircuitStatus != null)
            {
                string colTag = IsCircuitValid ? "<color=#00FFAA>" : "<color=#FFAA00>";
                textCircuitStatus.text = string.Format("STATUS: {0}{1}</color>", colTag, statusMessage);
            }

            // Execute mathematical model or show off/open state
            if (IsCircuitValid && powerSupply != null && powerSupply.IsOutputOn)
            {
                var mode = diodeSelector != null ? diodeSelector.CurrentMode : DiodeOperatingMode.PNForward;
                double vSupply = powerSupply.SetVoltageValue;

                lastSimulationResult = DiodeSimulationModel.Calculate(mode, vSupply);

                if (ammeterDisplay != null)
                {
                    ammeterDisplay.DisplayMeasurement(
                        lastSimulationResult.currentDisplayValue,
                        lastSimulationResult.currentDisplayUnit,
                        "MEASURING"
                    );
                }

                if (voltmeterDisplay != null)
                {
                    voltmeterDisplay.DisplayMeasurement(
                        lastSimulationResult.diodeVoltage,
                        "V",
                        "MEASURING"
                    );
                }

                UpdateGraph(mode, lastSimulationResult);

                if (liveTelemetry != null)
                {
                    string mName = mode == DiodeOperatingMode.PNForward ? "PN FORWARD (1N4007)" :
                                   mode == DiodeOperatingMode.PNReverse ? "PN REVERSE (1N4007)" : "ZENER 5.1V (BZX55C5V1)";
                    liveTelemetry.UpdateTelemetry(
                        mName,
                        vSupply,
                        lastSimulationResult.diodeVoltage,
                        lastSimulationResult.currentDisplayValue,
                        lastSimulationResult.currentDisplayUnit,
                        lastSimulationResult.dynamicResistance,
                        lastSimulationResult.isHighResistance,
                        "MEASURING"
                    );
                }
            }
            else if (IsCircuitValid && powerSupply != null && !powerSupply.IsOutputOn)
            {
                if (ammeterDisplay != null) ammeterDisplay.ShowOffState("OUTPUT DISABLED");
                if (voltmeterDisplay != null) voltmeterDisplay.ShowOffState("OUTPUT DISABLED");

                var mode = diodeSelector != null ? diodeSelector.CurrentMode : DiodeOperatingMode.PNForward;
                var zeroResult = DiodeSimulationModel.Calculate(mode, 0.0);
                UpdateGraph(mode, zeroResult);

                if (liveTelemetry != null)
                {
                    string mName = mode == DiodeOperatingMode.PNForward ? "PN FORWARD (1N4007)" :
                                   mode == DiodeOperatingMode.PNReverse ? "PN REVERSE (1N4007)" : "ZENER 5.1V (BZX55C5V1)";
                    liveTelemetry.UpdateTelemetry(
                        mName,
                        powerSupply != null ? powerSupply.SetVoltageValue : 0.0,
                        0.0,
                        0.0,
                        "mA",
                        0.0,
                        true,
                        "OUTPUT DISABLED"
                    );
                }
            }
            else
            {
                if (ammeterDisplay != null) ammeterDisplay.ShowOpenCircuit("OPEN CIRCUIT");
                if (voltmeterDisplay != null) voltmeterDisplay.ShowOpenCircuit("OPEN CIRCUIT");

                var mode = diodeSelector != null ? diodeSelector.CurrentMode : DiodeOperatingMode.PNForward;
                var zeroResult = DiodeSimulationModel.Calculate(mode, 0.0);
                UpdateGraph(mode, zeroResult);

                if (liveTelemetry != null)
                {
                    string mName = mode == DiodeOperatingMode.PNForward ? "PN FORWARD (1N4007)" :
                                   mode == DiodeOperatingMode.PNReverse ? "PN REVERSE (1N4007)" : "ZENER 5.1V (BZX55C5V1)";
                    liveTelemetry.UpdateTelemetry(
                        mName,
                        powerSupply != null ? powerSupply.SetVoltageValue : 0.0,
                        0.0,
                        0.0,
                        "mA",
                        0.0,
                        true,
                        "OPEN CIRCUIT"
                    );
                }
            }

            // Update practical guide checklist
            if (practicalGuide != null)
            {
                practicalGuide.NotifyCircuitState(
                    hasPairA && hasPairB,
                    hasPairC && hasPairD,
                    hasPairE && hasPairF,
                    powerSupply != null && powerSupply.IsOutputOn,
                    powerSupply != null ? powerSupply.SetVoltageValue : 0f,
                    diodeSelector != null ? diodeSelector.CurrentMode : DiodeOperatingMode.PNForward
                );
            }

            OnCircuitStateChanged?.Invoke(connectionState, statusMessage);
        }

        private bool IsPairConnected(TerminalID id1, TerminalID id2)
        {
            foreach (var lead in leadAssemblies)
            {
                if (lead != null && lead.IsConnecting(id1, id2))
                    return true;
            }
            return false;
        }

        private void UpdateGraph(DiodeOperatingMode mode, DiodeSimulationResult result)
        {
            if (ivGraph == null) return;

            string title;
            string xLabel = "Diode Voltage V_D (V)";
            string yLabel;
            Vector2 xRange;
            Vector2 yRange;

            switch (mode)
            {
                case DiodeOperatingMode.PNForward:
                    title = "PN JUNCTION (1N4007) — FORWARD I-V CHARACTERISTIC";
                    yLabel = "Forward Current I_D (mA)";
                    xRange = new Vector2(0f, 0.85f);
                    yRange = new Vector2(0f, 15f);
                    break;

                case DiodeOperatingMode.PNReverse:
                    title = "PN JUNCTION (1N4007) — REVERSE LEAKAGE CHARACTERISTIC";
                    yLabel = "Reverse Leakage Current I_D (µA)";
                    xRange = new Vector2(-15f, 0f);
                    yRange = new Vector2(-0.02f, 0.005f);
                    break;

                case DiodeOperatingMode.ZenerReverse:
                    title = "ZENER DIODE (BZX55C5V1) — REVERSE BREAKDOWN CHARACTERISTIC";
                    yLabel = "Zener Reverse Current I_D (mA)";
                    xRange = new Vector2(-10f, 0f);
                    yRange = new Vector2(-12f, 0.5f);
                    break;

                default:
                    return;
            }

            // Generate representative curve points for the graph
            var curve = GenerateTheoreticalCurve(mode, 40);
            ivGraph.ConfigureGraph(title, xLabel, yLabel, xRange, yRange, curve);

            if (powerSupply != null && powerSupply.IsOutputOn && IsCircuitValid)
            {
                Vector2 op = new Vector2((float)result.diodeVoltage, (float)result.currentDisplayValue);
                string rStr = result.isHighResistance ? "HIGH (>100 MΩ)" : string.Format("{0:F1} Ω", result.dynamicResistance);
                string opReadout = string.Format("OPERATING POINT: V_D={0:F3}V, I_D={1:F3}{2}, r_d={3}",
                    result.diodeVoltage, result.currentDisplayValue, result.currentDisplayUnit, rStr);
                ivGraph.SetOperatingPoint(op, opReadout);
            }
            else
            {
                ivGraph.SetOperatingPoint(Vector2.zero, "CIRCUIT STANDBY / OFF");
            }
        }

        private List<Vector2> GenerateTheoreticalCurve(DiodeOperatingMode mode, int samples)
        {
            var list = new List<Vector2>();
            for (int i = 0; i <= samples; i++)
            {
                double vSupply = (15.0 * i) / samples;
                var res = DiodeSimulationModel.Calculate(mode, vSupply);
                list.Add(new Vector2((float)res.diodeVoltage, (float)res.currentDisplayValue));
            }
            return list;
        }

        // --- PRESET & TESTING HELPERS ---

        /// <summary>
        /// Automatically plugs all 6 leads into their required terminals for rapid verification.
        /// </summary>
        public void QuickWireAll()
        {
            if (leadAssemblies.Count < 6) return;

            var sPSPos = FindSocket(TerminalID.PowerSupply_Pos);
            var sPSNeg = FindSocket(TerminalID.PowerSupply_Neg);
            var sVinPos = FindSocket(TerminalID.Board_Vin_Pos);
            var sVinNeg = FindSocket(TerminalID.Board_Vin_Neg);
            var sIIn = FindSocket(TerminalID.Board_I_In);
            var sIOut = FindSocket(TerminalID.Board_I_Out);
            var sTPAnode = FindSocket(TerminalID.Board_TP_Anode);
            var sTPCathode = FindSocket(TerminalID.Board_TP_Cathode);
            var sAmPos = FindSocket(TerminalID.Ammeter_Pos);
            var sAmNeg = FindSocket(TerminalID.Ammeter_Neg);
            var sVmPos = FindSocket(TerminalID.Voltmeter_Pos);
            var sVmNeg = FindSocket(TerminalID.Voltmeter_Neg);

            leadAssemblies[0].Plug(sPSPos, sVinPos);      // Pair A (Red)
            leadAssemblies[1].Plug(sPSNeg, sVinNeg);      // Pair B (Black)
            leadAssemblies[2].Plug(sIIn, sAmPos);         // Pair C (Red)
            leadAssemblies[3].Plug(sAmNeg, sIOut);        // Pair D (Black)
            leadAssemblies[4].Plug(sTPAnode, sVmPos);     // Pair E (Red)
            leadAssemblies[5].Plug(sTPCathode, sVmNeg);   // Pair F (Black)

            ValidateAndRecalculate();
        }

        /// <summary>
        /// Unplugs all 6 leads to test open circuit behaviour.
        /// </summary>
        public void UnplugAllLeads()
        {
            foreach (var lead in leadAssemblies)
            {
                if (lead != null) lead.UnplugAll();
            }
            ValidateAndRecalculate();
        }

        public void SetPresetPNForward5V()
        {
            QuickWireAll();
            if (diodeSelector != null) diodeSelector.SetMode(DiodeOperatingMode.PNForward);
            if (powerSupply != null)
            {
                powerSupply.SetVoltage(5.0f);
                powerSupply.SetOutput(true);
            }
            ValidateAndRecalculate();
        }

        public void SetPresetZener10V()
        {
            QuickWireAll();
            if (diodeSelector != null) diodeSelector.SetMode(DiodeOperatingMode.ZenerReverse);
            if (powerSupply != null)
            {
                powerSupply.SetVoltage(10.0f);
                powerSupply.SetOutput(true);
            }
            ValidateAndRecalculate();
        }

        private XRTerminalSocket FindSocket(TerminalID id)
        {
            foreach (var s in terminalSockets)
            {
                if (s != null && s.TerminalId == id) return s;
            }
            return null;
        }

        public void SetReferences(
            XRPowerSupplyController ps,
            XRDiodeBoardSelector ds,
            XRInstrumentDisplay am,
            XRInstrumentDisplay vm,
            DiodeIVGraphGraphic graph,
            XRDiodePracticalGuide guide,
            TextMeshPro statusText,
            List<XRLeadAssembly> leads,
            List<XRTerminalSocket> sockets)
        {
            powerSupply = ps;
            diodeSelector = ds;
            ammeterDisplay = am;
            voltmeterDisplay = vm;
            ivGraph = graph;
            practicalGuide = guide;
            textCircuitStatus = statusText;
            leadAssemblies = leads ?? new List<XRLeadAssembly>();
            terminalSockets = sockets ?? new List<XRTerminalSocket>();

            if (powerSupply != null)
            {
                powerSupply.OnPowerSupplyChanged -= OnPowerSupplyUpdated;
                powerSupply.OnPowerSupplyChanged += OnPowerSupplyUpdated;
            }

            if (diodeSelector != null)
            {
                diodeSelector.OnModeChanged -= OnDiodeModeUpdated;
                diodeSelector.OnModeChanged += OnDiodeModeUpdated;
            }

            foreach (var socket in terminalSockets)
            {
                if (socket != null)
                {
                    socket.OnPlugged -= OnSocketChanged;
                    socket.OnPlugged += OnSocketChanged;
                    socket.OnUnplugged -= OnSocketChanged;
                    socket.OnUnplugged += OnSocketChanged;
                }
            }

            ValidateAndRecalculate();
        }

        public void SetTelemetry(XRDiodeLiveTelemetry telemetry)
        {
            liveTelemetry = telemetry;
            ValidateAndRecalculate();
        }
    }
}
