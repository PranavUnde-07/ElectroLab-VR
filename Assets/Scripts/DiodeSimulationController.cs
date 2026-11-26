using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ElectroLab.Simulation;

namespace ElectroLab.UI
{
    /// <summary>
    /// Master simulation controller for the PN Junction and Zener Diode experiment.
    /// Bridges user input controls, the electrical mathematical model, graph presentation, and instrument telemetry.
    /// </summary>
    public class DiodeSimulationController : MonoBehaviour
    {
        [Header("State")]
        [SerializeField] private DiodeOperatingMode currentMode = DiodeOperatingMode.PNForward;
        [SerializeField] [Range(0f, 15f)] private float currentSupplyVoltage = 0f;

        [Header("Controls UI")]
        [SerializeField] private Slider sliderSupplyVoltage;
        [SerializeField] private TextMeshProUGUI textSupplyVoltageDisplay;
        [SerializeField] private Button btnModePNForward;
        [SerializeField] private Button btnModePNReverse;
        [SerializeField] private Button btnModeZener;
        [SerializeField] private Button btnReset;
        [SerializeField] private TextMeshProUGUI textCircuitMetadata;

        [Header("Graph UI")]
        [SerializeField] private DiodeIVGraphGraphic ivGraph;

        [Header("Observation Meter Boxes")]
        [SerializeField] private TextMeshProUGUI textMeterSupplyVoltage;
        [SerializeField] private TextMeshProUGUI textMeterDiodeVoltage;
        [SerializeField] private TextMeshProUGUI textMeterDiodeCurrent;
        [SerializeField] private TextMeshProUGUI textMeterDynamicResistance;

        [Header("Styling Colors")]
        [SerializeField] private Color btnActiveBg = new Color(0.0f, 0.66f, 0.84f, 1.0f);     // #00A8D6
        [SerializeField] private Color btnActiveText = new Color(0.02f, 0.05f, 0.08f, 1.0f);   // #050D14
        [SerializeField] private Color btnInactiveBg = new Color(0.05f, 0.11f, 0.17f, 0.95f); // #0E1B2B
        [SerializeField] private Color btnInactiveText = new Color(0.65f, 0.80f, 0.90f, 1.0f); // #A6CCE6

        public DiodeOperatingMode CurrentMode => currentMode;
        public float CurrentSupplyVoltage => currentSupplyVoltage;

        private void OnEnable()
        {
            RegisterListeners();
            // Default to PN Forward and 0 V upon workspace activation if not already set
            SetMode(currentMode);
            UpdateSliderDisplay(currentSupplyVoltage);
            RecalculateSimulation();
        }

        private void OnDisable()
        {
            UnregisterListeners();
        }

        private void RegisterListeners()
        {
            if (sliderSupplyVoltage != null && sliderSupplyVoltage.onValueChanged.GetPersistentEventCount() == 0)
            {
                sliderSupplyVoltage.onValueChanged.RemoveListener(OnSliderChanged);
                sliderSupplyVoltage.onValueChanged.AddListener(OnSliderChanged);
            }

            if (btnModePNForward != null && btnModePNForward.onClick.GetPersistentEventCount() == 0)
            {
                btnModePNForward.onClick.RemoveListener(OnSelectPNForward);
                btnModePNForward.onClick.AddListener(OnSelectPNForward);
            }

            if (btnModePNReverse != null && btnModePNReverse.onClick.GetPersistentEventCount() == 0)
            {
                btnModePNReverse.onClick.RemoveListener(OnSelectPNReverse);
                btnModePNReverse.onClick.AddListener(OnSelectPNReverse);
            }

            if (btnModeZener != null && btnModeZener.onClick.GetPersistentEventCount() == 0)
            {
                btnModeZener.onClick.RemoveListener(OnSelectZenerReverse);
                btnModeZener.onClick.AddListener(OnSelectZenerReverse);
            }

            if (btnReset != null && btnReset.onClick.GetPersistentEventCount() == 0)
            {
                btnReset.onClick.RemoveListener(ResetExperiment);
                btnReset.onClick.AddListener(ResetExperiment);
            }
        }

        private void UnregisterListeners()
        {
            if (sliderSupplyVoltage != null) sliderSupplyVoltage.onValueChanged.RemoveListener(OnSliderChanged);
            if (btnModePNForward != null) btnModePNForward.onClick.RemoveListener(OnSelectPNForward);
            if (btnModePNReverse != null) btnModePNReverse.onClick.RemoveListener(OnSelectPNReverse);
            if (btnModeZener != null) btnModeZener.onClick.RemoveListener(OnSelectZenerReverse);
            if (btnReset != null) btnReset.onClick.RemoveListener(ResetExperiment);
        }

