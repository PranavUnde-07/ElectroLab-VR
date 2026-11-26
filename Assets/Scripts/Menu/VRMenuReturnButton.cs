using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using ElectroLab.XR;

namespace ElectroLab.Menu
{
    /// <summary>
    /// Interactive controller for the Back Wall Menu Return Board in ElectroLab_Main.
    /// Safely transitions the player back to ElectroLab_Menu without duplicate XR rigs,
    /// stopping audio narration, and resetting navigation state.
    /// Fully supports Meta Quest controller-ray interaction and Unity Editor mouse testing.
    /// </summary>
    public class VRMenuReturnButton : MonoBehaviour
    {
        [Header("Scene Configuration")]
        [Tooltip("Target menu scene name to load.")]
        [SerializeField] private string targetMenuScene = "ElectroLab_Menu";

        [Header("UI Component References")]
        [Tooltip("The clickable Return to Menu button.")]
        [SerializeField] private Button menuButton;

        [Tooltip("The TextMeshPro label on the menu button.")]
        [SerializeField] private TextMeshProUGUI buttonLabel;

        [Tooltip("The World Space Canvas displaying this button board.")]
        [SerializeField] private Canvas worldCanvas;

        [Header("Audio Feedback (Optional)")]
        [Tooltip("Audio source for click confirmation.")]
        [SerializeField] private AudioSource audioSource;

        private bool isTransitioning = false;

        private void Awake()
        {
            if (worldCanvas == null)
            {
                worldCanvas = GetComponentInChildren<Canvas>(true);
            }

            if (menuButton == null)
            {
                menuButton = GetComponentInChildren<Button>(true);
            }

            if (buttonLabel == null && menuButton != null)
            {
                buttonLabel = menuButton.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            if (menuButton != null)
            {
                menuButton.onClick.RemoveListener(OnMenuButtonClicked);
                menuButton.onClick.AddListener(OnMenuButtonClicked);
            }
        }

        private void Start()
        {
            // Ensure world camera is assigned for mouse raycasting in Unity Editor Game view
            if (worldCanvas != null && worldCanvas.worldCamera == null)
            {
                worldCanvas.worldCamera = Camera.main;
            }

            // Force immediate mesh generation for crisp visibility on frame 0
            if (buttonLabel != null)
            {
                buttonLabel.ForceMeshUpdate();
            }
        }

        /// <summary>
        /// Triggered when the user points at the MENU button and clicks via VR ray or Editor mouse.
        /// </summary>
        public void OnMenuButtonClicked()
        {
            if (isTransitioning) return;
            isTransitioning = true;

            Debug.Log("[VRMenuReturnButton] Return to Menu clicked. Transitioning to " + targetMenuScene);

            // Immediate visual feedback
            if (buttonLabel != null)
            {
                buttonLabel.text = "LOADING...";
            }

            if (menuButton != null)
            {
                menuButton.interactable = false;
            }

            // Audio confirmation
            if (audioSource != null && audioSource.clip != null)
            {
                audioSource.Play();
            }

            // Silence any active lab voice assistant narration
            if (VoiceAssistantManager.Instance != null)
            {
                VoiceAssistantManager.Instance.StopNarration(true);
            }

            // Reset navigation state to clean default
            ElectroLabNavigationState.TargetDestination = LabDestination.MainFoyer;

            // Execute scene load
            StartCoroutine(RoutineReturnToMenu());
        }

        private IEnumerator RoutineReturnToMenu()
        {
            // Brief frame delay to ensure UI button state renders
            yield return new WaitForSecondsRealtime(0.08f);

            var asyncOp = SceneManager.LoadSceneAsync(targetMenuScene);
            if (asyncOp == null)
            {
                asyncOp = SceneManager.LoadSceneAsync("Assets/Scenes/ElectroLab_Menu.unity");
            }

            if (asyncOp == null)
            {
                Debug.LogError("[VRMenuReturnButton] Failed to initiate async load for scene: " + targetMenuScene);
                isTransitioning = false;
                if (buttonLabel != null) buttonLabel.text = "EXIT MENU";
                if (menuButton != null) menuButton.interactable = true;
            }
        }
    }
}
