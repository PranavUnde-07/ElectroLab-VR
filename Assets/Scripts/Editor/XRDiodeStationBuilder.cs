using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Events;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using ElectroLab.XR;
using ElectroLab.UI;
using ElectroLab.Simulation;

namespace ElectroLab.Editor
{
    /// <summary>
    /// Automated editor utility to assemble and wire the entire interactive Diode Workstation
    /// for XR Stage 2: Hands-On Diode Practical.
    /// </summary>
    public static class XRDiodeStationBuilder
    {
        [MenuItem("ElectroLab/Build Interactive Diode Workstation")]
        public static string BuildAll()
        {
            var station = GameObject.Find("DiodeStation");
            if (station == null) return "DiodeStation not found in scene!";

            var eqLayout = station.transform.Find("EquipmentLayout");
            if (eqLayout == null) return "EquipmentLayout not found under DiodeStation!";

            var darkMetalMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ElectroLab/MAT_BenchFrame.mat");
            var cyanAccentMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ElectroLab/MAT_LabCyanAccent.mat");
            var goldMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ElectroLab/MAT_GoldTerminal.mat");
            var redLeadMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ElectroLab/MAT_LeadRed.mat");
            var blackLeadMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ElectroLab/MAT_LeadBlack.mat");

            // 1. Setup Power Supply
            var psGo = eqLayout.Find("DC_PowerSupply")?.gameObject;
            if (psGo == null) return "DC_PowerSupply not found!";
            var powerSupply = SetupPowerSupply(psGo, darkMetalMat, cyanAccentMat);

            // 2. Setup Diode Circuit Board
            var boardGo = eqLayout.Find("DiodeCircuitBoard")?.gameObject;
            if (boardGo == null) return "DiodeCircuitBoard not found!";
            var diodeSelector = SetupDiodeCircuitBoard(boardGo, darkMetalMat, cyanAccentMat);

            // 3. Setup Instruments (Ammeter & Voltmeter)
            var ammeterGo = eqLayout.Find("Ammeter")?.gameObject;
            var voltmeterGo = eqLayout.Find("Voltmeter")?.gameObject;
            if (ammeterGo == null || voltmeterGo == null) return "Meters not found!";
            ammeterGo.transform.position = new Vector3(-2.74f, 0.88f, 2.70f);
            voltmeterGo.transform.position = new Vector3(-2.25f, 0.88f, 2.70f);
            var ammeterDisplay = SetupInstrument(ammeterGo, InstrumentType.Ammeter, darkMetalMat);
            var voltmeterDisplay = SetupInstrument(voltmeterGo, InstrumentType.Voltmeter, darkMetalMat);

            // 4. Collect Terminal Sockets
            var sockets = new List<XRTerminalSocket>();
            sockets.AddRange(station.GetComponentsInChildren<XRTerminalSocket>(true));

            // 5. Setup Interactive Circuit Leads
            var leadsRoot = eqLayout.Find("CircuitLeads");
            if (leadsRoot == null)
            {
                leadsRoot = new GameObject("CircuitLeads").transform;
                leadsRoot.SetParent(eqLayout, false);
            }
            var leads = SetupInteractiveLeads(leadsRoot.gameObject, goldMat, redLeadMat, blackLeadMat);

            // 6. Setup Display Board with World-Space Graph and Practical Guide
            var displayBoardGo = station.transform.Find("DisplayBoard")?.gameObject;
            if (displayBoardGo == null) return "DisplayBoard not found!";
            var (graph, guide, statusText, telemetry) = SetupDisplayBoard(displayBoardGo, darkMetalMat, cyanAccentMat);

            // 7. Setup Circuit Validation Manager
            var managerGo = station.transform.Find("DiodeCircuitManager")?.gameObject;
            if (managerGo == null)
            {
                managerGo = new GameObject("DiodeCircuitManager");
                managerGo.transform.SetParent(station.transform, false);
            }
            var manager = managerGo.GetComponent<XRCircuitValidationManager>();
            if (manager == null) manager = managerGo.AddComponent<XRCircuitValidationManager>();

            manager.SetReferences(
                powerSupply,
                diodeSelector,
                ammeterDisplay,
                voltmeterDisplay,
                graph,
                guide,
                statusText,
                leads,
                sockets
            );
            manager.SetTelemetry(telemetry);

            // 8. Wire quick convenience buttons on Display Board
            WireConvenienceButtons(displayBoardGo, manager);

            EditorUtility.SetDirty(station);
            return "Successfully assembled and wired XR Diode Workstation with " + sockets.Count + " sockets and " + leads.Count + " interactive leads!";
        }

