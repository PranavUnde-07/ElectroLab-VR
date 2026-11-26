using System.Collections;
using UnityEngine;

namespace ElectroLab.Menu
{
    /// <summary>
    /// Implements comfortable, ergonomic floating motion for VR interfaces.
    /// Includes a subtle vertical sinusoidal hover motion and a smooth ease-out entrance animation on spawn.
    /// </summary>
    public class VRMenuFloatMotion : MonoBehaviour
    {
        [Header("Floating Motion Settings")]
        [SerializeField] private bool enableHover = true;
        [SerializeField] private float hoverAmplitude = 0.012f; // 1.2 cm vertical hover
        [SerializeField] private float hoverFrequency = 0.40f;   // Gentle 0.4 Hz cycle
        [SerializeField] private float tiltAmplitude = 0.35f;    // 0.35 degree pitch/roll breathing

        [Header("Entrance Animation")]
        [SerializeField] private bool playEntranceAnimation = true;
        [SerializeField] private float entranceDuration = 0.85f;
        [SerializeField] private float startDistanceOffset = 0.35f; // Starts slightly further away
        [SerializeField] private float startScaleFactor = 0.92f;

        private Vector3 baseLocalPosition;
        private Quaternion baseLocalRotation;
        private Vector3 baseLocalScale;
        private float hoverTimer = 0f;
        private bool isEntering = false;

        private void Awake()
        {
            baseLocalPosition = transform.localPosition;
            baseLocalRotation = transform.localRotation;
            baseLocalScale = transform.localScale;
        }

        private void OnEnable()
        {
            if (playEntranceAnimation)
            {
                StartCoroutine(RoutineEntrance());
            }
        }

        private IEnumerator RoutineEntrance()
        {
            isEntering = true;
            float elapsed = 0f;

            Vector3 startPos = baseLocalPosition + transform.forward * startDistanceOffset - Vector3.up * 0.08f;
            Vector3 startScale = baseLocalScale * startScaleFactor;

            transform.localPosition = startPos;
            transform.localScale = startScale;

            while (elapsed < entranceDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / entranceDuration);

                // Smooth ease-out cubic
                float ease = 1.0f - Mathf.Pow(1.0f - t, 3.0f);

                transform.localPosition = Vector3.Lerp(startPos, baseLocalPosition, ease);
                transform.localScale = Vector3.Lerp(startScale, baseLocalScale, ease);

                yield return null;
            }

            transform.localPosition = baseLocalPosition;
            transform.localScale = baseLocalScale;
            isEntering = false;
        }

        private void Update()
        {
            if (isEntering || !enableHover) return;

            hoverTimer += Time.unscaledDeltaTime * hoverFrequency * Mathf.PI * 2.0f;
            if (hoverTimer > Mathf.PI * 200.0f) hoverTimer = 0f;

            // Gentle sinusoidal vertical displacement
            float yOffset = Mathf.Sin(hoverTimer) * hoverAmplitude;
            float xOffset = Mathf.Cos(hoverTimer * 0.5f) * (hoverAmplitude * 0.3f);
            transform.localPosition = baseLocalPosition + new Vector3(xOffset, yOffset, 0f);

            // Subtle breathing tilt
            float tiltZ = Mathf.Sin(hoverTimer * 0.7f) * tiltAmplitude;
            float tiltX = Mathf.Cos(hoverTimer * 0.5f) * (tiltAmplitude * 0.5f);
            transform.localRotation = baseLocalRotation * Quaternion.Euler(tiltX, 0f, tiltZ);
        }

        public void SetBasePose(Vector3 pos, Quaternion rot, Vector3 scale)
        {
            baseLocalPosition = pos;
            baseLocalRotation = rot;
            baseLocalScale = scale;
        }
    }
}
