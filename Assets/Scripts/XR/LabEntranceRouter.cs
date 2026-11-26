using System.Collections;
using UnityEngine;
using Unity.XR.CoreUtils;
using ElectroLab.Menu;

namespace ElectroLab.XR
{
    /// <summary>
    /// Smoothly guides the VR player upon entering ElectroLab_Main based on the user's
    /// selection from the Opening Menu (Main Entrance, Diode Station, or RLC Station).
    /// Safe and non-destructive: only adjusts XR Origin spawn coordinates without modifying
    /// any simulation logic, circuit state, or experiment components.
    /// </summary>
    public class LabEntranceRouter : MonoBehaviour
    {
        [Header("Workstation Teleport Coordinates")]
        [SerializeField] private Vector3 diodeStationSpawn = new Vector3(-2.85f, 0.0f, 1.20f);
        [SerializeField] private Vector3 rlcStationSpawn = new Vector3(2.85f, 0.0f, 1.20f);
        [SerializeField] private Vector3 mainFoyerSpawn = new Vector3(0.00f, 0.0f, -4.134f);

        private void Start()
        {
            StartCoroutine(RoutineApplyRouting());
        }

        private IEnumerator RoutineApplyRouting()
        {
            // Wait one frame to ensure XR Origin and CharacterController are fully initialized
            yield return null;

            var xrOrigin = GetComponent<XROrigin>() ?? Object.FindAnyObjectByType<XROrigin>();
            if (xrOrigin == null)
            {
                yield break;
            }

            var charController = xrOrigin.GetComponent<CharacterController>();

            switch (ElectroLabNavigationState.TargetDestination)
            {
                case LabDestination.DiodeStation:
                    PositionRig(xrOrigin, charController, diodeStationSpawn, Quaternion.identity);
                    Debug.Log("[ElectroLab] Player routed to Diode Characteristics Workstation.");
                    break;

                case LabDestination.RLCStation:
                    PositionRig(xrOrigin, charController, rlcStationSpawn, Quaternion.identity);
                    Debug.Log("[ElectroLab] Player routed to R-L-C Series Resonance Workstation.");
                    break;

                case LabDestination.MainFoyer:
                default:
                    PositionRig(xrOrigin, charController, mainFoyerSpawn, Quaternion.identity);
                    Debug.Log("[ElectroLab] Player routed to Main Laboratory Foyer Entrance.");
                    break;
            }

            // Reset navigation state back to default
            ElectroLabNavigationState.TargetDestination = LabDestination.MainFoyer;
        }

        private void PositionRig(XROrigin origin, CharacterController cc, Vector3 targetPos, Quaternion targetRot)
        {
            if (cc != null) cc.enabled = false;

            // Retain calibrated targetPos Y (floor level 0.0m for Main Laboratory)
            origin.transform.position = targetPos;
            origin.transform.rotation = targetRot;

            if (cc != null)
            {
                if (cc.height < 0.5f)
                {
                    cc.height = 1.36144f;
                    cc.center = new Vector3(0f, 0.76f, 0f);
                }
                cc.enabled = true;
            }
        }
    }
}
