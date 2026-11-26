using System;
using UnityEngine;
using TMPro;

namespace ElectroLab.XR
{
    /// <summary>
    /// Interactive DC Power Supply controller for the electronics laboratory.
    /// Manages voltage regulation (0.0 to 15.0 V in 0.1 V steps), output enabling,
    /// front panel 3D button interactions, and digital readouts.
    /// </summary>
    public class XRPowerSupplyController : MonoBehaviour
    {
        [Header("State")]
        [SerializeField] [Range(0.0f, 15.0f)] private float setVoltage = 0.0f;
        [SerializeField] private bool isOutputOn = false;
        [SerializeField] private float currentLimit = 50.0f; // mA

        [Header("Display Readouts")]
        [SerializeField] private TextMeshPro textDisplay;
        [SerializeField] private MeshRenderer statusLedRenderer;
        [SerializeField] private Color ledOnColor = new Color(0.0f, 1.0f, 0.4f, 1.0f);
        [SerializeField] private Color ledOffColor = new Color(0.2f, 0.05f, 0.05f, 1.0f);

        [Header("Physical Buttons")]
        [SerializeField] private XRPhysicalButton btnPlus1V;
        [SerializeField] private XRPhysicalButton btnMinus1V;
        [SerializeField] private XRPhysicalButton btnPlus01V;
        [SerializeField] private XRPhysicalButton btnMinus01V;
        [SerializeField] private XRPhysicalButton btnToggleOutput;

        private Material ledDynamicMat;

        public float SetVoltageValue => setVoltage;
        public bool IsOutputOn => isOutputOn;
        public float CurrentLimit => currentLimit;

        public event Action<float, bool> OnPowerSupplyChanged;

        private void Awake()
        {
            if (statusLedRenderer != null)
            {
                ledDynamicMat = new Material(statusLedRenderer.sharedMaterial);
                statusLedRenderer.material = ledDynamicMat;
            }
            SubscribeButtons();
        }

        private void OnEnable()
        {
            SubscribeButtons();
        }

        private void Start()
        {
            SubscribeButtons();
            UpdateDisplay();
        }

        public void WireButtons(XRPhysicalButton p1, XRPhysicalButton m1, XRPhysicalButton p01, XRPhysicalButton m01, XRPhysicalButton toggle)
        {
            btnPlus1V = p1;
            btnMinus1V = m1;
            btnPlus01V = p01;
            btnMinus01V = m01;
            btnToggleOutput = toggle;
            SubscribeButtons();
        }

        private void SubscribeButtons()
        {
            if (btnPlus1V == null) btnPlus1V = transform.Find("Buttons_VoltageControl/Btn_Plus1V")?.GetComponent<XRPhysicalButton>();
            if (btnMinus1V == null) btnMinus1V = transform.Find("Buttons_VoltageControl/Btn_Minus1V")?.GetComponent<XRPhysicalButton>();
            if (btnPlus01V == null) btnPlus01V = transform.Find("Buttons_VoltageControl/Btn_Plus01V")?.GetComponent<XRPhysicalButton>();
            if (btnMinus01V == null) btnMinus01V = transform.Find("Buttons_VoltageControl/Btn_Minus01V")?.GetComponent<XRPhysicalButton>();
            if (btnToggleOutput == null) btnToggleOutput = transform.Find("Buttons_VoltageControl/Btn_ToggleOutput")?.GetComponent<XRPhysicalButton>();

            if (btnPlus1V != null) { btnPlus1V.onClick.RemoveAllListeners(); btnPlus1V.onClick.AddListener(() => AdjustVoltage(1.0f)); }
            if (btnMinus1V != null) { btnMinus1V.onClick.RemoveAllListeners(); btnMinus1V.onClick.AddListener(() => AdjustVoltage(-1.0f)); }
            if (btnPlus01V != null) { btnPlus01V.onClick.RemoveAllListeners(); btnPlus01V.onClick.AddListener(() => AdjustVoltage(0.1f)); }
            if (btnMinus01V != null) { btnMinus01V.onClick.RemoveAllListeners(); btnMinus01V.onClick.AddListener(() => AdjustVoltage(-0.1f)); }
            if (btnToggleOutput != null) { btnToggleOutput.onClick.RemoveAllListeners(); btnToggleOutput.onClick.AddListener(ToggleOutput); }
        }

        public void AdjustVoltage(float delta)
        {
            setVoltage = Mathf.Clamp(Mathf.Round((setVoltage + delta) * 10f) / 10f, 0.0f, 15.0f);
            UpdateDisplay();
            OnPowerSupplyChanged?.Invoke(setVoltage, isOutputOn);
        }

        public void SetVoltage(float val)
        {
            setVoltage = Mathf.Clamp(Mathf.Round(val * 10f) / 10f, 0.0f, 15.0f);
            UpdateDisplay();
            OnPowerSupplyChanged?.Invoke(setVoltage, isOutputOn);
        }

        public void ToggleOutput()
        {
            isOutputOn = !isOutputOn;
            UpdateDisplay();
            OnPowerSupplyChanged?.Invoke(setVoltage, isOutputOn);
        }

        public void SetOutput(bool enable)
        {
            if (isOutputOn != enable)
            {
                isOutputOn = enable;
                UpdateDisplay();
                OnPowerSupplyChanged?.Invoke(setVoltage, isOutputOn);
            }
        }

        public void UpdateDisplay()
        {
            if (textDisplay != null)
            {
                string statusStr = isOutputOn ? "<color=#00FFAA>OUTPUT: ON</color>" : "<color=#FF5555>OUTPUT: OFF</color>";

                textDisplay.text = string.Format(
                    "<b><size=160%>SET: <color=#00E5FF>{0:00.0} V</color></size></b>\n" +
                    "<b>{1}</b>\n" +
                    "<size=85%><color=#A0B0C0>CURRENT LIMIT: {2:F0} mA</color></size>",
                    setVoltage, statusStr, currentLimit
                );
            }

            if (ledDynamicMat != null)
            {
                Color col = isOutputOn ? ledOnColor : ledOffColor;
                if (ledDynamicMat.HasProperty("_BaseColor"))
                    ledDynamicMat.SetColor("_BaseColor", col);
                if (ledDynamicMat.HasProperty("_EmissionColor"))
                    ledDynamicMat.SetColor("_EmissionColor", isOutputOn ? col : Color.black);
            }
        }

        public void SetReferences(TextMeshPro display, MeshRenderer led)
        {
            textDisplay = display;
            statusLedRenderer = led;
            if (statusLedRenderer != null)
            {
                ledDynamicMat = new Material(statusLedRenderer.sharedMaterial);
                statusLedRenderer.material = ledDynamicMat;
            }
            UpdateDisplay();
        }
    }
}