        private static XRPowerSupplyController SetupPowerSupply(GameObject ps, Material darkMat, Material cyanMat)
        {
            var controller = ps.GetComponent<XRPowerSupplyController>();
            if (controller == null) controller = ps.AddComponent<XRPowerSupplyController>();

            // Readout Text mounted with uniform scale
            var dispWin = ps.transform.Find("DisplayWindow");
            if (dispWin != null)
            {
                var legacyPS = dispWin.Find("Text_PowerSupplyReadout");
                if (legacyPS != null) UnityEngine.Object.DestroyImmediate(legacyPS.gameObject);
            }
            TextMeshPro textDisplay = null;
            if (dispWin != null)
            {
                var textGo = ps.transform.Find("Text_PowerSupplyReadout")?.gameObject;
                if (textGo == null)
                {
                    textGo = new GameObject("Text_PowerSupplyReadout");
                    textGo.transform.SetParent(ps.transform, false);
                }
                textGo.transform.localPosition = new Vector3(0.0f, 0.23f, -0.21f);
                textGo.transform.localRotation = Quaternion.identity;
                textGo.transform.localScale = new Vector3(0.1f, 0.1f, 0.1f);
                textDisplay = textGo.GetComponent<TextMeshPro>();
                if (textDisplay == null) textDisplay = textGo.AddComponent<TextMeshPro>();
                textDisplay.fontSize = 2.4f;
                textDisplay.alignment = TextAlignmentOptions.Center;
                textDisplay.color = Color.white;
            }

            // Deactivate non-functional decorative knobs that occlude buttons
            var knobV = ps.transform.Find("Knob_Voltage");
            if (knobV != null) knobV.gameObject.SetActive(false);
            var knobC = ps.transform.Find("Knob_Current");
            if (knobC != null) knobC.gameObject.SetActive(false);

            // Output LED
            var led = ps.transform.Find("LED_PowerOutput");
            if (led == null)
            {
                var ledGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ledGo.name = "LED_PowerOutput";
                ledGo.transform.SetParent(ps.transform, false);
                ledGo.transform.localPosition = new Vector3(-0.19f, 0.23f, -0.21f);
                ledGo.transform.localScale = new Vector3(0.02f, 0.02f, 0.02f);
                var col = ledGo.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
                if (cyanMat != null) ledGo.GetComponent<MeshRenderer>().material = cyanMat;
                led = ledGo.transform;
            }

            controller.SetReferences(textDisplay, led.GetComponent<MeshRenderer>());

            // 3D Buttons for Voltage and Output with large, self-explanatory labels
            var btnRoot = ps.transform.Find("Buttons_VoltageControl");
            if (btnRoot != null) UnityEngine.Object.DestroyImmediate(btnRoot.gameObject);

            btnRoot = new GameObject("Buttons_VoltageControl").transform;
            btnRoot.SetParent(ps.transform, false);

            var p1 = CreatePhysicalButton(btnRoot, "Btn_Plus1V", "+1 V", new Vector3(-0.13f, 0.12f, -0.21f), new Vector3(0.058f, 0.036f, 0.018f), darkMat, () => controller.AdjustVoltage(1.0f));
            var p01 = CreatePhysicalButton(btnRoot, "Btn_Plus01V", "+0.1 V", new Vector3(-0.065f, 0.12f, -0.21f), new Vector3(0.058f, 0.036f, 0.018f), darkMat, () => controller.AdjustVoltage(0.1f));
            var m1 = CreatePhysicalButton(btnRoot, "Btn_Minus1V", "−1 V", new Vector3(-0.13f, 0.075f, -0.21f), new Vector3(0.058f, 0.036f, 0.018f), darkMat, () => controller.AdjustVoltage(-1.0f));
            var m01 = CreatePhysicalButton(btnRoot, "Btn_Minus01V", "−0.1 V", new Vector3(-0.065f, 0.075f, -0.21f), new Vector3(0.058f, 0.036f, 0.018f), darkMat, () => controller.AdjustVoltage(-0.1f));
            var tog = CreatePhysicalButton(btnRoot, "Btn_ToggleOutput", "OUTPUT ON/OFF", new Vector3(0.08f, 0.10f, -0.21f), new Vector3(0.12f, 0.040f, 0.018f), darkMat, () => controller.ToggleOutput());
            controller.WireButtons(p1, m1, p01, m01, tog);

            // Terminals
            SetupSocket(ps.transform.Find("Terminal_Pos"), TerminalID.PowerSupply_Pos, TerminalPolarity.Positive, "PS_POS");
            SetupSocket(ps.transform.Find("Terminal_Neg"), TerminalID.PowerSupply_Neg, TerminalPolarity.Negative, "PS_NEG");

            return controller;
        }

