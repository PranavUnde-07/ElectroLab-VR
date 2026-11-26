using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using ElectroLab.Simulation;
using ElectroLab.UI;

namespace ElectroLab.XR
{
    /// <summary>
    /// Master coordinator for the XR R-L-C Series Circuit Practical.
    /// Integrates the function generator, connection validator, AC meter, oscilloscope,
    /// resonance frequency response plot, and practical guide.
    /// </summary>
    [ExecuteAlways]
    public class XRRLCPracticalController : MonoBehaviour
    {
        [Header("Instrument & Apparatus Controllers")]
        [SerializeField] private XRFunctionGeneratorController functionGenerator;
        [SerializeField] private XRRLCConnectionValidator connectionValidator;
        [SerializeField] private XRInstrumentDisplay acMeterDisplay;
        [SerializeField] private RLCWaveformDisplayGraphic oscilloscopeDisplay;
        [SerializeField] private RLCFrequencyResponseGraphic frequencyResponseGraph;
        [SerializeField] private XRRLCPracticalGuide practicalGuide;
        [SerializeField] private XRRLCLiveTelemetry liveTelemetry;

        [Header("Status Displays")]
        [SerializeField] private TextMeshPro textCircuitStatus;

        [Header("Physical Reset Button")]
        [SerializeField] private XRPhysicalButton btnResetLeads;

        [Header("Instructor / Debug Action Bar")]
        [SerializeField] private bool showInstructorDebugBar = false;
        [SerializeField] private XRPhysicalButton btnQuickWire;
        [SerializeField] private XRPhysicalButton btnUnplugAll;
        [SerializeField] private XRPhysicalButton btnSetResonance;
        [SerializeField] private XRPhysicalButton btnSet100Hz;
        [SerializeField] private XRPhysicalButton btnSet10kHz;

        // Dynamic State
        private RLCResult lastResult;
        private double lastObservedFreq = -1.0;
        private double lastObservedPeak = -1.0;
        private bool lastObservedOutput = false;

        public RLCResult LastResult => lastResult;

        private void OnEnable()
        {
            if (functionGenerator != null)
                functionGenerator.OnGeneratorChanged += OnGeneratorUpdated;

            if (connectionValidator != null)
                connectionValidator.OnValidationChanged += OnValidationUpdated;

            SubscribeDebugButtons();
        }

        private void OnDisable()
        {
            if (functionGenerator != null)
                functionGenerator.OnGeneratorChanged -= OnGeneratorUpdated;

            if (connectionValidator != null)
                connectionValidator.OnValidationChanged -= OnValidationUpdated;
        }

        private void Start()
        {
            SubscribeDebugButtons();
            RestoreDemoSetup();
        }

        private void Update()
        {
            if (functionGenerator != null)
            {
                if (Math.Abs(functionGenerator.Frequency - lastObservedFreq) > 0.01 ||
                    Math.Abs(functionGenerator.PeakVoltage - lastObservedPeak) > 0.001 ||
                    functionGenerator.IsOutputOn != lastObservedOutput)
                {
                    lastObservedFreq = functionGenerator.Frequency;
                    lastObservedPeak = functionGenerator.PeakVoltage;
                    lastObservedOutput = functionGenerator.IsOutputOn;
                    RecalculateAndRender();
                }
            }
        }

        private void OnGeneratorUpdated(double freq, double peak, bool outOn)
        {
            RecalculateAndRender();
        }

        private void OnValidationUpdated(RLCCoreCircuitState state, RLCProbeState probes)
        {
            RecalculateAndRender();
        }

