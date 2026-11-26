using UnityEngine;
using UnityEngine.UI;

namespace ElectroLab.XR
{
    /// <summary>
    /// World-space welcome and laboratory instruction placard near the entrance.
    /// Can be targeted and dismissed by the player using XR Ray interactors or keyboard shortcut.
    /// </summary>
    public class XRWelcomeBoard : MonoBehaviour
    {
        [Header("UI Controls")]
        [SerializeField] private Button dismissButton;
        [SerializeField] private GameObject boardContent;

        [Header("Voice Guidance Integration")]
        [SerializeField] private VoiceAssistantManager voiceManager;

        private bool isDismissed = false;

        public event System.Action OnDismissed;
        public bool IsDismissed => isDismissed;

        private void Awake()
        {
            if (dismissButton == null)
            {
                dismissButton = GetComponentInChildren<Button>(true);
            }

            if (dismissButton != null)
            {
                dismissButton.onClick.RemoveListener(DismissBoard);
                dismissButton.onClick.AddListener(DismissBoard);
            }

            if (boardContent == null)
            {
                var visuals = transform.Find("Visuals");
                boardContent = visuals != null ? visuals.gameObject : null;
            }

            if (voiceManager == null)
            {
                voiceManager = VoiceAssistantManager.Instance ?? Object.FindFirstObjectByType<VoiceAssistantManager>();
            }
        }

        private void Start()
        {
            // Guarantee fresh session always starts with the welcome board active and visible
            isDismissed = false;
            ShowBoard();
        }

        private void Update()
        {
            // Desktop convenience key H toggles help / dismisses welcome board
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.hKey.wasPressedThisFrame)
            {
                ToggleBoard();
            }
        }

        public void DismissBoard()
        {
            if (isDismissed) return;
            isDismissed = true;

            if (boardContent != null)
            {
                boardContent.SetActive(false);
            }
            else
            {
                gameObject.SetActive(false);
            }

            OnDismissed?.Invoke();

            // Trigger Voice Guidance Introduction
            var manager = voiceManager != null ? voiceManager : VoiceAssistantManager.Instance;
            if (manager != null)
            {
                manager.PlayLabIntroduction();
            }
            else
            {
                Debug.LogWarning("[XRWelcomeBoard] VoiceAssistantManager instance not found!");
            }
        }

        public void ShowBoard()
        {
            isDismissed = false;
            if (boardContent != null)
            {
                boardContent.SetActive(true);
            }
            else
            {
                gameObject.SetActive(true);
            }
        }

        public void ToggleBoard()
        {
            if (isDismissed)
                ShowBoard();
            else
                DismissBoard();
        }
    }
}