        private static XRDiodeBoardSelector SetupDiodeCircuitBoard(GameObject board, Material darkMat, Material cyanMat)
        {
            var selector = board.GetComponent<XRDiodeBoardSelector>();
            if (selector == null) selector = board.AddComponent<XRDiodeBoardSelector>();

            // Find switch lever
            var sw = board.transform.Find("Switch_DiodeSelect");
            var lever = sw?.Find("Lever");

            // Mode Label with uniform scale
            var labelGo = board.transform.Find("Text_ActiveMode")?.gameObject;
            if (labelGo == null)
            {
                labelGo = new GameObject("Text_ActiveMode");
                labelGo.transform.SetParent(board.transform, false);
            }
            labelGo.transform.localPosition = new Vector3(-0.165f, 0.041f, -0.050f);
            labelGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            labelGo.transform.localScale = Vector3.one;
            var labelTmp = labelGo.GetComponent<TextMeshPro>();
            if (labelTmp == null) labelTmp = labelGo.AddComponent<TextMeshPro>();
            labelTmp.fontSize = 0.17f;
            labelTmp.fontStyle = FontStyles.Bold;
            labelTmp.alignment = TextAlignmentOptions.Center;
            labelTmp.color = Color.white;

            // Indicator LEDs
            var ledPN = CreateOrGetIndicatorLed(board.transform, "LED_PN_Active", new Vector3(0.08f, 0.04f, -0.10f), cyanMat);
            var ledZener = CreateOrGetIndicatorLed(board.transform, "LED_Zener_Active", new Vector3(0.08f, 0.04f, 0.08f), cyanMat);

            selector.SetReferences(lever, labelTmp, ledPN, ledZener);

            // 3D Selector Buttons on the Board (large, clear labels)
            var btnRoot = board.transform.Find("Buttons_DiodeSelect");
            if (btnRoot != null) UnityEngine.Object.DestroyImmediate(btnRoot.gameObject);

            btnRoot = new GameObject("Buttons_DiodeSelect").transform;
            btnRoot.SetParent(board.transform, false);

            var fwd = CreatePhysicalButton(btnRoot, "Btn_PN_Fwd", "PN\nFORWARD", new Vector3(-0.14f, 0.045f, -0.16f), new Vector3(0.11f, 0.038f, 0.02f), darkMat, () => selector.SetMode(DiodeOperatingMode.PNForward), true);
            var rev = CreatePhysicalButton(btnRoot, "Btn_PN_Rev", "PN\nREVERSE", new Vector3(0.00f, 0.045f, -0.16f), new Vector3(0.11f, 0.038f, 0.02f), darkMat, () => selector.SetMode(DiodeOperatingMode.PNReverse), true);
            var zen = CreatePhysicalButton(btnRoot, "Btn_Zener", "ZENER\nREVERSE", new Vector3(0.14f, 0.045f, -0.16f), new Vector3(0.11f, 0.038f, 0.02f), darkMat, () => selector.SetMode(DiodeOperatingMode.ZenerReverse), true);
            selector.WireButtons(fwd, rev, zen);

            // Sockets on Circuit Board
            SetupSocket(board.transform.Find("Terminal_Input_Pos"), TerminalID.Board_Vin_Pos, TerminalPolarity.Positive, "VIN+");
            SetupSocket(board.transform.Find("Terminal_Input_Neg"), TerminalID.Board_Vin_Neg, TerminalPolarity.Negative, "VIN-");
            SetupSocket(board.transform.Find("Terminal_Ammeter_In"), TerminalID.Board_I_In, TerminalPolarity.Positive, "I_IN");
            SetupSocket(board.transform.Find("Terminal_Ammeter_Out"), TerminalID.Board_I_Out, TerminalPolarity.Negative, "I_OUT");
            SetupSocket(board.transform.Find("Terminal_TP_Anode"), TerminalID.Board_TP_Anode, TerminalPolarity.Positive, "TP1_ANODE");
            SetupSocket(board.transform.Find("Terminal_TP_Cathode"), TerminalID.Board_TP_Cathode, TerminalPolarity.Negative, "TP2_CATHODE");

            return selector;
        }

        private static XRInstrumentDisplay SetupInstrument(GameObject meter, InstrumentType type, Material darkMat)
        {
            var disp = meter.GetComponent<XRInstrumentDisplay>();
            if (disp == null) disp = meter.AddComponent<XRInstrumentDisplay>();

            // Clean up legacy text under FrontPanel/Display
            var dispWin = meter.transform.Find("FrontPanel/Display");
            if (dispWin != null)
            {
                var legacyVal = dispWin.Find("Text_Value");
                if (legacyVal != null) UnityEngine.Object.DestroyImmediate(legacyVal.gameObject);
                var legacyStat = dispWin.Find("Text_Status");
                if (legacyStat != null) UnityEngine.Object.DestroyImmediate(legacyStat.gameObject);
            }

            // High legibility value and status texts (mounted directly to meter with uniform scale)
            var valGo = meter.transform.Find("Text_MeterValue")?.gameObject;
            if (valGo == null)
            {
                valGo = new GameObject("Text_MeterValue");
                valGo.transform.SetParent(meter.transform, false);
            }
            valGo.transform.localPosition = new Vector3(0.0f, 0.215f, -0.205f);
            valGo.transform.localRotation = Quaternion.identity;
            valGo.transform.localScale = new Vector3(0.1f, 0.1f, 0.1f);
            var valText = valGo.GetComponent<TextMeshPro>();
            if (valText == null) valText = valGo.AddComponent<TextMeshPro>();
            valText.fontSize = 3.2f;
            valText.fontStyle = FontStyles.Bold;
            valText.alignment = TextAlignmentOptions.Center;

            var statGo = meter.transform.Find("Text_MeterStatus")?.gameObject;
            if (statGo == null)
            {
                statGo = new GameObject("Text_MeterStatus");
                statGo.transform.SetParent(meter.transform, false);
            }
            statGo.transform.localPosition = new Vector3(0.0f, 0.165f, -0.205f);
            statGo.transform.localRotation = Quaternion.identity;
            statGo.transform.localScale = new Vector3(0.1f, 0.1f, 0.1f);
            var statText = statGo.GetComponent<TextMeshPro>();
            if (statText == null) statText = statGo.AddComponent<TextMeshPro>();
            statText.fontSize = 2.0f;
            statText.fontStyle = FontStyles.Bold;
            statText.alignment = TextAlignmentOptions.Center;

            disp.SetReferences(type, valText, statText);

            // Sockets on meter
            var posTerm = meter.transform.Find("FrontPanel/Input_Pos");
            var negTerm = meter.transform.Find("FrontPanel/Input_Neg");

            TerminalID posId = (type == InstrumentType.Ammeter) ? TerminalID.Ammeter_Pos : TerminalID.Voltmeter_Pos;
            TerminalID negId = (type == InstrumentType.Ammeter) ? TerminalID.Ammeter_Neg : TerminalID.Voltmeter_Neg;

            SetupSocket(posTerm, posId, TerminalPolarity.Positive, (type == InstrumentType.Ammeter) ? "AM_POS" : "VM_POS");
            SetupSocket(negTerm, negId, TerminalPolarity.Negative, (type == InstrumentType.Ammeter) ? "AM_NEG" : "VM_NEG");

            return disp;
        }

