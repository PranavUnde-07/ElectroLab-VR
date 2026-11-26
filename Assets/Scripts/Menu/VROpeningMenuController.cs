using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ElectroLab.Menu
{
    /// <summary>
    /// Master UI/UX controller for the ElectroLab VR Floating Glass Opening Menu.
    /// Manages view switching between Main Menu, Experiments Submenu, How To Use Guide,
    /// and triggers the dedicated asynchronous VR loading screen.
    /// Auto-wires all glass buttons reliably in Awake/Start to guarantee zero disconnected callbacks.
    /// </summary>
    public class VROpeningMenuController : MonoBehaviour
    {
        public enum MenuView
        {
            Main,
            Experiments,
            HowToUse,
            Loading
        }

        [Header("View Containers (Inside Same Glass Window)")]
        [SerializeField] private GameObject viewMain;
        [SerializeField] private GameObject viewExperiments;
        [SerializeField] private GameObject viewHowToUse;
        [SerializeField] private VRLoadingScreenController loadingController;

        [Header("Buttons - Main Menu")]
        [SerializeField] private VRGlassButton btnStartLab;
        [SerializeField] private VRGlassButton btnExperiments;
        [SerializeField] private VRGlassButton btnHowToUse;
        [SerializeField] private VRGlassButton btnExitApplication;

        [Header("Buttons - Experiments Submenu")]
        [SerializeField] private VRGlassButton btnSelectDiode;
        [SerializeField] private VRGlassButton btnSelectRLC;
        [SerializeField] private VRGlassButton btnExpBack;

        [Header("Buttons - How To Use")]
        [SerializeField] private VRGlassButton btnHowBack;

        [Header("Canvas Groups for Smooth VR Transitions")]
        [SerializeField] private CanvasGroup groupMain;
        [SerializeField] private CanvasGroup groupExperiments;
        [SerializeField] private CanvasGroup groupHowToUse;

        [Header("Transition Settings")]
        [SerializeField] private float transitionDuration = 0.22f;

        [Header("Current Active State")]
        [SerializeField] private MenuView currentView = MenuView.Main;

        private Coroutine activeTransition;

        private void Awake()
        {
            AutoWireButtons();
        }

        private void Start()
        {
            SetViewInstant(MenuView.Main);
        }

        /// <summary>
        /// Auto-wires buttons across child views by name or component reference.
        /// Guarantees flawless interaction in Play Mode and VR standalone without manual inspector linking.
        /// </summary>
        public void AutoWireButtons()
        {
            // Main Menu Buttons
            if (btnStartLab == null) btnStartLab = FindDeepButton("Btn_StartLab");
            if (btnStartLab != null)
            {
                btnStartLab.onClick.RemoveListener(OnStartLabClicked);
                btnStartLab.onClick.AddListener(OnStartLabClicked);
            }

            if (btnExperiments == null) btnExperiments = FindDeepButton("Btn_Experiments");
            if (btnExperiments != null)
            {
                btnExperiments.onClick.RemoveListener(OnExperimentsClicked);
                btnExperiments.onClick.AddListener(OnExperimentsClicked);
            }

            if (btnHowToUse == null) btnHowToUse = FindDeepButton("Btn_HowToUse");
            if (btnHowToUse != null)
            {
                btnHowToUse.onClick.RemoveListener(OnHowToUseClicked);
                btnHowToUse.onClick.AddListener(OnHowToUseClicked);
            }

            if (btnExitApplication == null) btnExitApplication = FindDeepButton("Btn_ExitApplication") ?? FindDeepButton("Btn_ExitApp");
            if (btnExitApplication != null)
            {
                btnExitApplication.onClick.RemoveListener(OnExitApplicationClicked);
                btnExitApplication.onClick.AddListener(OnExitApplicationClicked);
            }

            // Experiments Submenu Buttons
            if (btnSelectDiode == null) btnSelectDiode = FindDeepButton("Btn_SelectDiode");
            if (btnSelectDiode != null)
            {
                btnSelectDiode.onClick.RemoveListener(OnSelectDiodeExperiment);
                btnSelectDiode.onClick.AddListener(OnSelectDiodeExperiment);
            }

            if (btnSelectRLC == null) btnSelectRLC = FindDeepButton("Btn_SelectRLC");
            if (btnSelectRLC != null)
            {
                btnSelectRLC.onClick.RemoveListener(OnSelectRLCExperiment);
                btnSelectRLC.onClick.AddListener(OnSelectRLCExperiment);
            }

            if (btnExpBack == null) btnExpBack = FindDeepButton("Btn_ExpBack");
            if (btnExpBack != null)
            {
                btnExpBack.onClick.RemoveListener(OnBackToMainMenu);
                btnExpBack.onClick.AddListener(OnBackToMainMenu);
            }

            // How To Use Buttons
            if (btnHowBack == null) btnHowBack = FindDeepButton("Btn_HowBack");
            if (btnHowBack != null)
            {
                btnHowBack.onClick.RemoveListener(OnBackToMainMenu);
                btnHowBack.onClick.AddListener(OnBackToMainMenu);
            }

            // Find views if missing
            if (viewMain == null) viewMain = FindDeepChild(transform, "View_MainMenu")?.gameObject;
            if (viewExperiments == null) viewExperiments = FindDeepChild(transform, "View_Experiments")?.gameObject;
            if (viewHowToUse == null) viewHowToUse = FindDeepChild(transform, "View_HowToUse")?.gameObject;
            if (loadingController == null) loadingController = GetComponent<VRLoadingScreenController>() ?? GetComponentInChildren<VRLoadingScreenController>(true);

            if (groupMain == null && viewMain != null) groupMain = viewMain.GetComponent<CanvasGroup>() ?? viewMain.AddComponent<CanvasGroup>();
            if (groupExperiments == null && viewExperiments != null) groupExperiments = viewExperiments.GetComponent<CanvasGroup>() ?? viewExperiments.AddComponent<CanvasGroup>();
            if (groupHowToUse == null && viewHowToUse != null) groupHowToUse = viewHowToUse.GetComponent<CanvasGroup>() ?? viewHowToUse.AddComponent<CanvasGroup>();
        }

        private VRGlassButton FindDeepButton(string buttonName)
        {
            var targetTrans = FindDeepChild(transform, buttonName);
            return targetTrans != null ? targetTrans.GetComponent<VRGlassButton>() : null;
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

        /// <summary>
        /// Transitions to the target view smoothly using CanvasGroup alpha fading.
        /// </summary>
        public void SwitchView(MenuView targetView)
        {
            if (currentView == targetView) return;
            if (activeTransition != null) StopCoroutine(activeTransition);
            activeTransition = StartCoroutine(RoutineSwitchView(targetView));
        }

        private IEnumerator RoutineSwitchView(MenuView targetView)
        {
            CanvasGroup fromGroup = GetCanvasGroup(currentView);
            CanvasGroup toGroup = GetCanvasGroup(targetView);
            GameObject toGo = GetViewObject(targetView);

            if (toGo != null) toGo.SetActive(true);

            float elapsed = 0f;
            while (elapsed < transitionDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / transitionDuration);

                if (fromGroup != null) fromGroup.alpha = 1.0f - t;
                if (toGroup != null) toGroup.alpha = t;

                yield return null;
            }

            GameObject fromGo = GetViewObject(currentView);
            if (fromGo != null && targetView != currentView) fromGo.SetActive(false);

            if (fromGroup != null) fromGroup.alpha = 0f;
            if (toGroup != null) toGroup.alpha = 1f;

            currentView = targetView;
            activeTransition = null;
        }

        public void SetViewInstant(MenuView view)
        {
            currentView = view;

            if (viewMain != null) viewMain.SetActive(view == MenuView.Main);
            if (viewExperiments != null) viewExperiments.SetActive(view == MenuView.Experiments);
            if (viewHowToUse != null) viewHowToUse.SetActive(view == MenuView.HowToUse);

            if (groupMain != null) groupMain.alpha = (view == MenuView.Main) ? 1f : 0f;
            if (groupExperiments != null) groupExperiments.alpha = (view == MenuView.Experiments) ? 1f : 0f;
            if (groupHowToUse != null) groupHowToUse.alpha = (view == MenuView.HowToUse) ? 1f : 0f;
        }

        private CanvasGroup GetCanvasGroup(MenuView view)
        {
            switch (view)
            {
                case MenuView.Main: return groupMain;
                case MenuView.Experiments: return groupExperiments;
                case MenuView.HowToUse: return groupHowToUse;
                default: return null;
            }
        }

        private GameObject GetViewObject(MenuView view)
        {
            switch (view)
            {
                case MenuView.Main: return viewMain;
                case MenuView.Experiments: return viewExperiments;
                case MenuView.HowToUse: return viewHowToUse;
                default: return null;
            }
        }

        // =========================================================================
        // Button Action Handlers
        // =========================================================================

        public void OnStartLabClicked()
        {
            EnterLoadingScreen(LabDestination.MainFoyer);
        }

        public void OnExperimentsClicked()
        {
            SwitchView(MenuView.Experiments);
        }

        public void OnHowToUseClicked()
        {
            SwitchView(MenuView.HowToUse);
        }

        public void OnExitApplicationClicked()
        {
#if UNITY_EDITOR
            Debug.Log("[ElectroLab] Exit Application clicked in Editor. Halting Play Mode safely.");
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Debug.Log("[ElectroLab] Exit Application clicked in Standalone Build. Terminating application.");
            Application.Quit();
#endif
        }

        public void OnSelectDiodeExperiment()
        {
            EnterLoadingScreen(LabDestination.DiodeStation);
        }

        public void OnSelectRLCExperiment()
        {
            EnterLoadingScreen(LabDestination.RLCStation);
        }

        public void OnBackToMainMenu()
        {
            SwitchView(MenuView.Main);
        }

        private void EnterLoadingScreen(LabDestination destination)
        {
            if (activeTransition != null) StopCoroutine(activeTransition);

            if (viewMain != null) viewMain.SetActive(false);
            if (viewExperiments != null) viewExperiments.SetActive(false);
            if (viewHowToUse != null) viewHowToUse.SetActive(false);

            currentView = MenuView.Loading;

            if (loadingController != null)
            {
                loadingController.StartLabLoading(destination);
            }
        }

        public void BindViews(
            GameObject mainView,
            GameObject expView,
            GameObject howView,
            CanvasGroup gMain,
            CanvasGroup gExp,
            CanvasGroup gHow,
            VRLoadingScreenController loader)
        {
            viewMain = mainView;
            viewExperiments = expView;
            viewHowToUse = howView;
            groupMain = gMain;
            groupExperiments = gExp;
            groupHowToUse = gHow;
            loadingController = loader;
        }
    }
}