        public void RecalculateAndRender()
        {
            double f = functionGenerator != null ? functionGenerator.Frequency : 1000.0;
            double vPeak = functionGenerator != null ? functionGenerator.PeakVoltage : 5.0;
            bool outOn = functionGenerator != null && functionGenerator.IsOutputOn;

            bool isCoreValid = connectionValidator != null && connectionValidator.IsCoreLoopValid;
            bool isCh1Valid = connectionValidator != null && connectionValidator.ProbeState.isCh1Connected;
            bool isCh2Valid = connectionValidator != null && connectionValidator.ProbeState.isCh2Connected;
            string coreStatus = connectionValidator != null ? connectionValidator.CoreStatusMessage : "OPEN CIRCUIT";

            // Evaluate mathematical model
            lastResult = RLCSeriesModel.Calculate(f, vPeak);

            // Update Status Banner on wall DisplayBoard
            if (textCircuitStatus != null)
            {
                if (!isCoreValid)
                {
                    textCircuitStatus.text = string.Format("<color=#FFB300><b>[ {0} ]</b></color>", coreStatus);
                }
                else if (!outOn)
                {
                    textCircuitStatus.text = "<color=#00FFAA><b>[ CORE LOOP COMPLETE (3/3) — SWITCH GENERATOR OUTPUT ON ]</b></color>";
                }
                else
                {
                    string resTag = lastResult.isResonant ? " <color=#00FFAA>[RESONANCE]</color>" : "";
                    textCircuitStatus.text = string.Format(
                        "<color=#00FFAA><b>[ CIRCUIT ACTIVE (3/3) | I_rms={0:F2} mA, Z={1:F1} Ω, φ={2:F1}°{3} ]</b></color>",
                        lastResult.currentMilliAmps, lastResult.impedance, lastResult.phaseAngleDeg, resTag);
                }
            }

            // 1. Update Physical AC Current Meter
            if (acMeterDisplay != null)
            {
                if (!isCoreValid)
                {
                    acMeterDisplay.ShowOpenCircuit("OPEN CIRCUIT");
                }
                else if (!outOn)
                {
                    acMeterDisplay.ShowOffState("OUTPUT DISABLED");
                }
                else
                {
                    acMeterDisplay.DisplayMeasurement(
                        lastResult.currentMilliAmps,
                        "mA",
                        "MEASURING"
                    );
                }
            }

            // 2. Update Oscilloscope Display
            if (oscilloscopeDisplay != null)
            {
                float capPeak = (float)(lastResult.capacitorRmsVoltage * Math.Sqrt(2.0));
                oscilloscopeDisplay.UpdateWaveforms(
                    isCh1Valid,
                    isCh2Valid,
                    outOn && isCoreValid,
                    (float)f,
                    (float)vPeak,
                    capPeak,
                    (float)lastResult.phaseAngleRad
                );
            }

            // 3. Update Wall Resonance Plot
            if (frequencyResponseGraph != null)
            {
                // Generate log frequency curve for the current peak voltage
                var curve = RLCSeriesModel.GenerateFrequencyResponseCurve(vPeak, 320);
                frequencyResponseGraph.ConfigureCurve(curve, (float)lastResult.resonantFrequency, 40f);

                if (isCoreValid && outOn)
                {
                    string readout = string.Format(
                        "OPERATING POINT: f={0:F0} Hz, I_rms={1:F2} mA, Z={2:F1} Ω, φ={3:F1}° (f0={4:F0} Hz, Q={5:F2})",
                        f, lastResult.currentMilliAmps, lastResult.impedance, lastResult.phaseAngleDeg,
                        lastResult.resonantFrequency, lastResult.qualityFactor
                    );
                    frequencyResponseGraph.SetOperatingPoint((float)f, (float)lastResult.currentMilliAmps, true, readout);
                }
                else
                {
                    string stateDesc = !isCoreValid ? "CIRCUIT OPEN / DISCONNECTED" : "OUTPUT DISABLED / STANDBY";
                    frequencyResponseGraph.SetOperatingPoint(0f, 0f, false, stateDesc);
                }
            }

            // 4. Update Hands-On Practical Guide
            if (practicalGuide != null)
            {
                practicalGuide.NotifyExperimentState(
                    isCoreValid,
                    isCh1Valid,
                    isCh2Valid,
                    outOn,
                    f
                );
            }

            // 5. Update World-Space Telemetry Dashboard
            if (liveTelemetry != null)
            {
                string cState = (!isCoreValid) ? "OPEN CIRCUIT" : (!outOn ? "OUTPUT DISABLED" : "MEASURING");
                float capPeakVal = (float)(lastResult.capacitorRmsVoltage * Math.Sqrt(2.0));
                liveTelemetry.UpdateTelemetry(
                    f,
                    lastResult.resonantFrequency,
                    lastResult.impedance,
                    lastResult.currentMilliAmps,
                    lastResult.phaseAngleDeg,
                    lastResult.capacitorRmsVoltage,
                    capPeakVal,
                    cState
                );
            }
        }