        private static List<XRLeadAssembly> SetupInteractiveLeads(GameObject leadsRoot, Material goldMat, Material redMat, Material blackMat)
        {
            // Disable obsolete static segments
            for (int i = 0; i < leadsRoot.transform.childCount; i++)
            {
                var c = leadsRoot.transform.GetChild(i);
                if (c.name.StartsWith("Lead_") && c.GetComponent<XRLeadAssembly>() == null)
                {
                    c.gameObject.SetActive(false);
                }
            }

            // Create 6 reusable interactive lead assemblies
            var leads = new List<XRLeadAssembly>();

            // Resting positions staging on the workbench
            Vector3 baseRestingPos = new Vector3(-2.80f, 0.90f, 2.20f);

            leads.Add(CreateLeadAssembly(leadsRoot.transform, "Lead_PairA_SupplyPos_BoardVinPos", Color.red, redMat, goldMat, baseRestingPos + new Vector3(0.0f, 0.02f, 0.0f), baseRestingPos + new Vector3(0.12f, 0.02f, 0.0f)));
            leads.Add(CreateLeadAssembly(leadsRoot.transform, "Lead_PairB_SupplyNeg_BoardVinNeg", Color.black, blackMat, goldMat, baseRestingPos + new Vector3(0.0f, 0.02f, 0.05f), baseRestingPos + new Vector3(0.12f, 0.02f, 0.05f)));
            leads.Add(CreateLeadAssembly(leadsRoot.transform, "Lead_PairC_BoardIIn_AmmeterPos", Color.red, redMat, goldMat, baseRestingPos + new Vector3(0.0f, 0.02f, 0.10f), baseRestingPos + new Vector3(0.12f, 0.02f, 0.10f)));
            leads.Add(CreateLeadAssembly(leadsRoot.transform, "Lead_PairD_AmmeterNeg_BoardIOut", Color.black, blackMat, goldMat, baseRestingPos + new Vector3(0.0f, 0.02f, 0.15f), baseRestingPos + new Vector3(0.12f, 0.02f, 0.15f)));
            leads.Add(CreateLeadAssembly(leadsRoot.transform, "Lead_PairE_BoardTPAnode_VoltmeterPos", Color.red, redMat, goldMat, baseRestingPos + new Vector3(0.0f, 0.02f, 0.20f), baseRestingPos + new Vector3(0.12f, 0.02f, 0.20f)));
            leads.Add(CreateLeadAssembly(leadsRoot.transform, "Lead_PairF_BoardTPCathode_VoltmeterNeg", Color.black, blackMat, goldMat, baseRestingPos + new Vector3(0.0f, 0.02f, 0.25f), baseRestingPos + new Vector3(0.12f, 0.02f, 0.25f)));

            return leads;
        }

        private static XRLeadAssembly CreateLeadAssembly(Transform parent, string name, Color leadCol, Material colMat, Material goldMat, Vector3 restA, Vector3 restB)
        {
            var existing = parent.Find(name);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

            var leadGo = new GameObject(name);
            leadGo.transform.SetParent(parent, false);

            var assembly = leadGo.AddComponent<XRLeadAssembly>();

            // Create Connector A
            var conA = CreateConnector(leadGo.transform, "Connector_A", leadCol, colMat, goldMat, restA);
            // Create Connector B
            var conB = CreateConnector(leadGo.transform, "Connector_B", leadCol, colMat, goldMat, restB);

            assembly.SetReferences(conA, conB, leadCol, name);
            return assembly;
        }

