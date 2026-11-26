using System;
using UnityEngine;
using TMPro;

namespace ElectroLab.XR
{
    public enum InstrumentType
    {
        Ammeter,
        Voltmeter
    }

    /// <summary>
    /// Physical instrument digital display screen for the bench Ammeter and Voltmeter.
    /// Renders high-contrast technical readouts, measurement units, and circuit status banners.
    /// </summary>
    public class XRInstrumentDisplay : MonoBehaviour
    {
        [Header("Instrument Identity")]
        [SerializeField] private InstrumentType instrumentType = InstrumentType.Voltmeter;
        [SerializeField] private TextMeshPro textValue;
        [SerializeField] private TextMeshPro textStatus;

        [Header("Colors")]
        [SerializeField] private Color activeColor = new Color(0.0f, 1.0f, 0.4f, 1.0f);     // Emerald green
        [SerializeField] private Color offColor = new Color(0.6f, 0.7f, 0.8f, 0.6f);         // Dim slate
        [SerializeField] private Color warningColor = new Color(1.0f, 0.7f, 0.0f, 1.0f);     // Amber

        private void Start()
        {
            ShowOffState();
        }

        public void DisplayMeasurement(double value, string unit, string statusText = "MEASURING")
        {
            if (textValue != null)
            {
                textValue.color = activeColor;
                if (instrumentType == InstrumentType.Ammeter)
                {
                    // Clean formatting for AC and DC current
                    if (unit == "mA" && Math.Abs(value) >= 10.0)
                    {
                        textValue.text = string.Format("{0:F2} {1}", value, unit);
                    }
                    else
                    {
                        string sign = value > 0 ? "+" : "";
                        textValue.text = string.Format("{0}{1:F3} {2}", sign, value, unit);
                    }
                }
                else
                {
                    string sign = value > 0 ? "+" : "";
                    textValue.text = string.Format("{0}{1:F3} V", sign, value);
                }
            }

            if (textStatus != null)
            {
                textStatus.color = activeColor;
                textStatus.text = statusText;
            }
        }

        public void ShowOpenCircuit(string reason = "OPEN CIRCUIT")
        {
            if (textValue != null)
            {
                textValue.color = warningColor;
                textValue.text = (instrumentType == InstrumentType.Ammeter) ? "0.000 mA" : "0.000 V";
            }

            if (textStatus != null)
            {
                textStatus.color = warningColor;
                textStatus.text = string.IsNullOrEmpty(reason) ? "OPEN CIRCUIT" : reason;
            }
        }

        public void ShowOffState(string message = "OUTPUT DISABLED")
        {
            if (textValue != null)
            {
                textValue.color = offColor;
                textValue.text = (instrumentType == InstrumentType.Ammeter) ? "0.000 mA" : "0.000 V";
            }

            if (textStatus != null)
            {
                textStatus.color = offColor;
                textStatus.text = string.IsNullOrEmpty(message) ? "OUTPUT DISABLED" : message;
            }
        }

        public void SetReferences(InstrumentType type, TextMeshPro valText, TextMeshPro statText)
        {
            instrumentType = type;
            textValue = valText;
            textStatus = statText;
            ShowOffState();
        }
    }
}
