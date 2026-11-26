using System;
using UnityEngine;
using TMPro;
using ElectroLab.Simulation;

namespace ElectroLab.XR
{
    /// <summary>
    /// Compact hands-on practical guide mounted on the world-space workstation display board.
    /// Tracks student progress through the 10-step diode experiment procedure and provides interactive hints.
    /// </summary>
    public class XRDiodePracticalGuide : MonoBehaviour
    {
        [Header("Text Display")]
        [SerializeField] private TextMeshProUGUI textGuideContent;

        // Progress milestones
        private bool isSupplyConnected = false;
        private bool isAmmeterConnected = false;
        private bool isVoltmeterConnected = false;
        private bool isOutputOn = false;
        private float currentVoltage = 0f;
        private DiodeOperatingMode currentMode = DiodeOperatingMode.PNForward;
        private bool hasObservedPnFwd = false;
        private bool hasObservedPnRev = false;
        private bool hasObservedZener = false;

        public void NotifyCircuitState(
            bool supplyConn,
            bool ammeterConn,
            bool voltmeterConn,
            bool outputOn,
            float voltage,
            DiodeOperatingMode mode)
        {
            isSupplyConnected = supplyConn;
            isAmmeterConnected = ammeterConn;
            isVoltmeterConnected = voltmeterConn;
            isOutputOn = outputOn;
            currentVoltage = voltage;
            currentMode = mode;

            if (isOutputOn && isSupplyConnected && isAmmeterConnected && isVoltmeterConnected)
            {
                if (mode == DiodeOperatingMode.PNForward && voltage >= 1.0f) hasObservedPnFwd = true;
                if (mode == DiodeOperatingMode.PNReverse && voltage >= 1.0f) hasObservedPnRev = true;
                if (mode == DiodeOperatingMode.ZenerReverse && voltage >= 5.0f) hasObservedZener = true;
            }

            UpdateGuideText();
        }

        public void UpdateGuideText()
        {
            if (textGuideContent == null) return;

            string Step(int num, string desc, bool done)
            {
                string icon = done ? "<color=#00FFAA>[DONE]</color>" : "<color=#888888>[   ]</color>";
                string color = done ? "<color=#D0FFEA>" : "<color=#CCCCCC>";
                return string.Format("{0} {1}<b>Step {2}:</b> {3}</color>", icon, color, num, desc);
            }

            bool allConnected = isSupplyConnected && isAmmeterConnected && isVoltmeterConnected;

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("<b><size=22><color=#00E5FF>DIODE EXPERIMENT PROCEDURE</color></size></b>\n");

            sb.AppendLine(Step(1, "Inspect 1N4007 PN & BZX55C5V1 Zener apparatus", true));
            sb.AppendLine(Step(2, "Keep Power Supply OUTPUT turned OFF", !isOutputOn));
            sb.AppendLine(Step(3, "Connect Power Supply leads (+ to VIN+, - to VIN-)", isSupplyConnected));
            sb.AppendLine(Step(4, "Connect Ammeter in series (+ to I_IN, COM to I_OUT)", isAmmeterConnected));
            sb.AppendLine(Step(5, "Connect Voltmeter across diode (+ to TP1, COM to TP2)", isVoltmeterConnected));
            sb.AppendLine(Step(6, "Select PN FORWARD BIAS on circuit board", currentMode == DiodeOperatingMode.PNForward));
            sb.AppendLine(Step(7, "Turn ON supply output & adjust voltage [0.0 - 15.0V]", isOutputOn && allConnected));
            sb.AppendLine(Step(8, "Observe knee voltage (≈0.62V) & exponential I-V curve", hasObservedPnFwd));
            sb.AppendLine(Step(9, "Test PN REVERSE (leakage) & ZENER (≈5.1V breakdown)", hasObservedPnRev || hasObservedZener));
            sb.AppendLine(Step(10, "Turn OFF supply before reconfiguring wiring", true));

            textGuideContent.text = sb.ToString();
        }

        public void SetTextComponent(TextMeshProUGUI tmp)
        {
            textGuideContent = tmp;
            UpdateGuideText();
        }
    }
}