        private static XRLeadConnector CreateConnector(Transform parent, string name, Color col, Material colMat, Material goldMat, Vector3 restPos)
        {
            var conGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            conGo.name = name;
            conGo.transform.SetParent(parent, false);
            conGo.transform.position = restPos;
            conGo.transform.localScale = new Vector3(0.022f, 0.045f, 0.022f);
            if (colMat != null) conGo.GetComponent<MeshRenderer>().material = colMat;

            // Pin child
            var pinGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pinGo.name = "BananaPin";
            pinGo.transform.SetParent(conGo.transform, false);
            pinGo.transform.localPosition = new Vector3(0f, -0.6f, 0f);
            pinGo.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
            var pinCol = pinGo.GetComponent<Collider>();
            if (pinCol != null) UnityEngine.Object.DestroyImmediate(pinCol);
            if (goldMat != null) pinGo.GetComponent<MeshRenderer>().material = goldMat;

            // Rigidbody
            var rb = conGo.GetComponent<Rigidbody>();
            if (rb == null) rb = conGo.AddComponent<Rigidbody>();
            rb.mass = 0.15f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            // XRGrabInteractable
            var grab = conGo.GetComponent<XRGrabInteractable>();
            if (grab == null) grab = conGo.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = true;
            grab.smoothPosition = true;
            grab.smoothRotation = true;

            // XRLeadConnector
            var con = conGo.AddComponent<XRLeadConnector>();
            con.SetAssemblyReference(parent.GetComponent<XRLeadAssembly>(), col, name);
            con.SetRestingPose(restPos, conGo.transform.rotation);

            return con;
        }

        private static void SetupSocket(Transform term, TerminalID id, TerminalPolarity pol, string label)
        {
            if (term == null) return;
            var sock = term.GetComponent<XRTerminalSocket>();
            if (sock == null) sock = term.gameObject.AddComponent<XRTerminalSocket>();

            var rend = term.GetComponentInChildren<MeshRenderer>();
            sock.SetIdentity(id, pol, label);

            // Add snap transform child if not present
            var snap = term.Find("SnapPoint");
            if (snap == null)
            {
                var snapGo = new GameObject("SnapPoint");
                snapGo.transform.SetParent(term, false);
                snapGo.transform.localPosition = Vector3.zero;
                snapGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // oriented vertically
            }
        }

        private static (DiodeIVGraphGraphic, XRDiodePracticalGuide, TextMeshPro, XRDiodeLiveTelemetry) SetupDisplayBoard(GameObject displayBoard, Material darkMat, Material cyanMat)
        {
            Vector3 boardCenter = new Vector3(-3.50f, 2.15f, 4.90f);

            var canvasGo = displayBoard.transform.Find("DisplayCanvas")?.gameObject;
            if (canvasGo == null)
            {
                canvasGo = new GameObject("DisplayCanvas");
                canvasGo.transform.SetParent(displayBoard.transform, false);
            }
            canvasGo.transform.position = boardCenter;
            canvasGo.transform.localRotation = Quaternion.identity;
            canvasGo.transform.localScale = new Vector3(0.001f, 0.001f, 0.001f);

            var canvas = canvasGo.GetComponent<Canvas>();
            if (canvas == null) canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var cam = Camera.main;
            if (cam != null) canvas.worldCamera = cam;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 10;

            if (canvasGo.GetComponent<GraphicRaycaster>() == null)
                canvasGo.AddComponent<GraphicRaycaster>();

            if (canvasGo.GetComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>() == null)
                canvasGo.AddComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>();

            var rect = canvasGo.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(2400, 900);

            // Background
            var bgGo = canvasGo.transform.Find("Panel_Background")?.gameObject;
            if (bgGo == null)
            {
                bgGo = new GameObject("Panel_Background");
                bgGo.transform.SetParent(canvasGo.transform, false);
                var bgRect = bgGo.AddComponent<RectTransform>();
                bgRect.anchorMin = Vector2.zero;
                bgRect.anchorMax = Vector2.one;
                bgRect.sizeDelta = Vector2.zero;
                var bgImg = bgGo.AddComponent<Image>();
                bgImg.color = new Color(0.05f, 0.09f, 0.15f, 0.96f);
            }

            // Left Side: Prominent Live Telemetry Dashboard
            var telGo = bgGo.transform.Find("Panel_Telemetry")?.gameObject;
            if (telGo != null) UnityEngine.Object.DestroyImmediate(telGo);

            telGo = new GameObject("Panel_Telemetry");
            telGo.transform.SetParent(bgGo.transform, false);
            var telRect = telGo.AddComponent<RectTransform>();
            telRect.anchorMin = new Vector2(0.02f, 0.05f);
            telRect.anchorMax = new Vector2(0.48f, 0.95f);
            telRect.sizeDelta = Vector2.zero;
            var telImg = telGo.AddComponent<Image>();
            telImg.color = new Color(0.06f, 0.11f, 0.18f, 0.92f);

            // Header Banner
            var titleGo = telGo.transform.Find("Text_Header")?.gameObject;
            if (titleGo == null)
            {
                titleGo = new GameObject("Text_Header");
                titleGo.transform.SetParent(telGo.transform, false);
                var tr = titleGo.AddComponent<RectTransform>();
                tr.anchorMin = new Vector2(0.04f, 0.89f);
                tr.anchorMax = new Vector2(0.96f, 0.97f);
                tr.sizeDelta = Vector2.zero;
            }
            var titleTmp = titleGo.GetComponent<TextMeshProUGUI>() ?? titleGo.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "LIVE CIRCUIT TELEMETRY";
            titleTmp.fontSize = 28;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = new Color(0.0f, 0.90f, 1.0f);

            // Status Badge
            var badgeGo = telGo.transform.Find("Text_StatusBadge")?.gameObject;
            if (badgeGo == null)
            {
                badgeGo = new GameObject("Text_StatusBadge");
                badgeGo.transform.SetParent(telGo.transform, false);
                var br = badgeGo.AddComponent<RectTransform>();
                br.anchorMin = new Vector2(0.04f, 0.79f);
                br.anchorMax = new Vector2(0.96f, 0.88f);
                br.sizeDelta = Vector2.zero;
            }
            var badgeTmp = badgeGo.GetComponent<TextMeshProUGUI>() ?? badgeGo.AddComponent<TextMeshProUGUI>();
            badgeTmp.fontSize = 28;
            badgeTmp.fontStyle = FontStyles.Bold;
            badgeTmp.alignment = TextAlignmentOptions.Center;
            badgeTmp.text = "<color=#FFB300>▲ OPEN CIRCUIT</color>";

            // 5 Telemetry Tiles
            var modeTmp = CreateTelemetryTile(telGo.transform, "Tile_Mode", "SELECTED MODE", new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.77f), Color.white);
            var vSupplyTmp = CreateTelemetryTile(telGo.transform, "Tile_Supply", "SUPPLY VOLTAGE (V_IN)", new Vector2(0.04f, 0.47f), new Vector2(0.48f, 0.60f), new Color(0.0f, 0.90f, 1.0f));
            var vDiodeTmp = CreateTelemetryTile(telGo.transform, "Tile_VDiode", "DIODE VOLTAGE (V_D)", new Vector2(0.52f, 0.47f), new Vector2(0.96f, 0.60f), new Color(0.0f, 1.0f, 0.5f));
            var iDiodeTmp = CreateTelemetryTile(telGo.transform, "Tile_IDiode", "DIODE CURRENT (I_D)", new Vector2(0.04f, 0.32f), new Vector2(0.48f, 0.45f), new Color(1.0f, 0.90f, 0.1f));
            var rDynTmp = CreateTelemetryTile(telGo.transform, "Tile_DynamicR", "DYNAMIC RESISTANCE (r_d)", new Vector2(0.52f, 0.32f), new Vector2(0.96f, 0.45f), Color.white);

