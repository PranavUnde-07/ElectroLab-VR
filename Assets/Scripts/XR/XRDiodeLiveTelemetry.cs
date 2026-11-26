using System;
using UnityEngine;
using TMPro;

namespace ElectroLab.XR
{
    /// <summary>
    /// Live telemetry dashboard mounted on the Diode workstation world-space DisplayBoard.
    /// Replaces dense paragraph text with large, high-contrast engineering tiles readable from the bench.
    /// </summary>
    public class XRDiodeLiveTelemetry : MonoBehaviour
    {
        [Header("Telemetry Tiles")]
        [SerializeField] private TextMeshProUGUI textStatusBadge;
        [SerializeField] private TextMeshProUGUI textMode;
        [SerializeField] private TextMeshProUGUI textSupplyVoltage;
        [SerializeField] private TextMeshProUGUI textDiodeVoltage;
        [SerializeField] private TextMeshProUGUI textDiodeCurrent;
        [SerializeField] private TextMeshProUGUI textDynamicResistance;

        public void BindComponents(
            TextMeshProUGUI status,
            TextMeshProUGUI mode,
            TextMeshProUGUI supplyV,
            TextMeshProUGUI diodeV,
            TextMeshProUGUI diodeI,
            TextMeshProUGUI rDyn)
        {
            textStatusBadge = status;
            textMode = mode;
            textSupplyVoltage = supplyV;
            textDiodeVoltage = diodeV;
            textDiodeCurrent = diodeI;
            textDynamicResistance = rDyn;
        }

        public void UpdateTelemetry(
            string modeName,
            double supplyV,
            double diodeV,
            double diodeI,
            string currentUnit,
            double dynamicR,
            bool isHighR,
            string circuitState)
        {
            if (textStatusBadge != null)
            {
                if (circuitState == "MEASURING")
                {
                    textStatusBadge.text = "<color=#00FFAA>● CIRCUIT ACTIVE (MEASURING)</color>";
                }
                else if (circuitState == "OUTPUT DISABLED")
                {
                    textStatusBadge.text = "<color=#FF5555>■ OUTPUT DISABLED (STANDBY)</color>";
                }
                else
                {
                    textStatusBadge.text = "<color=#FFB300>▲ OPEN CIRCUIT (LEADS REQUIRED)</color>";
                }
            }

            if (textMode != null)
            {
                textMode.text = modeName;
            }

            if (textSupplyVoltage != null)
            {
                textSupplyVoltage.text = string.Format("{0:00.00} V", supplyV);
            }

            if (textDiodeVoltage != null)
            {
                string sign = diodeV >= 0 ? "+" : "";
                textDiodeVoltage.text = string.Format("{0}{1:F3} V", sign, diodeV);
            }

            if (textDiodeCurrent != null)
            {
                string sign = diodeI >= 0 ? "+" : "";
                textDiodeCurrent.text = string.Format("{0}{1:F3} {2}", sign, diodeI, currentUnit);
            }

            if (textDynamicResistance != null)
            {
                if (isHighR || dynamicR > 100000000.0)
                {
                    textDynamicResistance.text = "HIGH (> 100 MΩ)";
                }
                else if (dynamicR >= 1000.0)
                {
                    textDynamicResistance.text = string.Format("{0:F2} kΩ", dynamicR / 1000.0);
                }
                else
                {
                    textDynamicResistance.text = string.Format("{0:F1} Ω", dynamicR);
                }
            }
        }
    }
}