        public void OnSelectPNForward() => SetMode(DiodeOperatingMode.PNForward);
        public void OnSelectPNReverse() => SetMode(DiodeOperatingMode.PNReverse);
        public void OnSelectZenerReverse() => SetMode(DiodeOperatingMode.ZenerReverse);

        public void SetMode(DiodeOperatingMode newMode)
        {
            currentMode = newMode;
            UpdateModeButtonsStyle();
            UpdateCircuitMetadata();

            // Configure Graph Scaling and Curve for the selected mode
            if (ivGraph != null)
            {
                string title;
                string xLabel;
                string yLabel;
                Vector2 xRange;
                Vector2 yRange;

                switch (currentMode)
                {
                    case DiodeOperatingMode.PNForward:
                        title = "PN JUNCTION FORWARD BIAS: I-V CHARACTERISTIC";
                        xLabel = "Diode Voltage V_D (V) →";
                        yLabel = "Forward Current I_D (mA) ↑";
                        xRange = new Vector2(0f, 0.8f);
                        yRange = new Vector2(0f, 15f);
                        break;

                    case DiodeOperatingMode.PNReverse:
                        title = "PN JUNCTION REVERSE BIAS: LEAKAGE CHARACTERISTIC";
                        xLabel = "Diode Voltage V_D (V) →";
                        yLabel = "Reverse Leakage Current I_D (µA) ↑";
                        xRange = new Vector2(-15f, 0f);
                        yRange = new Vector2(-0.015f, 0f);
                        break;

                    case DiodeOperatingMode.ZenerReverse:
                    default:
                        title = "ZENER DIODE (BZX55C5V1): REVERSE BREAKDOWN CHARACTERISTIC";
                        xLabel = "Zener Voltage V_D (V) →";
                        yLabel = "Reverse Current I_D (mA) ↑";
                        xRange = new Vector2(-6f, 0f);
                        yRange = new Vector2(-11f, 0f);
                        break;
                }

                var curve = DiodeSimulationModel.GenerateSweepCurve(currentMode, 150);
                ivGraph.ConfigureGraph(title, xLabel, yLabel, xRange, yRange, curve);
            }

            RecalculateSimulation();
        }

        public void OnSliderChanged(float val)
        {
            // Snap to 0.1 V increments
            float stepped = Mathf.Round(val * 10f) / 10f;
            currentSupplyVoltage = stepped;

            UpdateSliderDisplay(stepped);
            RecalculateSimulation();
        }

        private void UpdateSliderDisplay(float val)
        {
            if (textSupplyVoltageDisplay != null)
            {
                textSupplyVoltageDisplay.text = string.Format("{0:F2} V", val);
            }
        }

        public void ResetExperiment()
        {
            currentSupplyVoltage = 0f;
            if (sliderSupplyVoltage != null)
            {
                sliderSupplyVoltage.value = 0f;
            }
            UpdateSliderDisplay(0f);
            SetMode(DiodeOperatingMode.PNForward);
        }

