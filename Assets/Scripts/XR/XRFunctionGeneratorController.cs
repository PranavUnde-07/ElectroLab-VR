using System;
using UnityEngine;
using TMPro;

namespace ElectroLab.XR
{
    /// <summary>
    /// Tactile XR controller for the benchtop Function Generator.
    /// Manages AC frequency adjustment (100 Hz to 10 kHz), peak voltage amplitude (0 to 10 Vpk),
    /// output toggle, emissive status LED, and 3D TextMesh Pro front-panel display.
    /// </summary>
    public class XRFunctionGeneratorController : MonoBehaviour
    {
        [Header("Generator State")]
        [SerializeField] private double frequency = 1000.0;    // 1000 Hz default
        [SerializeField] private double peakVoltage = 5.0;     // 5.0 V peak default
        [SerializeField] private bool isOutputOn = false;

        [Header("Physical Adjustment Buttons")]
        [SerializeField] private XRPhysicalButton btnPlus500Hz;
        [SerializeField] private XRPhysicalButton btnMinus500Hz;
        [SerializeField] private XRPhysicalButton btnPlus100Hz;
        [SerializeField] private XRPhysicalButton btnMinus100Hz;
        [SerializeField] private XRPhysicalButton btnPlus10Hz;
        [SerializeField] private XRPhysicalButton btnMinus10Hz;
        [SerializeField] private XRPhysicalButton btnPlus1V;
        [SerializeField] private XRPhysicalButton btnMinus1V;
        [SerializeField] private XRPhysicalButton btnPlus01V;
        [SerializeField] private XRPhysicalButton btnMinus01V;
        [SerializeField] private XRPhysicalButton btnToggleOutput;

        [Header("Visual Feedback")]
        [SerializeField] private TextMeshPro textDisplay;
        [SerializeField] private MeshRenderer outputLedRenderer;
        [SerializeField] private Color ledOnColor = new Color(0.0f, 1.0f, 0.4f, 1.0f);
        [SerializeField] private Color ledOffColor = new Color(0.8f, 0.1f, 0.1f, 1.0f);

        private Material dynamicLedMat;

        public double Frequency => frequency;
        public double PeakVoltage => peakVoltage;
        public double RmsVoltage => peakVoltage / Math.Sqrt(2.0);
        public bool IsOutputOn => isOutputOn;

        public event Action<double, double, bool> OnGeneratorChanged;

        private void Awake()
        {
            if (outputLedRenderer != null)
            {
                dynamicLedMat = new Material(outputLedRenderer.sharedMaterial);
                outputLedRenderer.material = dynamicLedMat;
            }

            ResolveBindings();
        }

        private void Start()
        {
            SubscribeButtons();
            UpdateVisuals();
        }

        private void OnEnable()
        {
            SubscribeButtons();
        }

        public void ResolveBindings()
        {
            if (textDisplay == null)
            {
                textDisplay = transform.Find("Text_GeneratorReadout")?.GetComponent<TextMeshPro>();
                if (textDisplay == null)
                {
                    var dispWin = transform.Find("DisplayWindow");
                    if (dispWin != null)
                        textDisplay = dispWin.GetComponentInChildren<TextMeshPro>();
                }
            }

            var btnRoot = transform.Find("Buttons_GeneratorControl") ?? transform;

            if (btnToggleOutput == null) btnToggleOutput = btnRoot.Find("Btn_ToggleOutput")?.GetComponent<XRPhysicalButton>();
            if (btnPlus500Hz == null) btnPlus500Hz = btnRoot.Find("Btn_Plus500Hz")?.GetComponent<XRPhysicalButton>();
            if (btnMinus500Hz == null) btnMinus500Hz = btnRoot.Find("Btn_Minus500Hz")?.GetComponent<XRPhysicalButton>();
            if (btnPlus100Hz == null) btnPlus100Hz = btnRoot.Find("Btn_Plus100Hz")?.GetComponent<XRPhysicalButton>();
            if (btnMinus100Hz == null) btnMinus100Hz = btnRoot.Find("Btn_Minus100Hz")?.GetComponent<XRPhysicalButton>();
            if (btnPlus10Hz == null) btnPlus10Hz = btnRoot.Find("Btn_Plus10Hz")?.GetComponent<XRPhysicalButton>();
            if (btnMinus10Hz == null) btnMinus10Hz = btnRoot.Find("Btn_Minus10Hz")?.GetComponent<XRPhysicalButton>();
            if (btnPlus1V == null) btnPlus1V = btnRoot.Find("Btn_Plus1V")?.GetComponent<XRPhysicalButton>();
            if (btnMinus1V == null) btnMinus1V = btnRoot.Find("Btn_Minus1V")?.GetComponent<XRPhysicalButton>();
            if (btnPlus01V == null) btnPlus01V = btnRoot.Find("Btn_Plus01V")?.GetComponent<XRPhysicalButton>();
            if (btnMinus01V == null) btnMinus01V = btnRoot.Find("Btn_Minus01V")?.GetComponent<XRPhysicalButton>();
        }

