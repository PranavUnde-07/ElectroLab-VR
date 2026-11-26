using System;
using UnityEngine;
using TMPro;
using ElectroLab.Simulation;

namespace ElectroLab.XR
{
    /// <summary>
    /// Interactive selector switch and mode controller on the Diode Circuit Board.
    /// Manages switching between PN Forward Bias, PN Reverse Bias, and Zener Reverse Breakdown,
    /// driving the physical lever angle, status LEDs, and board labels.
    /// </summary>
    public class XRDiodeBoardSelector : MonoBehaviour
    {
        [Header("State")]
        [SerializeField] private DiodeOperatingMode currentMode = DiodeOperatingMode.PNForward;

        [Header("Physical Visuals")]
        [SerializeField] private Transform switchLever;
        [SerializeField] private TextMeshPro labelModeText;
        [SerializeField] private MeshRenderer ledPN;
        [SerializeField] private MeshRenderer ledZener;

        [Header("Colors")]
        [SerializeField] private Color activeLedColor = new Color(0.0f, 1.0f, 0.4f, 1.0f);
        [SerializeField] private Color zenerLedColor = new Color(0.0f, 0.8f, 1.0f, 1.0f);
        [SerializeField] private Color inactiveLedColor = new Color(0.1f, 0.1f, 0.1f, 1.0f);

        [Header("Physical Buttons")]
        [SerializeField] private XRPhysicalButton btnPNForward;
        [SerializeField] private XRPhysicalButton btnPNReverse;
        [SerializeField] private XRPhysicalButton btnZener;

        private Material matLedPN;
        private Material matLedZener;

        public DiodeOperatingMode CurrentMode => currentMode;

        public event Action<DiodeOperatingMode> OnModeChanged;

        private void Awake()
        {
            if (ledPN != null)
            {
                matLedPN = new Material(ledPN.sharedMaterial);
                ledPN.material = matLedPN;
            }

            if (ledZener != null)
            {
                matLedZener = new Material(ledZener.sharedMaterial);
                ledZener.material = matLedZener;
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
            UpdateVisuals();
        }

        public void WireButtons(XRPhysicalButton fwd, XRPhysicalButton rev, XRPhysicalButton zen)
        {
            btnPNForward = fwd;
            btnPNReverse = rev;
            btnZener = zen;
            SubscribeButtons();
        }

        private void SubscribeButtons()
        {
            if (btnPNForward == null) btnPNForward = transform.Find("Buttons_DiodeSelect/Btn_PN_Fwd")?.GetComponent<XRPhysicalButton>();
            if (btnPNReverse == null) btnPNReverse = transform.Find("Buttons_DiodeSelect/Btn_PN_Rev")?.GetComponent<XRPhysicalButton>();
            if (btnZener == null) btnZener = transform.Find("Buttons_DiodeSelect/Btn_Zener")?.GetComponent<XRPhysicalButton>();

            if (btnPNForward != null) { btnPNForward.onClick.RemoveAllListeners(); btnPNForward.onClick.AddListener(() => SetMode(DiodeOperatingMode.PNForward)); }
            if (btnPNReverse != null) { btnPNReverse.onClick.RemoveAllListeners(); btnPNReverse.onClick.AddListener(() => SetMode(DiodeOperatingMode.PNReverse)); }
            if (btnZener != null) { btnZener.onClick.RemoveAllListeners(); btnZener.onClick.AddListener(() => SetMode(DiodeOperatingMode.ZenerReverse)); }
        }

        public void SetMode(DiodeOperatingMode newMode)
        {
            currentMode = newMode;
            UpdateVisuals();
            OnModeChanged?.Invoke(currentMode);
        }

        public void CycleMode()
        {
            int next = ((int)currentMode + 1) % 3;
            SetMode((DiodeOperatingMode)next);
        }

        public void UpdateVisuals()
        {
            // Update switch lever tilt angle
            if (switchLever != null)
            {
                float zAngle = 0.0f;
                switch (currentMode)
                {
                    case DiodeOperatingMode.PNForward:
                        zAngle = -25.0f;
                        break;
                    case DiodeOperatingMode.PNReverse:
                        zAngle = 0.0f;
                        break;
                    case DiodeOperatingMode.ZenerReverse:
                        zAngle = 25.0f;
                        break;
                }
                switchLever.localRotation = Quaternion.Euler(0f, 0f, zAngle);
            }

            // Update text label
            if (labelModeText != null)
            {
                string desc = "";
                switch (currentMode)
                {
                    case DiodeOperatingMode.PNForward:
                        desc = "<color=#00FFAA>ACTIVE: PN FWD</color>";
                        break;
                    case DiodeOperatingMode.PNReverse:
                        desc = "<color=#FFAA00>ACTIVE: PN REV</color>";
                        break;
                    case DiodeOperatingMode.ZenerReverse:
                        desc = "<color=#00E5FF>ACTIVE: ZENER REV</color>";
                        break;
                }
                labelModeText.text = desc;
            }

            // Update status LEDs
            if (matLedPN != null)
            {
                bool isPn = currentMode == DiodeOperatingMode.PNForward || currentMode == DiodeOperatingMode.PNReverse;
                Color col = isPn ? (currentMode == DiodeOperatingMode.PNForward ? activeLedColor : new Color(1.0f, 0.6f, 0.0f)) : inactiveLedColor;
                if (matLedPN.HasProperty("_BaseColor")) matLedPN.SetColor("_BaseColor", col);
                if (matLedPN.HasProperty("_EmissionColor")) matLedPN.SetColor("_EmissionColor", isPn ? col : Color.black);
            }

            if (matLedZener != null)
            {
                bool isZener = currentMode == DiodeOperatingMode.ZenerReverse;
                Color col = isZener ? zenerLedColor : inactiveLedColor;
                if (matLedZener.HasProperty("_BaseColor")) matLedZener.SetColor("_BaseColor", col);
                if (matLedZener.HasProperty("_EmissionColor")) matLedZener.SetColor("_EmissionColor", isZener ? col : Color.black);
            }
        }

        public void SetReferences(Transform lever, TextMeshPro label, MeshRenderer lPN, MeshRenderer lZener)
        {
            switchLever = lever;
            labelModeText = label;
            ledPN = lPN;
            ledZener = lZener;

            if (ledPN != null)
            {
                matLedPN = new Material(ledPN.sharedMaterial);
                ledPN.material = matLedPN;
            }

            if (ledZener != null)
            {
                matLedZener = new Material(ledZener.sharedMaterial);
                ledZener.material = matLedZener;
            }

            UpdateVisuals();
        }
    }
}
