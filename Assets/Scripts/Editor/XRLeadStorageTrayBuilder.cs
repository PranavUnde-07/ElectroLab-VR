using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using ElectroLab.XR;

namespace ElectroLab.Editor
{
    /// <summary>
    /// Constructs clean, correctly scaled cable storage trays on both workstations,
    /// eliminates all oversized text, configures the RESTORE DEMO SETUP physical buttons,
    /// and preconfigures the demonstration wiring for an immediate, reliable professor presentation.
    /// </summary>
    public static class XRLeadStorageTrayBuilder
    {
        [MenuItem("ElectroLab/Setup Cable Storage Trays")]
        public static void BuildStorageTrays()
        {
            var scene = EditorSceneManager.GetActiveScene();
            Undo.SetCurrentGroupName("Setup Demonstration Cable Storage & Wiring");
            int undoGroup = Undo.GetCurrentGroup();

            Material matTray = GetOrCreateMaterial("Mat_CableTray_Base", new Color(0.12f, 0.14f, 0.17f), 0.7f, 0.3f);
            Material matRim = GetOrCreateMaterial("Mat_CableTray_Rim", new Color(0.20f, 0.24f, 0.28f), 0.8f, 0.4f);
            Material matBtnBase = GetOrCreateMaterial("Mat_Button_Base", new Color(0.15f, 0.18f, 0.22f), 0.5f, 0.2f);
            Material matBtnCap = GetOrCreateMaterial("Mat_Button_Teal", new Color(0.10f, 0.65f, 0.65f), 0.6f, 0.4f);

            SetupDiodeTray(matTray, matRim, matBtnBase, matBtnCap);
            SetupRLCTray(matTray, matRim, matBtnBase, matBtnCap);

            // Establish the preconnected demonstration setup by default
            var diodeManager = UnityEngine.Object.FindFirstObjectByType<XRCircuitValidationManager>();
            if (diodeManager != null)
            {
                diodeManager.RestoreDemoSetup();
            }

            var rlcCtrl = UnityEngine.Object.FindFirstObjectByType<XRRLCPracticalController>();
            if (rlcCtrl != null)
            {
                rlcCtrl.RestoreDemoSetup();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Undo.CollapseUndoOperations(undoGroup);
            Debug.Log("<color=#00FFAA><b>[ElectroLab]</b> Demonstration setup & clean cable trays successfully built and saved!</color>");
        }

        private static void SetupDiodeTray(Material matTray, Material matRim, Material matBtnBase, Material matBtnCap)
        {
            var parent = GameObject.Find("ElectroLab_Environment/Workstations/DiodeStation/EquipmentLayout");
            if (parent == null)
            {
                Debug.LogError("Diode EquipmentLayout not found!");
                return;
            }

            // Remove any previous tray objects cleanly
            var existing = parent.transform.Find("CableStorageTray");
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing.gameObject);
            }

            var trayRoot = new GameObject("CableStorageTray");
            Undo.RegisterCreatedObjectUndo(trayRoot, "Create Diode Cable Storage Tray");
            trayRoot.transform.SetParent(parent.transform, false);
            trayRoot.transform.localPosition = Vector3.zero;

            Vector3 center = new Vector3(-4.70f, 0.88f + 0.0125f, 2.33f);
            float width = 0.48f;
            float depth = 0.20f;
            float height = 0.025f;

            // 1. Base Slab
            var baseGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseGo.name = "Tray_Base";
            baseGo.transform.SetParent(trayRoot.transform, false);
            baseGo.transform.position = center;
            baseGo.transform.localScale = new Vector3(width, height, depth);
            baseGo.GetComponent<Renderer>().sharedMaterial = matTray;

            // 2. Outer Rims
            CreateRim(trayRoot.transform, new Vector3(center.x, center.y + height * 0.5f + 0.008f, center.z - depth * 0.5f), new Vector3(width, 0.016f, 0.01f), matRim);
            CreateRim(trayRoot.transform, new Vector3(center.x, center.y + height * 0.5f + 0.008f, center.z + depth * 0.5f), new Vector3(width, 0.016f, 0.01f), matRim);
            CreateRim(trayRoot.transform, new Vector3(center.x - width * 0.5f, center.y + height * 0.5f + 0.008f, center.z), new Vector3(0.01f, 0.016f, depth), matRim);
            CreateRim(trayRoot.transform, new Vector3(center.x + width * 0.5f, center.y + height * 0.5f + 0.008f, center.z), new Vector3(0.01f, 0.016f, depth), matRim);

