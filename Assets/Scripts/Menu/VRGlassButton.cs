using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace ElectroLab.Menu
{
    /// <summary>
    /// Premium VR frosted glass interactive button.
    /// Provides soft illuminated glass aesthetics, responsive hover brightening,
    /// subtle depth scale transitions, and tactile audio feedback for VR controllers and mouse clicks.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class VRGlassButton : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerClickHandler,
        ISubmitHandler,
        ISelectHandler,
        IDeselectHandler
    {
        [Header("UI Visual Elements")]
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image outlineImage;
        [SerializeField] private TextMeshProUGUI buttonText;
        [SerializeField] private Image iconImage;

        [Header("Audio Feedback")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip buttonSound;

        [Header("Color Palettes - Sleek Glass & Illuminated Cyan")]
        [SerializeField] private Color idleBackgroundColor = new Color(0.04f, 0.08f, 0.16f, 0.85f);
        [SerializeField] private Color hoverBackgroundColor = new Color(0.07f, 0.16f, 0.30f, 0.95f);
        [SerializeField] private Color pressedBackgroundColor = new Color(0.00f, 0.45f, 0.65f, 0.98f);

        [SerializeField] private Color idleOutlineColor = new Color(0.00f, 0.75f, 0.90f, 0.40f);
        [SerializeField] private Color hoverOutlineColor = new Color(0.00f, 0.95f, 1.00f, 1.00f);
        [SerializeField] private Color pressedOutlineColor = new Color(0.40f, 1.00f, 0.95f, 1.00f);

        [SerializeField] private Color idleTextColor = new Color(0.88f, 0.95f, 1.00f, 1.00f);
        [SerializeField] private Color hoverTextColor = new Color(1.00f, 1.00f, 1.00f, 1.00f);
        [SerializeField] private Color pressedTextColor = new Color(0.00f, 1.00f, 0.90f, 1.00f);

        [Header("Animation Constants")]
        [SerializeField] private float hoverScale = 1.035f;
        [SerializeField] private float pressedScale = 0.965f;
        [SerializeField] private float transitionSpeed = 16.0f;

        [Header("Events")]
        public Button.ButtonClickedEvent onClick = new Button.ButtonClickedEvent();

        private RectTransform rectTransform;
        private Vector3 initialScale;
        private Vector3 targetScale;
        private bool isHovered = false;
        private bool isPressed = false;
        private bool isInteractable = true;

        public bool IsInteractable
        {
            get => isInteractable;
            set
            {
                isInteractable = value;
                UpdateVisualState(instant: true);
            }
        }

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            initialScale = rectTransform.localScale;
            targetScale = initialScale;

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    audioSource = gameObject.AddComponent<AudioSource>();
                    audioSource.playOnAwake = false;
                    audioSource.spatialBlend = 0.0f; // clean crisp stereo for UI feedback
                }
            }

            // Auto-locate components if unassigned
            if (backgroundImage == null)
            {
                backgroundImage = GetComponent<Image>();
            }

            if (buttonText == null)
            {
                buttonText = GetComponentInChildren<TextMeshProUGUI>();
            }

            if (outlineImage == null)
            {
                var outlineTrans = transform.Find("Outline");
                if (outlineTrans != null)
                {
                    outlineImage = outlineTrans.GetComponent<Image>();
                }
            }

            UpdateVisualState(instant: true);
        }

        private void Update()
        {
            // Smoothly damp scale towards target scale for organic VR feel
            if (rectTransform != null && Vector3.Distance(rectTransform.localScale, targetScale) > 0.001f)
            {
                rectTransform.localScale = Vector3.Lerp(rectTransform.localScale, targetScale, Time.unscaledDeltaTime * transitionSpeed);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!isInteractable) return;
            isHovered = true;
            targetScale = initialScale * hoverScale;
            UpdateVisualState(instant: false);
            PlaySound(pitch: 1.30f, volume: 0.35f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!isInteractable) return;
            isHovered = false;
            isPressed = false;
            targetScale = initialScale;
            UpdateVisualState(instant: false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!isInteractable) return;
            isPressed = true;
            targetScale = initialScale * pressedScale;
            UpdateVisualState(instant: false);
            PlaySound(pitch: 1.0f, volume: 0.60f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!isInteractable) return;
            isPressed = false;
            targetScale = isHovered ? (initialScale * hoverScale) : initialScale;
            UpdateVisualState(instant: false);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!isInteractable) return;
            TriggerClick();
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (!isInteractable) return;
            TriggerClick();
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (!isInteractable) return;
            isHovered = true;
            targetScale = initialScale * hoverScale;
            UpdateVisualState(instant: false);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            if (!isInteractable) return;
            isHovered = false;
            isPressed = false;
            targetScale = initialScale;
            UpdateVisualState(instant: false);
        }

        private void TriggerClick()
        {
            StartCoroutine(RoutineClickPulse());
            onClick?.Invoke();
        }

        private IEnumerator RoutineClickPulse()
        {
            targetScale = initialScale * 0.94f;
            yield return new WaitForSecondsRealtime(0.08f);
            targetScale = isHovered ? (initialScale * hoverScale) : initialScale;
        }

        private void UpdateVisualState(bool instant)
        {
            Color targetBg;
            Color targetOutline;
            Color targetText;

            if (!isInteractable)
            {
                targetBg = new Color(0.03f, 0.05f, 0.10f, 0.40f);
                targetOutline = new Color(0.2f, 0.4f, 0.5f, 0.20f);
                targetText = new Color(0.5f, 0.6f, 0.7f, 0.40f);
            }
            else if (isPressed)
            {
                targetBg = pressedBackgroundColor;
                targetOutline = pressedOutlineColor;
                targetText = pressedTextColor;
            }
            else if (isHovered)
            {
                targetBg = hoverBackgroundColor;
                targetOutline = hoverOutlineColor;
                targetText = hoverTextColor;
            }
            else
            {
                targetBg = idleBackgroundColor;
                targetOutline = idleOutlineColor;
                targetText = idleTextColor;
            }

            if (instant)
            {
                if (backgroundImage != null) backgroundImage.color = targetBg;
                if (outlineImage != null) outlineImage.color = targetOutline;
                if (buttonText != null) buttonText.color = targetText;
                if (iconImage != null) iconImage.color = targetText;
            }
            else
            {
                StartCoroutine(RoutineColorTransition(targetBg, targetOutline, targetText));
            }
        }

        private IEnumerator RoutineColorTransition(Color targetBg, Color targetOutline, Color targetText)
        {
            float elapsed = 0f;
            float duration = 0.12f;

            Color startBg = backgroundImage != null ? backgroundImage.color : targetBg;
            Color startOutline = outlineImage != null ? outlineImage.color : targetOutline;
            Color startText = buttonText != null ? buttonText.color : targetText;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (backgroundImage != null) backgroundImage.color = Color.Lerp(startBg, targetBg, t);
                if (outlineImage != null) outlineImage.color = Color.Lerp(startOutline, targetOutline, t);
                if (buttonText != null) buttonText.color = Color.Lerp(startText, targetText, t);
                if (iconImage != null) iconImage.color = Color.Lerp(startText, targetText, t);

                yield return null;
            }

            if (backgroundImage != null) backgroundImage.color = targetBg;
            if (outlineImage != null) outlineImage.color = targetOutline;
            if (buttonText != null) buttonText.color = targetText;
            if (iconImage != null) iconImage.color = targetText;
        }

        private void PlaySound(float pitch, float volume)
        {
            if (audioSource != null && buttonSound != null)
            {
                audioSource.pitch = pitch;
                audioSource.PlayOneShot(buttonSound, volume);
            }
        }

        public void Configure(string text, Sprite icon, AudioClip sound, Action clickAction)
        {
            if (buttonText != null) buttonText.text = text;
            if (iconImage != null && icon != null)
            {
                iconImage.sprite = icon;
                iconImage.gameObject.SetActive(true);
            }
            buttonSound = sound;
            if (clickAction != null)
            {
                onClick.RemoveAllListeners();
                onClick.AddListener(new UnityEngine.Events.UnityAction(clickAction));
            }
            UpdateVisualState(instant: true);
        }
    }
}