            var telemetry = telGo.GetComponent<XRDiodeLiveTelemetry>() ?? telGo.AddComponent<XRDiodeLiveTelemetry>();
            telemetry.BindComponents(badgeTmp, modeTmp, vSupplyTmp, vDiodeTmp, iDiodeTmp, rDynTmp);

            // Optional Practical Guide reference preserved on sub-panel
            var guide = telGo.GetComponent<XRDiodePracticalGuide>();

            // Right Side: Graph
            var graphPanelGo = bgGo.transform.Find("Panel_Graph")?.gameObject;
            if (graphPanelGo != null) UnityEngine.Object.DestroyImmediate(graphPanelGo);

            graphPanelGo = new GameObject("Panel_Graph");
            graphPanelGo.transform.SetParent(bgGo.transform, false);
            var graphPanelRect = graphPanelGo.AddComponent<RectTransform>();
            graphPanelRect.anchorMin = new Vector2(0.50f, 0.05f);
            graphPanelRect.anchorMax = new Vector2(0.98f, 0.95f);
            graphPanelRect.sizeDelta = Vector2.zero;
            var graphPanelImg = graphPanelGo.AddComponent<Image>();
            graphPanelImg.color = new Color(0.03f, 0.07f, 0.12f, 0.95f);

            var graphGo = graphPanelGo.transform.Find("GraphGraphic")?.gameObject;
            if (graphGo == null)
            {
                graphGo = new GameObject("GraphGraphic");
                graphGo.transform.SetParent(graphPanelGo.transform, false);
                var graphRect = graphGo.AddComponent<RectTransform>();
                graphRect.anchorMin = Vector2.zero;
                graphRect.anchorMax = Vector2.one;
                graphRect.sizeDelta = Vector2.zero;
            }
            var graph = graphGo.GetComponent<DiodeIVGraphGraphic>();
            if (graph == null) graph = graphGo.AddComponent<DiodeIVGraphGraphic>();

            // Graph Title and Labels
            var gTitleGo = graphPanelGo.transform.Find("Text_GraphTitle")?.gameObject;
            if (gTitleGo == null)
            {
                gTitleGo = new GameObject("Text_GraphTitle");
                gTitleGo.transform.SetParent(graphPanelGo.transform, false);
                var titleR = gTitleGo.AddComponent<RectTransform>();
                titleR.anchorMin = new Vector2(0.05f, 0.90f);
                titleR.anchorMax = new Vector2(0.95f, 0.98f);
                titleR.sizeDelta = Vector2.zero;
            }
            var gTitleTmp = gTitleGo.GetComponent<TextMeshProUGUI>() ?? gTitleGo.AddComponent<TextMeshProUGUI>();
            gTitleTmp.text = "DIODE CHARACTERISTIC I-V PLOT";
            gTitleTmp.fontSize = 24;
            gTitleTmp.fontStyle = FontStyles.Bold;
            gTitleTmp.alignment = TextAlignmentOptions.Center;
            gTitleTmp.color = new Color(0.0f, 0.9f, 1.0f);