            // 3. Lead Slot Definitions
            var leadDefs = new[]
            {
                new { name = "Lead_PairA_SupplyPos_BoardVinPos", label = "L1: PS+ / VIN+", color = new Color(0.95f, 0.18f, 0.18f) },
                new { name = "Lead_PairB_SupplyNeg_BoardVinNeg", label = "L2: PS- / VIN-", color = new Color(0.22f, 0.24f, 0.28f) },
                new { name = "Lead_PairC_BoardIIn_AmmeterPos", label = "L3: I_IN / AMM+", color = new Color(0.96f, 0.82f, 0.12f) },
                new { name = "Lead_PairD_AmmeterNeg_BoardIOut", label = "L4: AMM- / IOUT", color = new Color(0.18f, 0.85f, 0.38f) },
                new { name = "Lead_PairE_BoardTPAnode_VoltmeterPos", label = "L5: TP1 / VM+", color = new Color(0.18f, 0.60f, 0.98f) },
                new { name = "Lead_PairF_BoardTPCathode_VoltmeterNeg", label = "L6: TP2 / VM-", color = new Color(0.85f, 0.88f, 0.92f) }
            };

            int slotCount = leadDefs.Length;
            float slotWidth = width / slotCount;
            float startX = center.x - (width * 0.5f) + (slotWidth * 0.5f);

            var leadsContainer = parent.transform.Find("CircuitLeads");

            for (int i = 0; i < slotCount; i++)
            {
                float slotX = startX + i * slotWidth;

                // Slot divider
                if (i > 0)
                {
                    float divX = center.x - (width * 0.5f) + i * slotWidth;
                    CreateRim(trayRoot.transform, new Vector3(divX, center.y + height * 0.5f + 0.005f, center.z), new Vector3(0.006f, 0.012f, depth * 0.95f), matRim);
                }

                // Slot Label (proper physical scale: character height ~1.2 cm)
                CreateSlotLabel(trayRoot.transform, new Vector3(slotX, center.y + height * 0.5f + 0.012f, center.z - depth * 0.5f + 0.015f), leadDefs[i].label, leadDefs[i].color, slotWidth);

                // Slot Resting Poses: Connector A at back, Connector B at front
                Vector3 posA = new Vector3(slotX, center.y + height * 0.5f + 0.025f, center.z + 0.05f);
                Vector3 posB = new Vector3(slotX, center.y + height * 0.5f + 0.025f, center.z - 0.05f);
                Quaternion rot = Quaternion.Euler(0f, 0f, 0f);

                if (leadsContainer != null)
                {
                    var leadObj = leadsContainer.Find(leadDefs[i].name);
                    if (leadObj != null)
                    {
                        var assembly = leadObj.GetComponent<XRLeadAssembly>();
                        if (assembly != null)
                        {
                            var cA = assembly.ConnectorA;
                            var cB = assembly.ConnectorB;

                            if (cA != null)
                            {
                                cA.SetRestingPose(posA, rot);
                                cA.SetAssemblyReference(assembly, leadDefs[i].color, "A: " + leadDefs[i].label);
                            }

                            if (cB != null)
                            {
                                cB.SetRestingPose(posB, rot);
                                cB.SetAssemblyReference(assembly, leadDefs[i].color, "B: " + leadDefs[i].label);
                            }

                            assembly.SetReferences(cA, cB, leadDefs[i].color, leadDefs[i].name);
                        }
                    }
                }
            }

            // 4. Compact Angled Header Card at back (character height ~1 cm, scale 1.0)
            CreateHeaderCard(trayRoot.transform,
                new Vector3(center.x, center.y + height * 0.5f + 0.045f, center.z + depth * 0.5f + 0.012f),
                "<b><size=115%><color=#00E5FF>DIODE WIRING GUIDE</color></size></b>\n" +
                "<size=85%><color=#FFAAAA>L1: PS+ → VIN+ [RED]</color>  |  <color=#AAAAAA>L2: PS- → VIN- [BLACK]</color>\n" +
                "<color=#FFEE88>L3: I_IN → AMM+ [YEL]</color>  |  <color=#AAFFAA>L4: AMM- → IOUT [GRN]</color>\n" +
                "<color=#88CCFF>L5: TP1 → VM+ [BLU]</color>  |  <color=#FFFFFF>L6: TP2 → VM- [WHT]</color></size>",
                width, 0.065f, 0.22f);

