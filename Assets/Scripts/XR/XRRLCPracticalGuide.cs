using System;
using UnityEngine;
using TMPro;

namespace ElectroLab.XR
{
    /// <summary>
    /// Compact hands-on practical guide mounted on the world-space RLCStation DisplayBoard.
    /// Tracks student progress through the 12-step R-L-C resonance experiment procedure.
    /// </summary>
    public class XRRLCPracticalGuide : MonoBehaviour
    {
        [Header("Text Display")]
        [SerializeField] private TextMeshProUGUI textGuideContent;

        // Progress milestones
        private bool isCoreLoopConnected = false;
        private bool isCh1Connected = false;
        private bool isCh2Connected = false;
        private bool isOutputOn = false;
        private double frequency = 1000.0;
        private bool hasObservedBelowResonance = false;
        private bool hasObservedAtResonance = false;
        private bool hasObservedAboveResonance = false;

        public void NotifyExperimentState(
            bool coreValid,
            bool ch1Valid,
            bool ch2Valid,
            bool outputOn,
            double freq)
        {
            isCoreLoopConnected = coreValid;
            isCh1Connected = ch1Valid;
            isCh2Connected = ch2Valid;
            isOutputOn = outputOn;
            frequency = freq;

            if (isCoreLoopConnected && isOutputOn)
            {
                if (freq <= 1500.0) hasObservedBelowResonance = true;
                if (Math.Abs(freq - 3063.0) <= 150.0) hasObservedAtResonance = true;
                if (freq >= 6000.0) hasObservedAboveResonance = true;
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

            bool allWiringDone = isCoreLoopConnected && isCh1Connected && isCh2Connected;

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("<b><size=20><color=#00E5FF>R-L-C SERIES PRACTICAL PROCEDURE</color></size></b>\n");

            sb.AppendLine(Step(1, "Inspect R (100Ω), L (27mH), C (0.1µF) & instruments", true));
            sb.AppendLine(Step(2, "Keep Function Generator OUTPUT turned OFF", !isOutputOn));
            sb.AppendLine(Step(3, "Connect Gen (+) to RLC Board AC IN (+)", isCoreLoopConnected));
            sb.AppendLine(Step(4, "Connect Board Return -> AC Meter (+) -> Gen (-)", isCoreLoopConnected));
            sb.AppendLine(Step(5, "Connect Scope CH1 to Board Vin & CH2 to Cap Vc", isCh1Connected && isCh2Connected));
            sb.AppendLine(Step(6, "Verify series loop & oscilloscope probe pairs", allWiringDone));
            sb.AppendLine(Step(7, "Switch Function Generator OUTPUT ON", isOutputOn && isCoreLoopConnected));
            sb.AppendLine(Step(8, "Start below resonance (e.g., 1000 Hz, capacitive)", hasObservedBelowResonance));
            sb.AppendLine(Step(9, "Tune toward ~3063 Hz: observe maximum current peak", hasObservedAtResonance));
            sb.AppendLine(Step(10, "Observe zero phase angle & high capacitor voltage (Vc)", hasObservedAtResonance && isCh2Connected));
            sb.AppendLine(Step(11, "Tune above resonance (>6 kHz, inductive, current drops)", hasObservedAboveResonance));
            sb.AppendLine(Step(12, "Switch OFF generator output before disconnecting", true));

            textGuideContent.text = sb.ToString();
        }

        public void SetTextComponent(TextMeshProUGUI tmp)
        {
            textGuideContent = tmp;
            UpdateGuideText();
        }
    }
}