            var opGo = graphPanelGo.transform.Find("Text_OperatingPoint")?.gameObject;
            if (opGo == null)
            {
                opGo = new GameObject("Text_OperatingPoint");
                opGo.transform.SetParent(graphPanelGo.transform, false);
                var opR = opGo.AddComponent<RectTransform>();
                opR.anchorMin = new Vector2(0.05f, 0.83f);
                opR.anchorMax = new Vector2(0.95f, 0.89f);
                opR.sizeDelta = Vector2.zero;
            }
            var opTmp = opGo.GetComponent<TextMeshProUGUI>() ?? opGo.AddComponent<TextMeshProUGUI>();
            opTmp.text = "CIRCUIT STANDBY";
            opTmp.fontSize = 18;
            opTmp.alignment = TextAlignmentOptions.Center;
            opTmp.color = Color.white;

            var xLabelGo = graphPanelGo.transform.Find("Text_XLabel")?.gameObject;
            if (xLabelGo == null)
            {
                xLabelGo = new GameObject("Text_XLabel");
                xLabelGo.transform.SetParent(graphPanelGo.transform, false);
                var xR = xLabelGo.AddComponent<RectTransform>();
                xR.anchorMin = new Vector2(0.10f, 0.02f);
                xR.anchorMax = new Vector2(0.90f, 0.07f);
                xR.sizeDelta = Vector2.zero;
            }
            var xTmp = xLabelGo.GetComponent<TextMeshProUGUI>() ?? xLabelGo.AddComponent<TextMeshProUGUI>();
            xTmp.fontSize = 18;
            xTmp.alignment = TextAlignmentOptions.Center;
            xTmp.color = new Color(0.7f, 0.8f, 0.9f);

            var yLabelGo = graphPanelGo.transform.Find("Text_YLabel")?.gameObject;
            if (yLabelGo == null)
            {
                yLabelGo = new GameObject("Text_YLabel");
                yLabelGo.transform.SetParent(graphPanelGo.transform, false);
                var yR = yLabelGo.AddComponent<RectTransform>();
                yR.anchorMin = new Vector2(0.01f, 0.40f);
                yR.anchorMax = new Vector2(0.20f, 0.60f);
                yR.sizeDelta = Vector2.zero;
            }
            var yTmp = yLabelGo.GetComponent<TextMeshProUGUI>() ?? yLabelGo.AddComponent<TextMeshProUGUI>();
            yTmp.fontSize = 18;
            yTmp.alignment = TextAlignmentOptions.Center;
            yTmp.color = new Color(0.7f, 0.8f, 0.9f);

            graph.LinkTextReferences(gTitleTmp, xTmp, yTmp, opTmp, new List<TextMeshProUGUI>(), new List<TextMeshProUGUI>());

            // Status banner Text on wall board
            var statBannerGo = displayBoard.transform.Find("Text_CircuitStatusBanner")?.gameObject;
            if (statBannerGo == null)
            {
                statBannerGo = new GameObject("Text_CircuitStatusBanner");
                statBannerGo.transform.SetParent(displayBoard.transform, false);
                statBannerGo.transform.localRotation = Quaternion.identity;
                statBannerGo.transform.localScale = new Vector3(0.15f, 0.15f, 0.15f);
            }
            statBannerGo.transform.position = new Vector3(-3.50f, 1.67f, 4.90f);
            var statTmp = statBannerGo.GetComponent<TextMeshPro>() ?? statBannerGo.AddComponent<TextMeshPro>();
            statTmp.fontSize = 2.4f;
            statTmp.fontStyle = FontStyles.Bold;
            statTmp.alignment = TextAlignmentOptions.Center;
            statTmp.color = Color.white;

            return (graph, guide, statTmp, telemetry);
        }

        private static void WireConvenienceButtons(GameObject displayBoard, XRCircuitValidationManager manager)
        {
            var btnBar = displayBoard.transform.Find("ActionBar_Convenience");
            if (btnBar != null) UnityEngine.Object.DestroyImmediate(btnBar.gameObject);

            btnBar = new GameObject("ActionBar_Convenience").transform;
            btnBar.SetParent(displayBoard.transform, false);
            btnBar.position = new Vector3(-3.50f, 1.57f, 4.90f);

            var darkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ElectroLab/MAT_BenchFrame.mat");

            var qw = CreatePhysicalButton(btnBar, "Btn_QuickWire", "QUICK WIRE ALL", new Vector3(-0.60f, 0f, 0f), new Vector3(0.32f, 0.08f, 0.02f), darkMat, () => manager.QuickWireAll());
            var up = CreatePhysicalButton(btnBar, "Btn_UnplugAll", "UNPLUG ALL LEADS", new Vector3(-0.20f, 0f, 0f), new Vector3(0.32f, 0.08f, 0.02f), darkMat, () => manager.UnplugAllLeads());
            var pn = CreatePhysicalButton(btnBar, "Btn_PresetPN5V", "PRESET: 5V PN FWD", new Vector3(0.20f, 0f, 0f), new Vector3(0.32f, 0.08f, 0.02f), darkMat, () => manager.SetPresetPNForward5V());
            var zn = CreatePhysicalButton(btnBar, "Btn_PresetZener10V", "PRESET: 10V ZENER", new Vector3(0.60f, 0f, 0f), new Vector3(0.32f, 0.08f, 0.02f), darkMat, () => manager.SetPresetZener10V());
            manager.WireButtons(qw, up, pn, zn);
        }