            // 5. Tactile Physical RESTORE DEMO SETUP Button
            var btnReset = CreateResetButton(trayRoot.transform, new Vector3(center.x + width * 0.5f + 0.055f, center.y, center.z - 0.02f), matBtnBase, matBtnCap);

            // Wire into validation manager
            var diodeManager = UnityEngine.Object.FindFirstObjectByType<XRCircuitValidationManager>();
            if (diodeManager != null)
            {
                diodeManager.WireResetButton(btnReset);
            }
        }

        private static void SetupRLCTray(Material matTray, Material matRim, Material matBtnBase, Material matBtnCap)
        {
            var parent = GameObject.Find("ElectroLab_Environment/Workstations/RLCStation/EquipmentLayout");
            if (parent == null)
            {
                Debug.LogError("RLC EquipmentLayout not found!");
                return;
            }

            var existing = parent.transform.Find("CableStorageTray");
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing.gameObject);
            }

            var trayRoot = new GameObject("CableStorageTray");
            Undo.RegisterCreatedObjectUndo(trayRoot, "Create RLC Cable Storage Tray");
            trayRoot.transform.SetParent(parent.transform, false);
            trayRoot.transform.localPosition = Vector3.zero;

            Vector3 center = new Vector3(2.30f, 0.88f + 0.0125f, 2.33f);
            float width = 0.56f;
            float depth = 0.20f;
            float height = 0.025f;

            // 1. Base Slab
            var baseGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseGo.name = "Tray_Base";
            baseGo.transform.SetParent(trayRoot.transform, false);
            baseGo.transform.position = center;
            baseGo.transform.localScale = new Vector3(width, height, depth);
            baseGo.GetComponent<Renderer>().sharedMaterial = matTray;

            // 2. Outer Rims
            CreateRim(trayRoot.transform, new Vector3(center.x, center.y + height * 0.5f + 0.008f, center.z - depth * 0.5f), new Vector3(width, 0.016f, 0.01f), matRim);
            CreateRim(trayRoot.transform, new Vector3(center.x, center.y + height * 0.5f + 0.008f, center.z + depth * 0.5f), new Vector3(width, 0.016f, 0.01f), matRim);
            CreateRim(trayRoot.transform, new Vector3(center.x - width * 0.5f, center.y + height * 0.5f + 0.008f, center.z), new Vector3(0.01f, 0.016f, depth), matRim);
            CreateRim(trayRoot.transform, new Vector3(center.x + width * 0.5f, center.y + height * 0.5f + 0.008f, center.z), new Vector3(0.01f, 0.016f, depth), matRim);

            // 3. Lead Slot Definitions
            var leadDefs = new[]
            {
                new { name = "Lead_RLC_Loop_GenToBoard", label = "L1: GEN+ / BRD+", color = new Color(0.95f, 0.18f, 0.18f) },
                new { name = "Lead_RLC_Loop_BoardToMeter", label = "L2: RTN / MTR+", color = new Color(0.96f, 0.82f, 0.12f) },
                new { name = "Lead_RLC_Loop_MeterToGen", label = "L3: MTR- / GEN-", color = new Color(0.22f, 0.24f, 0.28f) },
                new { name = "Lead_RLC_Scope_CH1_Signal", label = "L4: CH1 SIG", color = new Color(0.00f, 0.90f, 1.00f) },
                new { name = "Lead_RLC_Scope_CH1_Ground", label = "L5: CH1 GND", color = new Color(0.35f, 0.38f, 0.42f) },
                new { name = "Lead_RLC_Scope_CH2_Signal", label = "L6: CH2 SIG", color = new Color(0.95f, 0.12f, 0.85f) },
                new { name = "Lead_RLC_Scope_CH2_Ground", label = "L7: CH2 GND", color = new Color(0.35f, 0.38f, 0.42f) }
            };

            int slotCount = leadDefs.Length;
            float slotWidth = width / slotCount;
            float startX = center.x - (width * 0.5f) + (slotWidth * 0.5f);

            var leadsContainer = parent.transform.Find("CircuitLeads");

            for (int i = 0; i < slotCount; i++)
            {
                float slotX = startX + i * slotWidth;

                // Slot divider
                if (i > 0)
                {
                    float divX = center.x - (width * 0.5f) + i * slotWidth;
                    CreateRim(trayRoot.transform, new Vector3(divX, center.y + height * 0.5f + 0.005f, center.z), new Vector3(0.006f, 0.012f, depth * 0.95f), matRim);
                }

                // Slot Label (character height ~1.2 cm)
                CreateSlotLabel(trayRoot.transform, new Vector3(slotX, center.y + height * 0.5f + 0.012f, center.z - depth * 0.5f + 0.015f), leadDefs[i].label, leadDefs[i].color, slotWidth);

                // Slot Resting Poses
                Vector3 posA = new Vector3(slotX, center.y + height * 0.5f + 0.025f, center.z + 0.05f);
                Vector3 posB = new Vector3(slotX, center.y + height * 0.5f + 0.025f, center.z - 0.05f);
                Quaternion rot = Quaternion.Euler(0f, 0f, 0f);

                if (leadsContainer != null)
                {
                    var leadObj = leadsContainer.Find(leadDefs[i].name);
                    if (leadObj != null)
                    {
                        var assembly = leadObj.GetComponent<XRLeadAssembly>();
                        if (assembly != null)
                        {
                            var cA = assembly.ConnectorA;
                            var cB = assembly.ConnectorB;

                            if (cA != null)
                            {
                                cA.SetRestingPose(posA, rot);
                                cA.SetAssemblyReference(assembly, leadDefs[i].color, "A: " + leadDefs[i].label);
                            }

                            if (cB != null)
                            {
                                cB.SetRestingPose(posB, rot);
                                cB.SetAssemblyReference(assembly, leadDefs[i].color, "B: " + leadDefs[i].label);
                            }

                            assembly.SetReferences(cA, cB, leadDefs[i].color, leadDefs[i].name);
                        }
                    }
                }
            }

            // 4. Compact Angled Header Card at back
            CreateHeaderCard(trayRoot.transform,
                new Vector3(center.x, center.y + height * 0.5f + 0.045f, center.z + depth * 0.5f + 0.012f),
                "<b><size=115%><color=#00E5FF>RLC WIRING GUIDE</color></size></b>\n" +
                "<size=85%><color=#FFAAAA>L1: GEN+ → BRD+ [RED]</color>  |  <color=#FFEE88>L2: RTN → MTR+ [YEL]</color>  |  <color=#AAAAAA>L3: MTR- → GEN- [BLK]</color>\n" +
                "<color=#88FFFF>L4: CH1 SIG (VIN+) [CYN]</color>  |  <color=#CCCCCC>L5: CH1 GND [GRY]</color>\n" +
                "<color=#FF88EE>L6: CH2 SIG (VC+) [MAG]</color>  |  <color=#CCCCCC>L7: CH2 GND [GRY]</color></size>",
                width, 0.065f, 0.20f);

            // 5. Tactile Physical RESTORE DEMO SETUP Button
            var btnReset = CreateResetButton(trayRoot.transform, new Vector3(center.x + width * 0.5f + 0.055f, center.y, center.z - 0.02f), matBtnBase, matBtnCap);

            // Wire into RLC practical controller
            var rlcCtrl = UnityEngine.Object.FindFirstObjectByType<XRRLCPracticalController>();
            if (rlcCtrl != null)
            {
                rlcCtrl.WireResetButton(btnReset);
            }
        }

        private static void CreateRim(Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var rim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rim.name = "Tray_Rim";
            rim.transform.SetParent(parent, false);
            rim.transform.position = pos;
            rim.transform.localScale = scale;
            rim.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateSlotLabel(Transform parent, Vector3 pos, string text, Color color, float slotWidth)
        {
            var go = new GameObject("Label_" + text);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(75f, 0f, 0f);

            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 0.22f; // Character height ~1.5 cm on unscaled transform
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.Lerp(color, Color.white, 0.40f);
            tmp.fontStyle = FontStyles.Bold;
            tmp.rectTransform.sizeDelta = new Vector2(slotWidth * 0.95f, 0.018f);
        }

        private static void CreateHeaderCard(Transform parent, Vector3 pos, string content, float w, float h, float fontSize = 0.20f)
        {
            var card = GameObject.CreatePrimitive(PrimitiveType.Cube);
            card.name = "Tray_GuideCard";
            card.transform.SetParent(parent, false);
            card.transform.position = pos;
            card.transform.rotation = Quaternion.Euler(20f, 0f, 0f);
            card.transform.localScale = new Vector3(w, h, 0.004f);

            Material matCard = GetOrCreateMaterial("Mat_Tray_GuideCard", new Color(0.08f, 0.10f, 0.14f), 0.5f, 0.1f);
            card.GetComponent<Renderer>().sharedMaterial = matCard;

            // Text is created as a child of parent with scale Vector3.one to avoid non-uniform scale distortion
            var textGo = new GameObject("Text_Guide");
            textGo.transform.SetParent(parent, false);
            // Position slightly in front of the card along its normal
            Vector3 normal = Quaternion.Euler(20f, 0f, 0f) * Vector3.back;
            textGo.transform.position = pos + normal * 0.003f;
            textGo.transform.rotation = Quaternion.Euler(20f, 0f, 0f);

            var tmp = textGo.AddComponent<TextMeshPro>();
            tmp.text = content;
            tmp.fontSize = fontSize; // Character height ~1.1 cm
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(w * 0.96f, h * 0.92f);
        }

        private static XRPhysicalButton CreateResetButton(Transform parent, Vector3 pos, Material matBase, Material matCap)
        {
            var root = new GameObject("Btn_RestoreDemoSetup");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            // Housing Base
            var baseGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseGo.name = "Housing";
            baseGo.transform.SetParent(root.transform, false);
            baseGo.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            baseGo.transform.localScale = new Vector3(0.065f, 0.02f, 0.065f);
            baseGo.GetComponent<Renderer>().sharedMaterial = matBase;

            // Moving Cap
            var capGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            capGo.name = "Cap";
            capGo.transform.SetParent(root.transform, false);
            capGo.transform.localPosition = new Vector3(0f, 0.024f, 0f);
            capGo.transform.localScale = new Vector3(0.05f, 0.016f, 0.05f);
            var capRen = capGo.GetComponent<Renderer>();
            capRen.sharedMaterial = matCap;

            // Label on button: local scale 0.035 to match standard instrument button sizing perfectly
            var lblGo = new GameObject("Text_Label");
            lblGo.transform.SetParent(capGo.transform, false);
            lblGo.transform.localPosition = new Vector3(0f, 0.52f, 0f);
            lblGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            lblGo.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f);

            var tmp = lblGo.AddComponent<TextMeshPro>();
            tmp.text = "<b><color=#00FFAA>RESTORE\nDEMO</color></b>";
            tmp.fontSize = 2.4f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(0.35f, 0.35f);

            // Add XR physical button & simple interactable
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.02f, 0f);
            col.size = new Vector3(0.07f, 0.04f, 0.07f);

            var simple = root.AddComponent<XRSimpleInteractable>();
            var btn = root.AddComponent<XRPhysicalButton>();

            var so = new SerializedObject(btn);
            so.FindProperty("buttonLabel").stringValue = "RESTORE DEMO SETUP";
            so.FindProperty("movingCap").objectReferenceValue = capGo.transform;
            so.FindProperty("capRenderer").objectReferenceValue = capRen;
            so.FindProperty("pressDepth").floatValue = 0.006f;
            so.FindProperty("normalColor").colorValue = new Color(0.10f, 0.65f, 0.65f);
            so.FindProperty("hoverColor").colorValue = new Color(0.20f, 0.95f, 0.95f);
            so.FindProperty("pressColor").colorValue = new Color(0.00f, 1.0f, 0.55f);
            so.ApplyModifiedPropertiesWithoutUndo();

            return btn;
        }

        private static Material GetOrCreateMaterial(string name, Color color, float smoothness, float metallic)
        {
            string path = "Assets/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                mat = new Material(shader);
                mat.color = color;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }
    }
}
