using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ElectroLab.XR
{
    /// <summary>
    /// Demonstrates physical XR grab and release interaction on laboratory equipment.
    /// Provides visual selection feedback and safeguards against falling through floor.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    [RequireComponent(typeof(Rigidbody))]
    public class XRGrabTestComponent : MonoBehaviour
    {
        [Header("Visual Feedback")]
        [SerializeField] private MeshRenderer componentRenderer;
        [SerializeField] private Color normalColor = new Color(0.10f, 0.22f, 0.35f, 1.0f);
        [SerializeField] private Color hoverColor = new Color(0.00f, 0.75f, 0.95f, 1.0f);
        [SerializeField] private Color selectColor = new Color(0.00f, 1.00f, 0.85f, 1.0f);

        private Vector3 initialPosition;
        private Quaternion initialRotation;
        private XRGrabInteractable grabInteractable;
        private Material dynamicMat;

        public Vector3 InitialPosition => initialPosition;
        public Quaternion InitialRotation => initialRotation;

        private void Awake()
        {
            initialPosition = transform.position;
            initialRotation = transform.rotation;
            grabInteractable = GetComponent<XRGrabInteractable>();

            if (componentRenderer == null)
            {
                componentRenderer = GetComponent<MeshRenderer>();
            }

            if (componentRenderer != null)
            {
                // Create an instance material for highlight effects
                dynamicMat = new Material(componentRenderer.sharedMaterial);
                componentRenderer.material = dynamicMat;
                SetColor(normalColor);
            }
        }

        private void OnEnable()
        {
            if (grabInteractable != null)
            {
                grabInteractable.hoverEntered.AddListener(OnHoverEntered);
                grabInteractable.hoverExited.AddListener(OnHoverExited);
                grabInteractable.selectEntered.AddListener(OnSelectEntered);
                grabInteractable.selectExited.AddListener(OnSelectExited);
            }
        }

        private void OnDisable()
        {
            if (grabInteractable != null)
            {
                grabInteractable.hoverEntered.RemoveListener(OnHoverEntered);
                grabInteractable.hoverExited.RemoveListener(OnHoverExited);
                grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
                grabInteractable.selectExited.RemoveListener(OnSelectExited);
            }
        }

        private void Update()
        {
            // Safety check: if object is dropped or knocked below the floor, restore it
            if (transform.position.y < -0.5f)
            {
                ResetToOriginalPosition();
            }
        }

        private void OnHoverEntered(HoverEnterEventArgs args)
        {
            if (grabInteractable != null && !grabInteractable.isSelected)
            {
                SetColor(hoverColor);
            }
        }

        private void OnHoverExited(HoverExitEventArgs args)
        {
            if (grabInteractable != null && !grabInteractable.isSelected)
            {
                SetColor(normalColor);
            }
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            SetColor(selectColor);
        }

        private void OnSelectExited(SelectExitEventArgs args)
        {
            SetColor(normalColor);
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

        public void ResetToOriginalPosition()
        {
            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            transform.position = initialPosition;
            transform.rotation = initialRotation;
            SetColor(normalColor);
        }
    }
}
