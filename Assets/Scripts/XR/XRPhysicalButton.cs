using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ElectroLab.XR
{
    /// <summary>
    /// Tactile 3D button mounted on virtual laboratory instruments.
    /// Supports XR ray click, direct poke, visual compression animation, and audio/color feedback.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    [RequireComponent(typeof(BoxCollider))]
    public class XRPhysicalButton : MonoBehaviour
    {
        [Header("Button Configuration")]
        [SerializeField] private string buttonLabel = "Button";
        [SerializeField] private Transform movingCap;
        [SerializeField] private float pressDepth = 0.004f;

        [Header("Visual Feedback")]
        [SerializeField] private MeshRenderer capRenderer;
        [SerializeField] private Color normalColor = new Color(0.12f, 0.18f, 0.25f, 1.0f);
        [SerializeField] private Color hoverColor = new Color(0.00f, 0.75f, 0.95f, 1.0f);
        [SerializeField] private Color pressColor = new Color(0.00f, 1.00f, 0.75f, 1.0f);

        [Header("Click Event")]
        public UnityEvent onClick = new UnityEvent();

        private XRSimpleInteractable interactable;
        private Material dynamicMat;
        private Vector3 initialLocalPos;
        private bool isPressed = false;

        private void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();

            if (movingCap == null) movingCap = transform;
            initialLocalPos = movingCap.localPosition;

            if (capRenderer == null) capRenderer = movingCap.GetComponent<MeshRenderer>();
            if (capRenderer != null)
            {
                dynamicMat = new Material(capRenderer.sharedMaterial);
                capRenderer.material = dynamicMat;
                SetColor(normalColor);
            }
        }

        private void OnEnable()
        {
            if (interactable != null)
            {
                interactable.selectEntered.AddListener(OnSelectEntered);
                interactable.selectExited.AddListener(OnSelectExited);
                interactable.hoverEntered.AddListener(OnHoverEntered);
                interactable.hoverExited.AddListener(OnHoverExited);
            }
        }

        private void OnDisable()
        {
            if (interactable != null)
            {
                interactable.selectEntered.RemoveListener(OnSelectEntered);
                interactable.selectExited.RemoveListener(OnSelectExited);
                interactable.hoverEntered.RemoveListener(OnHoverEntered);
                interactable.hoverExited.RemoveListener(OnHoverExited);
            }
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            Press();
        }

        private void OnSelectExited(SelectExitEventArgs args)
        {
            Release();
        }

        private void OnHoverEntered(HoverEnterEventArgs args)
        {
            if (!isPressed) SetColor(hoverColor);
        }

        private void OnHoverExited(HoverExitEventArgs args)
        {
            if (!isPressed) SetColor(normalColor);
        }

        public void Press()
        {
            isPressed = true;
            if (movingCap != null)
                movingCap.localPosition = initialLocalPos + Vector3.forward * pressDepth;

            SetColor(pressColor);
            onClick?.Invoke();
        }

        public void Release()
        {
            isPressed = false;
            if (movingCap != null)
                movingCap.localPosition = initialLocalPos;

            SetColor(normalColor);
        }

        public void Configure(string label, Transform cap, MeshRenderer rend, Color norm, Color hov, Color press)
        {
            buttonLabel = label;
            movingCap = cap;
            capRenderer = rend;
            normalColor = norm;
            hoverColor = hov;
            pressColor = press;

            if (movingCap != null) initialLocalPos = movingCap.localPosition;
            if (capRenderer != null)
            {
                dynamicMat = new Material(capRenderer.sharedMaterial);
                capRenderer.material = dynamicMat;
                SetColor(normalColor);
            }
        }

        private void SetColor(Color col)
        {
            if (dynamicMat != null)
            {
                if (dynamicMat.HasProperty("_BaseColor"))
                    dynamicMat.SetColor("_BaseColor", col);
                else if (dynamicMat.HasProperty("_Color"))
                    dynamicMat.SetColor("_Color", col);
            }
        }
    }
}