        public void RecalculateSimulation()
        {
            var result = DiodeSimulationModel.Calculate(currentMode, currentSupplyVoltage);

            // 1. Update Observation Tiles
            if (textMeterSupplyVoltage != null)
            {
                textMeterSupplyVoltage.text = string.Format("DC SUPPLY VOLTAGE\n<b>{0:F2} V</b>", result.supplyVoltage);
            }

            if (textMeterDiodeVoltage != null)
            {
                string sign = result.diodeVoltage > 1e-4 ? "+" : "";
                textMeterDiodeVoltage.text = string.Format("DIODE VOLTAGE (V_D)\n<b>{0}{1:F3} V</b>", sign, result.diodeVoltage);
            }

            if (textMeterDiodeCurrent != null)
            {
                string sign = result.diodeCurrent > 1e-6 ? "+" : "";
                textMeterDiodeCurrent.text = string.Format("SERIES CURRENT (I_D)\n<b>{0}{1:F3} {2}</b>",
                    sign, result.currentDisplayValue, result.currentDisplayUnit);
            }

            if (textMeterDynamicResistance != null)
            {
                string rText;
                if (result.isHighResistance || double.IsInfinity(result.dynamicResistance) || result.dynamicResistance > 100e6)
                {
                    rText = "HIGH (> 100 MΩ)";
                }
                else if (result.dynamicResistance >= 1e6)
                {
                    rText = string.Format("{0:F2} MΩ", result.dynamicResistance / 1e6);
                }
                else if (result.dynamicResistance >= 1e3)
                {
                    rText = string.Format("{0:F1} kΩ", result.dynamicResistance / 1e3);
                }
                else
                {
                    rText = string.Format("{0:F1} Ω", result.dynamicResistance);
                }
                textMeterDynamicResistance.text = string.Format("DYNAMIC RESISTANCE (r_d)\n<b>{0}</b>", rText);
            }

            // 2. Update Graph Operating Point
            if (ivGraph != null)
            {
                Vector2 opPoint = new Vector2((float)result.diodeVoltage, (float)result.currentDisplayValue);
                string readout = string.Format("OPERATING POINT: V_D = {0:F3} V | I_D = {1:F3} {2}",
                    result.diodeVoltage, result.currentDisplayValue, result.currentDisplayUnit);
                ivGraph.SetOperatingPoint(opPoint, readout);
            }
        }

        private void UpdateModeButtonsStyle()
        {
            ApplyButtonStyle(btnModePNForward, currentMode == DiodeOperatingMode.PNForward);
            ApplyButtonStyle(btnModePNReverse, currentMode == DiodeOperatingMode.PNReverse);
            ApplyButtonStyle(btnModeZener, currentMode == DiodeOperatingMode.ZenerReverse);
        }

        private void ApplyButtonStyle(Button btn, bool isActive)
        {
            if (btn == null) return;
            var img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.color = isActive ? btnActiveBg : btnInactiveBg;
            }

            var txt = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null)
            {
                txt.color = isActive ? btnActiveText : btnInactiveText;
                txt.fontStyle = isActive ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        private void UpdateCircuitMetadata()
        {
            if (textCircuitMetadata == null) return;

            string component;
            string bias;
            string eq;

            switch (currentMode)
            {
                case DiodeOperatingMode.PNForward:
                    component = "1N4007 Silicon Diode";
                    bias = "Forward Bias (+ Anode / - Cathode)";
                    eq = "Shockley: I_D = I_S·(exp(V_D / nV_T) - 1)";
                    break;

                case DiodeOperatingMode.PNReverse:
                    component = "1N4007 Silicon Diode";
                    bias = "Reverse Bias (- Anode / + Cathode)";
                    eq = "Saturation Leakage: I_D ≈ -I_S (-7 nA)";
                    break;

                case DiodeOperatingMode.ZenerReverse:
                default:
                    component = "BZX55C5V1 Zener Diode (5.1 V)";
                    bias = "Reverse Breakdown Mode";
                    eq = "V_Z = 5.1 V, r_Z = 5 Ω, R_S = 1 kΩ";
                    break;
            }

            textCircuitMetadata.text = string.Format(
                "<b>CIRCUIT PARAMETERS & ACTIVE MODEL:</b>\n" +
                "• <b>Device:</b> {0}\n" +
                "• <b>Configuration:</b> {1}\n" +
                "• <b>Series Limiting Resistor:</b> R_S = 1000 Ω (1 kΩ)\n" +
                "• <b>Electrical Model:</b> {2}",
                component, bias, eq);
        }

        public void ConfigureReferences(
            Slider slider,
            TextMeshProUGUI sliderText,
            Button btnFwd,
            Button btnRev,
            Button btnZn,
            Button resetBtn,
            TextMeshProUGUI metadataText,
            DiodeIVGraphGraphic graph,
            TextMeshProUGUI meterVSupply,
            TextMeshProUGUI meterVDiode,
            TextMeshProUGUI meterIDiode,
            TextMeshProUGUI meterRd)
        {
            sliderSupplyVoltage = slider;
            textSupplyVoltageDisplay = sliderText;
            btnModePNForward = btnFwd;
            btnModePNReverse = btnRev;
            btnModeZener = btnZn;
            btnReset = resetBtn;
            textCircuitMetadata = metadataText;
            ivGraph = graph;
            textMeterSupplyVoltage = meterVSupply;
            textMeterDiodeVoltage = meterVDiode;
            textMeterDiodeCurrent = meterIDiode;
            textMeterDynamicResistance = meterRd;
        }
    }
}
