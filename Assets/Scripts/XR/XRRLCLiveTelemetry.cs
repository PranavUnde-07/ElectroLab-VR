using System;
using UnityEngine;
using TMPro;

namespace ElectroLab.XR
{
    /// <summary>
    /// Live telemetry dashboard mounted on the RLC workstation world-space DisplayBoard.
    /// Replaces dense paragraph text with large, high-contrast engineering tiles readable from the bench.
    /// </summary>
    public class XRRLCLiveTelemetry : MonoBehaviour
    {
        [Header("Telemetry Tiles")]
        [SerializeField] private TextMeshProUGUI textStatusBadge;
        [SerializeField] private TextMeshProUGUI textFrequency;
        [SerializeField] private TextMeshProUGUI textResonantFrequency;
        [SerializeField] private TextMeshProUGUI textImpedance;
        [SerializeField] private TextMeshProUGUI textRmsCurrent;
        [SerializeField] private TextMeshProUGUI textPhaseAngle;
        [SerializeField] private TextMeshProUGUI textCapacitorVoltage;

        public void BindComponents(
            TextMeshProUGUI status,
            TextMeshProUGUI freq,
            TextMeshProUGUI resFreq,
            TextMeshProUGUI z,
            TextMeshProUGUI iRms,
            TextMeshProUGUI phase,
            TextMeshProUGUI capV)
        {
            textStatusBadge = status;
            textFrequency = freq;
            textResonantFrequency = resFreq;
            textImpedance = z;
            textRmsCurrent = iRms;
            textPhaseAngle = phase;
            textCapacitorVoltage = capV;
        }

        public void UpdateTelemetry(
            double freq,
            double resFreq,
            double impedance,
            double currentMa,
            double phaseDeg,
            double capRmsV,
            double capPeakV,
            string circuitState)
        {
            if (textStatusBadge != null)
            {
                if (circuitState == "MEASURING")
                {
                    bool isRes = Math.Abs(freq - resFreq) < 50.0;
                    string resBadge = isRes ? " [AT RESONANCE]" : "";
                    textStatusBadge.text = string.Format("<color=#00FFAA>● CIRCUIT ACTIVE (MEASURING){0}</color>", resBadge);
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

            if (textFrequency != null)
            {
                if (freq >= 1000.0)
                    textFrequency.text = string.Format("{0:F2} kHz ({1:F0} Hz)", freq / 1000.0, freq);
                else
                    textFrequency.text = string.Format("{0:F1} Hz", freq);
            }

            if (textResonantFrequency != null)
            {
                textResonantFrequency.text = string.Format("{0:F1} Hz ({1:F2} kHz)", resFreq, resFreq / 1000.0);
            }

            if (textImpedance != null)
            {
                if (circuitState == "MEASURING")
                    textImpedance.text = string.Format("{0:F1} Ω", impedance);
                else
                    textImpedance.text = "--- Ω";
            }

            if (textRmsCurrent != null)
            {
                if (circuitState == "MEASURING")
                    textRmsCurrent.text = string.Format("{0:F2} mA", currentMa);
                else
                    textRmsCurrent.text = "0.00 mA";
            }

            if (textPhaseAngle != null)
            {
                if (circuitState == "MEASURING")
                {
                    string phaseType = Math.Abs(phaseDeg) < 2.0 ? "IN PHASE" : (phaseDeg < 0 ? "CAPACITIVE" : "INDUCTIVE");
                    textPhaseAngle.text = string.Format("{0:F1}° ({1})", phaseDeg, phaseType);
                }
                else
                    textPhaseAngle.text = "---°";
            }

            if (textCapacitorVoltage != null)
            {
                if (circuitState == "MEASURING")
                    textCapacitorVoltage.text = string.Format("{0:F2} Vrms ({1:F2} Vpk)", capRmsV, capPeakV);
                else
                    textCapacitorVoltage.text = "0.00 Vrms (0.00 Vpk)";
            }
        }
    }
}
