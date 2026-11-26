using System;
using UnityEngine;
using UnityEngine.UI;

namespace ElectroLab.UI
{
    /// <summary>
    /// Shared UI controller and navigation state manager for ElectroLab.
    /// Manages transition between Home, Experiment Information, and Simulation Workspaces.
    /// </summary>
    public class ElectroLabUIController : MonoBehaviour
    {
        public enum UIState
        {
            Home,
            DiodeInfo,
            DiodeWorkspace,
            RLCInfo,
            RLCWorkspace
        }

        [Header("UI Panels")]
        [SerializeField] private GameObject panelHome;
        [SerializeField] private GameObject panelDiodeInfo;
        [SerializeField] private GameObject panelDiodeWorkspace;
        [SerializeField] private GameObject panelRLCInfo;
        [SerializeField] private GameObject panelRLCWorkspace;

        [Header("Modular Workspace Content Containers")]
        [SerializeField] private GameObject simulationContentDiode;
        [SerializeField] private GameObject simulationContentRLC;

        [Header("State")]
        [SerializeField] private UIState currentState = UIState.Home;

        public UIState CurrentState => currentState;
        public GameObject SimulationContentDiode => simulationContentDiode;
        public GameObject SimulationContentRLC => simulationContentRLC;

        private void Awake()
        {
            // Start in predictable home state
            SetState(UIState.Home);
        }

        private void Start()
        {
            AutoWireButtons();
        }

        /// <summary>
        /// Transitions the interface to the specified state, ensuring only the target panel is active.
        /// </summary>
        public void SetState(UIState newState)
        {
            currentState = newState;

            if (panelHome != null) panelHome.SetActive(newState == UIState.Home);
            if (panelDiodeInfo != null) panelDiodeInfo.SetActive(newState == UIState.DiodeInfo);
            if (panelDiodeWorkspace != null) panelDiodeWorkspace.SetActive(newState == UIState.DiodeWorkspace);
            if (panelRLCInfo != null) panelRLCInfo.SetActive(newState == UIState.RLCInfo);
            if (panelRLCWorkspace != null) panelRLCWorkspace.SetActive(newState == UIState.RLCWorkspace);
        }

        public void ShowHome()
        {
            SetState(UIState.Home);
        }

        public void ShowDiodeInfo()
        {
            SetState(UIState.DiodeInfo);
        }

        public void ShowDiodeWorkspace()
        {
            SetState(UIState.DiodeWorkspace);
        }

        public void ShowRLCInfo()
        {
            SetState(UIState.RLCInfo);
        }

        public void ShowRLCWorkspace()
        {
            SetState(UIState.RLCWorkspace);
        }

        /// <summary>
        /// Context-aware back navigation.
        /// Workspaces return to their respective Info panels; Info panels return to Home.
        /// </summary>
        public void OnBackClicked()
        {
            switch (currentState)
            {
                case UIState.DiodeWorkspace:
                    ShowDiodeInfo();
                    break;
                case UIState.RLCWorkspace:
                    ShowRLCInfo();
                    break;
                case UIState.DiodeInfo:
                case UIState.RLCInfo:
                default:
                    ShowHome();
                    break;
            }
        }

        /// <summary>
        /// Safely auto-wires UI buttons across child panels by name convention to guarantee
        /// reliable execution in Play mode without requiring fragile manual links.
        /// </summary>
        private void AutoWireButtons()
        {
            // Home Panel Buttons
            if (panelHome != null)
            {
                WireButton(panelHome, "Btn_SelectDiode", ShowDiodeInfo);
                WireButton(panelHome, "Btn_SelectRLC", ShowRLCInfo);
            }

            // Diode Info Buttons
            if (panelDiodeInfo != null)
            {
                WireButton(panelDiodeInfo, "Btn_EnterWorkspace", ShowDiodeWorkspace);
                WireButton(panelDiodeInfo, "Btn_BackHome", ShowHome);
            }

            // Diode Workspace Buttons
            if (panelDiodeWorkspace != null)
            {
                WireButton(panelDiodeWorkspace, "Btn_Back", ShowDiodeInfo);
                WireButton(panelDiodeWorkspace, "Btn_Home", ShowHome);
            }

            // RLC Info Buttons
            if (panelRLCInfo != null)
            {
                WireButton(panelRLCInfo, "Btn_EnterWorkspace", ShowRLCWorkspace);
                WireButton(panelRLCInfo, "Btn_BackHome", ShowHome);
            }

            // RLC Workspace Buttons
            if (panelRLCWorkspace != null)
            {
                WireButton(panelRLCWorkspace, "Btn_Back", ShowRLCInfo);
                WireButton(panelRLCWorkspace, "Btn_Home", ShowHome);
            }
        }

        private void WireButton(GameObject root, string buttonName, UnityEngine.Events.UnityAction action)
        {
            var btnTrans = FindDeepChild(root.transform, buttonName);
            if (btnTrans != null)
            {
                var btn = btnTrans.GetComponent<Button>();
                if (btn != null)
                {
                    // Avoid duplicate invocations if already configured via persistent inspector listener
                    if (btn.onClick.GetPersistentEventCount() > 0)
                        return;

                    btn.onClick.RemoveListener(action);
                    btn.onClick.AddListener(action);
                }
            }
        }

        private Transform FindDeepChild(Transform parent, string childName)
        {
            if (parent.name == childName) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var result = FindDeepChild(parent.GetChild(i), childName);
                if (result != null) return result;
            }
            return null;
        }

        // Public setters for programmatic inspector assignment
        public void ConfigureReferences(
            GameObject home,
            GameObject diodeInfo,
            GameObject diodeWs,
            GameObject rlcInfo,
            GameObject rlcWs,
            GameObject diodeContent,
            GameObject rlcContent)
        {
            panelHome = home;
            panelDiodeInfo = diodeInfo;
            panelDiodeWorkspace = diodeWs;
            panelRLCInfo = rlcInfo;
            panelRLCWorkspace = rlcWs;
            simulationContentDiode = diodeContent;
            simulationContentRLC = rlcContent;
        }
    }
}