        private void SubscribeDebugButtons()
        {
            var btnBar = GameObject.Find("RLCStation/DisplayBoard/ActionBar_Convenience");
            if (btnBar != null)
            {
                btnBar.SetActive(showInstructorDebugBar);
                if (btnQuickWire == null) btnQuickWire = btnBar.transform.Find("Btn_QuickWire")?.GetComponent<XRPhysicalButton>();
                if (btnUnplugAll == null) btnUnplugAll = btnBar.transform.Find("Btn_UnplugAll")?.GetComponent<XRPhysicalButton>();
                if (btnSetResonance == null) btnSetResonance = btnBar.transform.Find("Btn_SetResonance")?.GetComponent<XRPhysicalButton>();
                if (btnSet100Hz == null) btnSet100Hz = btnBar.transform.Find("Btn_Set100Hz")?.GetComponent<XRPhysicalButton>();
                if (btnSet10kHz == null) btnSet10kHz = btnBar.transform.Find("Btn_Set10kHz")?.GetComponent<XRPhysicalButton>();
            }

            if (btnResetLeads == null)
            {
                var rBtnObj = GameObject.Find("ElectroLab_Environment/Workstations/RLCStation/EquipmentLayout/CableStorageTray/Btn_RestoreDemoSetup");
                if (rBtnObj == null) rBtnObj = GameObject.Find("ElectroLab_Environment/Workstations/RLCStation/EquipmentLayout/CableStorageTray/Btn_ResetLeads");
                if (rBtnObj != null) btnResetLeads = rBtnObj.GetComponent<XRPhysicalButton>();
            }

            if (btnResetLeads != null)
            {
                btnResetLeads.onClick.RemoveAllListeners();
                btnResetLeads.onClick.AddListener(RestoreDemoSetup);
            }

            if (btnQuickWire != null) { btnQuickWire.onClick.RemoveAllListeners(); btnQuickWire.onClick.AddListener(QuickWireAll); }
            if (btnUnplugAll != null) { btnUnplugAll.onClick.RemoveAllListeners(); btnUnplugAll.onClick.AddListener(UnplugAllLeads); }
            if (btnSetResonance != null) { btnSetResonance.onClick.RemoveAllListeners(); btnSetResonance.onClick.AddListener(SetPresetResonance); }
            if (btnSet100Hz != null) { btnSet100Hz.onClick.RemoveAllListeners(); btnSet100Hz.onClick.AddListener(SetPreset100Hz); }
            if (btnSet10kHz != null) { btnSet10kHz.onClick.RemoveAllListeners(); btnSet10kHz.onClick.AddListener(SetPreset10kHz); }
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
        /// Restores demonstration-ready configuration:
        /// Generator output OFF, 3060 Hz, 5.0 Vpk, and all 7 leads connected cleanly.
        /// </summary>
        public void RestoreDemoSetup()
        {
            if (functionGenerator != null)
            {
                functionGenerator.SetOutput(false);
                functionGenerator.SetFrequency(3060.0);
                functionGenerator.SetPeakVoltage(5.0);
            }

            if (connectionValidator != null)
            {
                connectionValidator.RestoreDemoSetup();
            }

            RecalculateAndRender();
        }

        /// <summary>
        /// Master idempotent lead reset: turns generator output off, unplugs all sockets,
        /// returns all connector ends to storage tray slots, and sets circuit to OPEN CIRCUIT.
        /// </summary>
        public void ResetAllLeads()
        {
            if (functionGenerator != null)
            {
                functionGenerator.SetOutput(false);
            }

            if (connectionValidator != null)
            {
                connectionValidator.ResetAllLeads();
            }

            RecalculateAndRender();
        }

        public void QuickWireAll()
        {
            if (connectionValidator != null) connectionValidator.QuickWireAll();
            RecalculateAndRender();
        }

        public void UnplugAllLeads()
        {
            ResetAllLeads();
        }

        public void SetPresetResonance()
        {
            QuickWireAll();
            if (functionGenerator != null)
            {
                functionGenerator.SetFrequency(3063.0);
                functionGenerator.SetPeakVoltage(5.0);
                functionGenerator.SetOutput(true);
            }
            RecalculateAndRender();
        }

        public void SetPreset100Hz()
        {
            QuickWireAll();
            if (functionGenerator != null)
            {
                functionGenerator.SetFrequency(100.0);
                functionGenerator.SetPeakVoltage(5.0);
                functionGenerator.SetOutput(true);
            }
            RecalculateAndRender();
        }

        public void SetPreset10kHz()
        {
            QuickWireAll();
            if (functionGenerator != null)
            {
                functionGenerator.SetFrequency(10000.0);
                functionGenerator.SetPeakVoltage(5.0);
                functionGenerator.SetOutput(true);
            }
            RecalculateAndRender();
        }

        public void SetReferences(
            XRFunctionGeneratorController fg,
            XRRLCConnectionValidator cv,
            XRInstrumentDisplay meter,
            RLCWaveformDisplayGraphic scope,
            RLCFrequencyResponseGraphic graph,
            XRRLCPracticalGuide guide,
            TextMeshPro statusText)
        {
            functionGenerator = fg;
            connectionValidator = cv;
            acMeterDisplay = meter;
            oscilloscopeDisplay = scope;
            frequencyResponseGraph = graph;
            practicalGuide = guide;
            textCircuitStatus = statusText;

            if (functionGenerator != null)
            {
                functionGenerator.OnGeneratorChanged -= OnGeneratorUpdated;
                functionGenerator.OnGeneratorChanged += OnGeneratorUpdated;
            }

            if (connectionValidator != null)
            {
                connectionValidator.OnValidationChanged -= OnValidationUpdated;
                connectionValidator.OnValidationChanged += OnValidationUpdated;
            }

            RecalculateAndRender();
        }

        public void SetTelemetry(XRRLCLiveTelemetry telemetry)
        {
            liveTelemetry = telemetry;
            RecalculateAndRender();
        }
    }
}
