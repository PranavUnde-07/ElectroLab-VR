using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

namespace ElectroLab.Menu
{
    /// <summary>
    /// Dedicated VR loading screen controller.
    /// Manages smooth asynchronous scene loading of ElectroLab_Main,
    /// animated radial progress indicators, dynamic technical status messages,
    /// and clean VR scene activation without frame drops or black screens.
    /// </summary>
    public class VRLoadingScreenController : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject loadingContainer;
        [SerializeField] private Image progressBarFill;
        [SerializeField] private RectTransform spinnerTransform;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI preparingSubtitleText;
        [SerializeField] private TextMeshProUGUI statusMessageText;
        [SerializeField] private TextMeshProUGUI percentText;
        [SerializeField] private TextMeshProUGUI destinationBadgeText;

        [Header("Loading Configuration")]
        [SerializeField] private string targetSceneName = "ElectroLab_Main";
        [SerializeField] private float minimumDisplayDuration = 1.4f;
        [SerializeField] private float spinnerRotationSpeed = 200.0f;

        private bool isLoading = false;
        private AsyncOperation asyncOperation;

        private void Awake()
        {
            Application.runInBackground = true;
            if (loadingContainer != null)
            {
                loadingContainer.SetActive(false);
            }
        }

        private void Update()
        {
            if (isLoading && spinnerTransform != null)
            {
                spinnerTransform.Rotate(Vector3.forward, -spinnerRotationSpeed * Time.unscaledDeltaTime);
            }
        }

        /// <summary>
        /// Initiates asynchronous loading into the laboratory for the specified destination.
        /// </summary>
        public void StartLabLoading(LabDestination destination)
        {
            if (isLoading) return;
            isLoading = true;

            ElectroLabNavigationState.TargetDestination = destination;

            if (loadingContainer != null)
            {
                loadingContainer.SetActive(true);
            }

            // Update destination label
            if (destinationBadgeText != null)
            {
                switch (destination)
                {
                    case LabDestination.DiodeStation:
                        destinationBadgeText.text = "DESTINATION: <color=#00E5FF>PN & ZENER DIODE CHARACTERISTICS</color>";
                        break;
                    case LabDestination.RLCStation:
                        destinationBadgeText.text = "DESTINATION: <color=#00E5FF>R-L-C SERIES RESONANCE PRACTICAL</color>";
                        break;
                    case LabDestination.MainFoyer:
                    default:
                        destinationBadgeText.text = "DESTINATION: <color=#00E5FF>MAIN LABORATORY ENTRANCE</color>";
                        break;
                }
            }

            StartCoroutine(RoutineAsyncLoad());
        }

        private IEnumerator RoutineAsyncLoad()
        {
            float timer = 0f;
            float displayProgress = 0f;

            if (statusMessageText != null) statusMessageText.text = "Preparing simulation subsystems...";
            if (percentText != null) percentText.text = "0%";
            if (progressBarFill != null) progressBarFill.fillAmount = 0f;

            // Begin async load of ElectroLab_Main immediately
            asyncOperation = SceneManager.LoadSceneAsync(targetSceneName);
            if (asyncOperation == null)
            {
                asyncOperation = SceneManager.LoadSceneAsync("Assets/Scenes/ElectroLab_Main.unity");
            }

            if (asyncOperation == null)
            {
                Debug.LogError("[ElectroLab] Failed to load target scene: " + targetSceneName);
                if (statusMessageText != null) statusMessageText.text = "<color=red>Error loading scene: " + targetSceneName + "</color>";
                yield break;
            }

            asyncOperation.allowSceneActivation = false;

            while (!asyncOperation.isDone)
            {
                timer += Time.unscaledDeltaTime;

                // Unity async progress runs 0.0 to 0.9 while loading assets, then stops until allowSceneActivation is true
                float actualNormalizedProgress = Mathf.Clamp01(asyncOperation.progress / 0.9f);

                // Smooth interpolation for visually fluid progress bar
                displayProgress = Mathf.MoveTowards(displayProgress, actualNormalizedProgress, Time.unscaledDeltaTime * 2.5f);

                // Ensure it doesn't rush past minimumDisplayDuration for a polished experience
                float timeFactor = Mathf.Clamp01(timer / minimumDisplayDuration);
                float visibleProgress = Mathf.Min(displayProgress, timeFactor);

                if (progressBarFill != null)
                {
                    progressBarFill.fillAmount = visibleProgress;
                }

                if (percentText != null)
                {
                    percentText.text = string.Format("{0}%", Mathf.RoundToInt(visibleProgress * 100f));
                }

                // Update context status messages
                if (statusMessageText != null)
                {
                    if (visibleProgress < 0.25f)
                    {
                        statusMessageText.text = "Initializing electrical simulation models...";
                    }
                    else if (visibleProgress < 0.50f)
                    {
                        statusMessageText.text = "Calibrating XR Origin & controller raycasters...";
                    }
                    else if (visibleProgress < 0.75f)
                    {
                        statusMessageText.text = "Loading workstation instrumentation & circuit boards...";
                    }
                    else if (visibleProgress < 0.95f)
                    {
                        statusMessageText.text = "Finalizing virtual apparatus telemetry...";
                    }
                    else
                    {
                        statusMessageText.text = "<color=#00FFB3>Ready! Entering ElectroLab...</color>";
                    }
                }

                // If loading is done and minimum time elapsed, activate scene
                if (asyncOperation.progress >= 0.9f && timer >= minimumDisplayDuration)
                {
                    if (progressBarFill != null) progressBarFill.fillAmount = 1.0f;
                    if (percentText != null) percentText.text = "100%";
                    if (statusMessageText != null) statusMessageText.text = "<color=#00FFB3>Ready! Entering ElectroLab...</color>";

                    yield return new WaitForSecondsRealtime(0.15f);
                    asyncOperation.allowSceneActivation = true;
                    yield break;
                }

                yield return null;
            }
        }

        public void BindComponents(
            GameObject container,
            Image fill,
            RectTransform spinner,
            TextMeshProUGUI title,
            TextMeshProUGUI prepSub,
            TextMeshProUGUI status,
            TextMeshProUGUI percent,
            TextMeshProUGUI destBadge)
        {
            loadingContainer = container;
            progressBarFill = fill;
            spinnerTransform = spinner;
            titleText = title;
            preparingSubtitleText = prepSub;
            statusMessageText = status;
            percentText = percent;
            destinationBadgeText = destBadge;
        }
    }
}