        private static MeshRenderer CreateOrGetIndicatorLed(Transform parent, string name, Vector3 pos, Material mat)
        {
            var led = parent.Find(name);
            if (led == null)
            {
                var ledGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ledGo.name = name;
                ledGo.transform.SetParent(parent, false);
                ledGo.transform.localPosition = pos;
                ledGo.transform.localScale = new Vector3(0.015f, 0.015f, 0.015f);
                var col = ledGo.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
                if (mat != null) ledGo.GetComponent<MeshRenderer>().material = mat;
                return ledGo.GetComponent<MeshRenderer>();
            }
            return led.GetComponent<MeshRenderer>();
        }

        private static TextMeshProUGUI CreateTelemetryTile(Transform parent, string name, string labelText, Vector2 anchorMin, Vector2 anchorMax, Color valColor)
        {
            var existing = parent.Find(name);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

            var tileGo = new GameObject(name);
            tileGo.transform.SetParent(parent, false);
            var r = tileGo.AddComponent<RectTransform>();
            r.anchorMin = anchorMin;
            r.anchorMax = anchorMax;
            r.sizeDelta = Vector2.zero;
            var img = tileGo.AddComponent<Image>();
            img.color = new Color(0.04f, 0.08f, 0.14f, 0.90f);

            var lblGo = new GameObject("Label");
            lblGo.transform.SetParent(tileGo.transform, false);
            var lr = lblGo.AddComponent<RectTransform>();
            lr.anchorMin = new Vector2(0.05f, 0.60f);
            lr.anchorMax = new Vector2(0.95f, 0.95f);
            lr.sizeDelta = Vector2.zero;
            var ltmp = lblGo.AddComponent<TextMeshProUGUI>();
            ltmp.text = labelText;
            ltmp.fontSize = 18;
            ltmp.fontStyle = FontStyles.Bold;
            ltmp.color = new Color(0.6f, 0.75f, 0.9f);
            ltmp.alignment = TextAlignmentOptions.Left;

            var valGo = new GameObject("Value");
            valGo.transform.SetParent(tileGo.transform, false);
            var vr = valGo.AddComponent<RectTransform>();
            vr.anchorMin = new Vector2(0.05f, 0.05f);
            vr.anchorMax = new Vector2(0.95f, 0.65f);
            vr.sizeDelta = Vector2.zero;
            var vtmp = valGo.AddComponent<TextMeshProUGUI>();
            vtmp.text = "---";
            vtmp.fontSize = 36;
            vtmp.fontStyle = FontStyles.Bold;
            vtmp.color = valColor;
            vtmp.alignment = TextAlignmentOptions.Left;

            return vtmp;
        }

        private static XRPhysicalButton CreatePhysicalButton(Transform parent, string name, string label, Vector3 pos, Vector3 size, Material mat, Action onClick, bool isHorizontalFacing = false)
        {
            var bGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bGo.name = name;
            bGo.transform.SetParent(parent, false);
            bGo.transform.localPosition = pos;
            bGo.transform.localScale = size;
            if (isHorizontalFacing)
            {
                bGo.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
            }
            if (mat != null) bGo.GetComponent<MeshRenderer>().material = mat;

            var textGo = new GameObject("Text_Label");
            textGo.transform.SetParent(bGo.transform, false);
            
            float sf = 0.035f;
            textGo.transform.localPosition = new Vector3(0.0f, 0.0f, -0.55f);
            textGo.transform.localRotation = Quaternion.identity;
            textGo.transform.localScale = new Vector3(sf / size.x, sf / size.y, sf / size.z);

            var tmp = textGo.AddComponent<TextMeshPro>();
            tmp.text = label;
            tmp.fontSize = 2.8f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.0f, 0.95f, 1.0f);
            var rect = tmp.rectTransform;
            rect.sizeDelta = new Vector2(4f, 2f);

            var simInter = bGo.AddComponent<XRSimpleInteractable>();
            var physBtn = bGo.AddComponent<XRPhysicalButton>();
            physBtn.Configure(
                label,
                bGo.transform,
                bGo.GetComponent<MeshRenderer>(),
                new Color(0.10f, 0.18f, 0.28f),
                new Color(0.00f, 0.85f, 1.00f),
                new Color(0.00f, 1.00f, 0.75f)
            );

            if (onClick != null)
            {
                physBtn.onClick.AddListener(new UnityEngine.Events.UnityAction(onClick));
            }

            return physBtn;
        }
    }
}