        public void SubscribeButtons()
        {
            ResolveBindings();

            if (btnToggleOutput != null) { btnToggleOutput.onClick.RemoveAllListeners(); btnToggleOutput.onClick.AddListener(ToggleOutput); }
            if (btnPlus500Hz != null) { btnPlus500Hz.onClick.RemoveAllListeners(); btnPlus500Hz.onClick.AddListener(() => AdjustFrequency(500.0)); }
            if (btnMinus500Hz != null) { btnMinus500Hz.onClick.RemoveAllListeners(); btnMinus500Hz.onClick.AddListener(() => AdjustFrequency(-500.0)); }
            if (btnPlus100Hz != null) { btnPlus100Hz.onClick.RemoveAllListeners(); btnPlus100Hz.onClick.AddListener(() => AdjustFrequency(100.0)); }
            if (btnMinus100Hz != null) { btnMinus100Hz.onClick.RemoveAllListeners(); btnMinus100Hz.onClick.AddListener(() => AdjustFrequency(-100.0)); }
            if (btnPlus10Hz != null) { btnPlus10Hz.onClick.RemoveAllListeners(); btnPlus10Hz.onClick.AddListener(() => AdjustFrequency(10.0)); }
            if (btnMinus10Hz != null) { btnMinus10Hz.onClick.RemoveAllListeners(); btnMinus10Hz.onClick.AddListener(() => AdjustFrequency(-10.0)); }

            if (btnPlus1V != null) { btnPlus1V.onClick.RemoveAllListeners(); btnPlus1V.onClick.AddListener(() => AdjustPeakVoltage(1.0)); }
            if (btnMinus1V != null) { btnMinus1V.onClick.RemoveAllListeners(); btnMinus1V.onClick.AddListener(() => AdjustPeakVoltage(-1.0)); }
            if (btnPlus01V != null) { btnPlus01V.onClick.RemoveAllListeners(); btnPlus01V.onClick.AddListener(() => AdjustPeakVoltage(0.1)); }
            if (btnMinus01V != null) { btnMinus01V.onClick.RemoveAllListeners(); btnMinus01V.onClick.AddListener(() => AdjustPeakVoltage(-0.1)); }
        }

        public void AdjustFrequency(double delta)
        {
            SetFrequency(frequency + delta);
        }

        public void SetFrequency(double newFreq)
        {
            frequency = Math.Round(Math.Clamp(newFreq, 100.0, 10000.0), 1);
            UpdateVisuals();
            OnGeneratorChanged?.Invoke(frequency, peakVoltage, isOutputOn);
        }

        public void AdjustPeakVoltage(double delta)
        {
            SetPeakVoltage(peakVoltage + delta);
        }

        public void SetPeakVoltage(double newVolt)
        {
            peakVoltage = Math.Round(Math.Clamp(newVolt, 0.0, 10.0), 2);
            UpdateVisuals();
            OnGeneratorChanged?.Invoke(frequency, peakVoltage, isOutputOn);
        }

        public void ToggleOutput()
        {
            SetOutput(!isOutputOn);
        }

        public void SetOutput(bool enable)
        {
            isOutputOn = enable;
            UpdateVisuals();
            OnGeneratorChanged?.Invoke(frequency, peakVoltage, isOutputOn);
        }

        private void UpdateVisuals()
        {
            if (textDisplay != null)
            {
                string freqStr = frequency >= 1000.0
                    ? string.Format("{0:F2} kHz", frequency / 1000.0)
                    : string.Format("{0:F0} Hz", frequency);

                string stateTag = isOutputOn
                    ? "<color=#00FFAA>OUTPUT: ON</color>"
                    : "<color=#FF5555>OUTPUT: OFF</color>";

                textDisplay.text = string.Format(
                    "<b>FREQ: <color=#00E5FF>{0}</color></b>\n" +
                    "<b>AMP:  <color=#FFE500>{1:F2} Vpk</color></b>\n" +
                    "<b>RMS:  <color=#FFFFFF>{2:F2} V</color></b>\n" +
                    "<b>{3}</b>",
                    freqStr,
                    peakVoltage,
                    RmsVoltage,
                    stateTag
                );
            }

            if (dynamicLedMat != null)
            {
                Color c = isOutputOn ? ledOnColor : ledOffColor;
                if (dynamicLedMat.HasProperty("_BaseColor")) dynamicLedMat.SetColor("_BaseColor", c);
                if (dynamicLedMat.HasProperty("_EmissionColor")) dynamicLedMat.SetColor("_EmissionColor", c * (isOutputOn ? 1.5f : 0.2f));
            }
        }

        public void SetReferences(TextMeshPro display, MeshRenderer led)
        {
            textDisplay = display;
            outputLedRenderer = led;
            if (outputLedRenderer != null)
            {
                dynamicLedMat = new Material(outputLedRenderer.sharedMaterial);
                outputLedRenderer.material = dynamicLedMat;
            }
            UpdateVisuals();
        }
    }
}
