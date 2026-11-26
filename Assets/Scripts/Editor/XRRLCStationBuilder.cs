using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using ElectroLab.XR;
using ElectroLab.UI;
using ElectroLab.Simulation;

namespace ElectroLab.Editor
{
    /// <summary>
    /// Automated editor utility to assemble and wire the entire interactive R-L-C Series Workstation
    /// for XR Stage 3: Hands-On R-L-C Series Circuit Practical.
    /// </summary>
    public static class XRRLCStationBuilder
    {
        [MenuItem("ElectroLab/Build Interactive RLC Workstation")]
        public static string BuildAll()
        {
            var station = GameObject.Find("RLCStation");
            if (station == null) return "RLCStation not found in scene!";

            var eqLayout = station.transform.Find("EquipmentLayout");
            if (eqLayout == null) return "EquipmentLayout not found under RLCStation!";

            var darkMetalMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ElectroLab/MAT_BenchFrame.mat");
            var cyanAccentMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ElectroLab/MAT_LabCyanAccent.mat");
            var goldMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ElectroLab/MAT_GoldTerminal.mat");
            var redLeadMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ElectroLab/MAT_LeadRed.mat");
            var blackLeadMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ElectroLab/MAT_LeadBlack.mat");

            // 1. Setup Function Generator
            var fgGo = eqLayout.Find("FunctionGenerator")?.gameObject;
            if (fgGo == null) return "FunctionGenerator not found!";
            var functionGenerator = SetupFunctionGenerator(fgGo, darkMetalMat, cyanAccentMat);

            // 2. Setup RLC Circuit Board
            var boardGo = eqLayout.Find("RLCCircuitBoard")?.gameObject;
            if (boardGo == null) return "RLCCircuitBoard not found!";
            SetupRLCCircuitBoard(boardGo, darkMetalMat, cyanAccentMat, goldMat);

            // 3. Setup AC Current Meter
            var meterGo = eqLayout.Find("AC_Meter")?.gameObject;
            if (meterGo == null) return "AC_Meter not found!";
            meterGo.transform.position = new Vector3(4.26f, 0.88f, 2.70f);
            var acMeterDisplay = SetupACMeter(meterGo, darkMetalMat);

            // 4. Setup Oscilloscope
            var scopeGo = eqLayout.Find("Oscilloscope")?.gameObject;
            if (scopeGo == null) return "Oscilloscope not found!";
            scopeGo.transform.position = new Vector3(4.78f, 0.88f, 2.75f);
            var scopeGraphic = SetupOscilloscope(scopeGo, darkMetalMat);

            // 5. Setup Terminal Sockets & Disable Old Lead Renderers
            var leadsRoot = eqLayout.Find("CircuitLeads");
            if (leadsRoot == null)
            {
                leadsRoot = new GameObject("CircuitLeads").transform;
                leadsRoot.SetParent(eqLayout, false);
            }
            DisableLegacyLeadMeshes(leadsRoot.gameObject);

            // 6. Setup Interactive Circuit Leads (7 leads total)
            var leads = SetupInteractiveLeads(leadsRoot.gameObject, goldMat, redLeadMat, blackLeadMat);

            // Collect all RLC sockets
            var sockets = new List<XRTerminalSocket>();
            sockets.AddRange(station.GetComponentsInChildren<XRTerminalSocket>(true));

            // 7. Setup Connection Validator
            var validatorGo = station.transform.Find("RLCCircuitValidator")?.gameObject;
            if (validatorGo == null)
            {
                validatorGo = new GameObject("RLCCircuitValidator");
                validatorGo.transform.SetParent(station.transform, false);
            }
            var validator = validatorGo.GetComponent<XRRLCConnectionValidator>();
            if (validator == null) validator = validatorGo.AddComponent<XRRLCConnectionValidator>();
            validator.SetReferences(leads, sockets);

            // 8. Setup Display Board with Resonance Plot and Live Telemetry
            var displayBoardGo = station.transform.Find("DisplayBoard")?.gameObject;
            if (displayBoardGo == null) return "DisplayBoard not found!";
            var (graph, guide, statusText, telemetry) = SetupDisplayBoard(displayBoardGo, darkMetalMat, cyanAccentMat);

            // 9. Setup Master RLC Practical Controller
            var managerGo = station.transform.Find("RLCCircuitManager")?.gameObject;
            if (managerGo == null)
            {
                managerGo = new GameObject("RLCCircuitManager");
                managerGo.transform.SetParent(station.transform, false);
            }
            var controller = managerGo.GetComponent<XRRLCPracticalController>();
            if (controller == null) controller = managerGo.AddComponent<XRRLCPracticalController>();

            controller.SetReferences(
                functionGenerator,
                validator,
                acMeterDisplay,
                scopeGraphic,
                graph,
                guide,
                statusText
            );
            controller.SetTelemetry(telemetry);

            // Wire action bar convenience buttons
            WireConvenienceButtons(displayBoardGo, controller);

            EditorUtility.SetDirty(station);
            return "Successfully assembled and wired XR RLC Workstation with " + sockets.Count + " sockets and " + leads.Count + " interactive leads!";
        }

        private static XRFunctionGeneratorController SetupFunctionGenerator(GameObject fg, Material darkMat, Material cyanMat)
        {
            var controller = fg.GetComponent<XRFunctionGeneratorController>();
            if (controller == null) controller = fg.AddComponent<XRFunctionGeneratorController>();

            // Deactivate non-functional decorative knobs/buttons that could occlude controls
            var knobF = fg.transform.Find("Knob_Frequency");
            if (knobF != null) knobF.gameObject.SetActive(false);
            var knobA = fg.transform.Find("Knob_Amplitude");
            if (knobA != null) knobA.gameObject.SetActive(false);
            var w1 = fg.transform.Find("Btn_Waveform_1");
            if (w1 != null) w1.gameObject.SetActive(false);
            var w2 = fg.transform.Find("Btn_Waveform_2");
            if (w2 != null) w2.gameObject.SetActive(false);
            var w3 = fg.transform.Find("Btn_Waveform_3");
            if (w3 != null) w3.gameObject.SetActive(false);

            // Front Panel Display Window Readout (mounted with uniform scale)
            var dispWin = fg.transform.Find("DisplayWindow");
            if (dispWin != null)
            {
                var legacyFG = dispWin.Find("Text_GeneratorReadout");
                if (legacyFG != null) UnityEngine.Object.DestroyImmediate(legacyFG.gameObject);
            }
            TextMeshPro textDisplay = null;
            if (dispWin != null)
            {
                var textGo = fg.transform.Find("Text_GeneratorReadout")?.gameObject;
                if (textGo == null)
                {
                    textGo = new GameObject("Text_GeneratorReadout");
                    textGo.transform.SetParent(fg.transform, false);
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

            // Emissive Output LED
            var led = fg.transform.Find("LED_GeneratorOutput");
            if (led == null)
            {
                var ledGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ledGo.name = "LED_GeneratorOutput";
                ledGo.transform.SetParent(fg.transform, false);
                ledGo.transform.localPosition = new Vector3(0.02f, 0.035f, -0.21f);
                ledGo.transform.localScale = new Vector3(0.018f, 0.018f, 0.018f);
                var col = ledGo.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
                if (cyanMat != null) ledGo.GetComponent<MeshRenderer>().material = cyanMat;
                led = ledGo.transform;
            }

            controller.SetReferences(textDisplay, led.GetComponent<MeshRenderer>());

            // 3D Adjustment Buttons on Front Panel (Cleanly Grouped with Self-Explanatory Labels)
            var btnRoot = fg.transform.Find("Buttons_GeneratorControl");
            if (btnRoot != null) UnityEngine.Object.DestroyImmediate(btnRoot.gameObject);

            btnRoot = new GameObject("Buttons_GeneratorControl").transform;
            btnRoot.SetParent(fg.transform, false);

            // Group Labels
            var freqLblGo = new GameObject("Label_FrequencyGroup");
            freqLblGo.transform.SetParent(btnRoot, false);
            freqLblGo.transform.localPosition = new Vector3(-0.105f, 0.165f, -0.21f);
            freqLblGo.transform.localScale = new Vector3(0.1f, 0.1f, 0.1f);
            var fLblTmp = freqLblGo.AddComponent<TextMeshPro>();
            fLblTmp.text = "FREQUENCY ADJ";
            fLblTmp.fontSize = 1.6f;
            fLblTmp.fontStyle = FontStyles.Bold;
            fLblTmp.alignment = TextAlignmentOptions.Center;
            fLblTmp.color = new Color(0.0f, 0.90f, 1.0f);

            var ampLblGo = new GameObject("Label_AmplitudeGroup");
            ampLblGo.transform.SetParent(btnRoot, false);
            ampLblGo.transform.localPosition = new Vector3(0.100f, 0.165f, -0.21f);
            ampLblGo.transform.localScale = new Vector3(0.1f, 0.1f, 0.1f);
            var aLblTmp = ampLblGo.AddComponent<TextMeshPro>();
            aLblTmp.text = "AMPLITUDE ADJ";
            aLblTmp.fontSize = 1.6f;
            aLblTmp.fontStyle = FontStyles.Bold;
            aLblTmp.alignment = TextAlignmentOptions.Center;
            aLblTmp.color = new Color(1.0f, 0.90f, 0.2f);

            // Frequency buttons: +500 Hz, −500 Hz, +100 Hz, −100 Hz, +10 Hz, −10 Hz
            var p500 = CreatePhysicalButton(btnRoot, "Btn_Plus500Hz", "+500 Hz", new Vector3(-0.165f, 0.130f, -0.21f), new Vector3(0.052f, 0.034f, 0.016f), darkMat, () => controller.AdjustFrequency(500.0));
            var m500 = CreatePhysicalButton(btnRoot, "Btn_Minus500Hz", "−500 Hz", new Vector3(-0.165f, 0.082f, -0.21f), new Vector3(0.052f, 0.034f, 0.016f), darkMat, () => controller.AdjustFrequency(-500.0));
            var p100 = CreatePhysicalButton(btnRoot, "Btn_Plus100Hz", "+100 Hz", new Vector3(-0.105f, 0.130f, -0.21f), new Vector3(0.052f, 0.034f, 0.016f), darkMat, () => controller.AdjustFrequency(100.0));
            var m100 = CreatePhysicalButton(btnRoot, "Btn_Minus100Hz", "−100 Hz", new Vector3(-0.105f, 0.082f, -0.21f), new Vector3(0.052f, 0.034f, 0.016f), darkMat, () => controller.AdjustFrequency(-100.0));
            var p10 = CreatePhysicalButton(btnRoot, "Btn_Plus10Hz", "+10 Hz", new Vector3(-0.045f, 0.130f, -0.21f), new Vector3(0.052f, 0.034f, 0.016f), darkMat, () => controller.AdjustFrequency(10.0));
            var m10 = CreatePhysicalButton(btnRoot, "Btn_Minus10Hz", "−10 Hz", new Vector3(-0.045f, 0.082f, -0.21f), new Vector3(0.052f, 0.034f, 0.016f), darkMat, () => controller.AdjustFrequency(-10.0));

            // Amplitude buttons: +1 Vpk, −1 Vpk, +0.1 Vpk, −0.1 Vpk
            var p1v = CreatePhysicalButton(btnRoot, "Btn_Plus1V", "+1 Vpk", new Vector3(0.065f, 0.130f, -0.21f), new Vector3(0.056f, 0.034f, 0.016f), darkMat, () => controller.AdjustPeakVoltage(1.0));
            var m1v = CreatePhysicalButton(btnRoot, "Btn_Minus1V", "−1 Vpk", new Vector3(0.065f, 0.082f, -0.21f), new Vector3(0.056f, 0.034f, 0.016f), darkMat, () => controller.AdjustPeakVoltage(-1.0));
            var p01v = CreatePhysicalButton(btnRoot, "Btn_Plus01V", "+0.1 Vpk", new Vector3(0.135f, 0.130f, -0.21f), new Vector3(0.056f, 0.034f, 0.016f), darkMat, () => controller.AdjustPeakVoltage(0.1));
            var m01v = CreatePhysicalButton(btnRoot, "Btn_Minus01V", "−0.1 Vpk", new Vector3(0.135f, 0.082f, -0.21f), new Vector3(0.056f, 0.034f, 0.016f), darkMat, () => controller.AdjustPeakVoltage(-0.1));

            // Output Toggle Button
            var tog = CreatePhysicalButton(btnRoot, "Btn_ToggleOutput", "OUTPUT ON/OFF", new Vector3(-0.07f, 0.035f, -0.21f), new Vector3(0.12f, 0.036f, 0.018f), darkMat, () => controller.ToggleOutput());

            controller.SubscribeButtons();

            // Terminals on Generator
            SetupSocket(fg.transform.Find("Output_Pos"), TerminalID.RLC_Gen_Pos, TerminalPolarity.Positive, "GEN_OUT+");
            SetupSocket(fg.transform.Find("Output_Neg"), TerminalID.RLC_Gen_Neg, TerminalPolarity.Negative, "GEN_OUT-");

            return controller;
        }

        private static void SetupRLCCircuitBoard(GameObject board, Material darkMat, Material cyanMat, Material goldMat)
        {
            // Core series loop input terminals
            SetupSocket(board.transform.Find("Terminal_AC_Pos"), TerminalID.RLC_Board_In_Pos, TerminalPolarity.Positive, "AC_IN+");
            SetupSocket(board.transform.Find("Terminal_AC_Neg"), TerminalID.RLC_Board_Return, TerminalPolarity.Negative, "AC_RETURN");

            // Oscilloscope CH1 Test Points across AC input
            SetupSocket(board.transform.Find("Terminal_TP_R_In"), TerminalID.RLC_Board_TP_In_Pos, TerminalPolarity.Positive, "TP_VIN+");

            // Create CH1 ground test point if missing
            var tpInNeg = board.transform.Find("Terminal_TP_In_Neg");
            if (tpInNeg == null)
            {
                var tpGo = CreateTerminalObject(board.transform, "Terminal_TP_In_Neg", new Vector3(-0.25f, 0.0f, -0.18f), goldMat);
                tpInNeg = tpGo.transform;
            }
            SetupSocket(tpInNeg, TerminalID.RLC_Board_TP_In_Neg, TerminalPolarity.Negative, "TP_VIN-");

            // Oscilloscope CH2 Test Points across Capacitor
            var tpCapPos = board.transform.Find("Terminal_TP_Cap_Pos");
            if (tpCapPos == null)
            {
                var tpGo = CreateTerminalObject(board.transform, "Terminal_TP_Cap_Pos", new Vector3(0.15f, 0.0f, 0.18f), goldMat);
                tpCapPos = tpGo.transform;
            }
            SetupSocket(tpCapPos, TerminalID.RLC_Board_TP_Cap_Pos, TerminalPolarity.Positive, "TP_VC+");

            SetupSocket(board.transform.Find("Terminal_TP_C_Out"), TerminalID.RLC_Board_TP_Cap_Neg, TerminalPolarity.Negative, "TP_VC-");
        }

        private static XRInstrumentDisplay SetupACMeter(GameObject meter, Material darkMat)
        {
            var disp = meter.GetComponent<XRInstrumentDisplay>();
            if (disp == null) disp = meter.AddComponent<XRInstrumentDisplay>();

            var dispWin = meter.transform.Find("FrontPanel/Display");
            if (dispWin != null)
            {
                var legacyVal = dispWin.Find("Text_Value");
                if (legacyVal != null) UnityEngine.Object.DestroyImmediate(legacyVal.gameObject);
                var legacyStat = dispWin.Find("Text_Status");
                if (legacyStat != null) UnityEngine.Object.DestroyImmediate(legacyStat.gameObject);
            }
            TextMeshPro valText = null;
            TextMeshPro statText = null;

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
            valText = valGo.GetComponent<TextMeshPro>();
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
            statText = statGo.GetComponent<TextMeshPro>();
            if (statText == null) statText = statGo.AddComponent<TextMeshPro>();
            statText.fontSize = 2.0f;
            statText.fontStyle = FontStyles.Bold;
            statText.alignment = TextAlignmentOptions.Center;

            disp.SetReferences(InstrumentType.Ammeter, valText, statText);

            // Setup AC Meter Terminals
            SetupSocket(meter.transform.Find("FrontPanel/Input_Pos"), TerminalID.RLC_Meter_Pos, TerminalPolarity.Positive, "METER_POS");
            SetupSocket(meter.transform.Find("FrontPanel/Input_Neg"), TerminalID.RLC_Meter_Neg, TerminalPolarity.Negative, "METER_COM");

            return disp;
        }

        private static RLCWaveformDisplayGraphic SetupOscilloscope(GameObject scope, Material darkMat)
        {
            var screenGrid = scope.transform.Find("ScreenGrid");
            if (screenGrid == null) return null;

            // Setup Sockets on BNC connectors
            var bnc1 = scope.transform.Find("BNC_CH1");
            var bnc2 = scope.transform.Find("BNC_CH2");

            // Clean up any legacy nested ground sockets under bnc
            if (bnc1 != null)
            {
                var legacyGnd = bnc1.Find("Socket_CH1_Gnd");
                if (legacyGnd != null) UnityEngine.Object.DestroyImmediate(legacyGnd.gameObject);
            }
            if (bnc2 != null)
            {
                var legacyGnd = bnc2.Find("Socket_CH2_Gnd");
                if (legacyGnd != null) UnityEngine.Object.DestroyImmediate(legacyGnd.gameObject);
            }

            SetupSocket(bnc1, TerminalID.RLC_Scope_CH1_Pos, TerminalPolarity.Positive, "SCOPE_CH1+");

            // Add ground socket for CH1 4.5cm below BNC1
            var bnc1Gnd = scope.transform.Find("Socket_CH1_Gnd");
            if (bnc1Gnd == null)
            {
                var gndGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                gndGo.name = "Socket_CH1_Gnd";
                gndGo.transform.SetParent(scope.transform, false);
                gndGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                gndGo.transform.localScale = new Vector3(0.018f, 0.012f, 0.018f);
                if (darkMat != null) gndGo.GetComponent<MeshRenderer>().material = darkMat;
                bnc1Gnd = gndGo.transform;
            }
            bnc1Gnd.position = bnc1.position + new Vector3(0.0f, -0.045f, 0.0f);
            SetupSocket(bnc1Gnd, TerminalID.RLC_Scope_CH1_Neg, TerminalPolarity.Negative, "SCOPE_CH1-");

            SetupSocket(bnc2, TerminalID.RLC_Scope_CH2_Pos, TerminalPolarity.Positive, "SCOPE_CH2+");

            // Add ground socket for CH2 4.5cm below BNC2
            var bnc2Gnd = scope.transform.Find("Socket_CH2_Gnd");
            if (bnc2Gnd == null)
            {
                var gndGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                gndGo.name = "Socket_CH2_Gnd";
                gndGo.transform.SetParent(scope.transform, false);
                gndGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                gndGo.transform.localScale = new Vector3(0.018f, 0.012f, 0.018f);
                if (darkMat != null) gndGo.GetComponent<MeshRenderer>().material = darkMat;
                bnc2Gnd = gndGo.transform;
            }
            bnc2Gnd.position = bnc2.position + new Vector3(0.0f, -0.045f, 0.0f);
            SetupSocket(bnc2Gnd, TerminalID.RLC_Scope_CH2_Neg, TerminalPolarity.Negative, "SCOPE_CH2-");

            // World Space Scope Screen Canvas (mounted directly to scope root with uniform 0.001 scale)
            var legacyCanvas = screenGrid.Find("ScopeScreenCanvas");
            if (legacyCanvas != null) UnityEngine.Object.DestroyImmediate(legacyCanvas.gameObject);

            var toDestroy = new List<GameObject>();
            for (int i = 0; i < scope.transform.childCount; i++)
            {
                var c = scope.transform.GetChild(i);
                if (c.name == "ScopeScreenCanvas") toDestroy.Add(c.gameObject);
            }
            foreach (var d in toDestroy) UnityEngine.Object.DestroyImmediate(d);

            var canvasGo = new GameObject("ScopeScreenCanvas");
            canvasGo.transform.SetParent(scope.transform, false);
            canvasGo.transform.localPosition = new Vector3(-0.06f, 0.19f, -0.196f);
            canvasGo.transform.localRotation = Quaternion.identity;
            canvasGo.transform.localScale = new Vector3(0.001f, 0.001f, 0.001f);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var cam = Camera.main;
            if (cam != null) canvas.worldCamera = cam;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 10;

            var rect = canvasGo.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(300, 200);

            // Screen Graphic
            var graphicGo = new GameObject("Graphic_Waveforms");
            graphicGo.transform.SetParent(canvasGo.transform, false);
            var r = graphicGo.AddComponent<RectTransform>();
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.sizeDelta = Vector2.zero;

            var graphic = graphicGo.AddComponent<RLCWaveformDisplayGraphic>();

            // Overlay Readout Texts located in corners so they never overlap the center waveform traces
            var ch1Text = CreateScopeText(canvasGo.transform, "Text_CH1", new Vector2(6f, -6f), TextAlignmentOptions.TopLeft, new Color(1f, 0.9f, 0.2f));
            var ch2Text = CreateScopeText(canvasGo.transform, "Text_CH2", new Vector2(6f, 6f), TextAlignmentOptions.BottomLeft, new Color(0f, 0.9f, 1f));
            var tbText = CreateScopeText(canvasGo.transform, "Text_Timebase", new Vector2(-6f, -6f), TextAlignmentOptions.TopRight, Color.white);
            var statText = CreateScopeText(canvasGo.transform, "Text_Status", new Vector2(-6f, 6f), TextAlignmentOptions.BottomRight, Color.white);

            graphic.LinkTextReferences(ch1Text, ch2Text, tbText, statText);
            return graphic;
        }

        private static TextMeshProUGUI CreateScopeText(Transform parent, string name, Vector2 offset, TextAlignmentOptions align, Color col)
        {
            var existing = parent.Find(name);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<RectTransform>();
            r.anchorMin = (align == TextAlignmentOptions.TopLeft) ? new Vector2(0f, 1f) :
                          (align == TextAlignmentOptions.TopRight) ? new Vector2(1f, 1f) :
                          (align == TextAlignmentOptions.BottomLeft) ? new Vector2(0f, 0f) :
                          (align == TextAlignmentOptions.BottomRight) ? new Vector2(1f, 0f) : new Vector2(0.5f, 0.5f);
            r.anchorMax = r.anchorMin;
            r.pivot = r.anchorMin;
            r.anchoredPosition = offset;
            r.sizeDelta = (align == TextAlignmentOptions.TopLeft || align == TextAlignmentOptions.BottomLeft) ? new Vector2(180, 18) : new Vector2(120, 18);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 11.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.alignment = align;
            tmp.color = col;
            return tmp;
        }

        private static void DisableLegacyLeadMeshes(GameObject leadsRoot)
        {
            var oldRends = leadsRoot.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var r in oldRends)
            {
                if (r.transform.parent != null && r.transform.parent.name.StartsWith("Lead_"))
                {
                    r.enabled = false;
                }
            }
        }

        private static List<XRLeadAssembly> SetupInteractiveLeads(GameObject leadsRoot, Material goldMat, Material redMat, Material blackMat)
        {
            var leads = new List<XRLeadAssembly>();

            // Colors for leads
            Color redCol = new Color(0.95f, 0.15f, 0.15f, 1.0f);
            Color blackCol = new Color(0.12f, 0.12f, 0.14f, 1.0f);
            Color yellowCol = new Color(1.0f, 0.88f, 0.15f, 1.0f);
            Color cyanCol = new Color(0.0f, 0.90f, 1.0f, 1.0f);

            // Tabletop resting positions in front of RLC workstation
            // Workstation is centered at X = 3.50, Y = 0.88, Z = 2.60
            // Lead 1: Core Loop Gen Pos -> Board Vin Pos (Red)
            leads.Add(CreateLeadAssembly(leadsRoot.transform, "Lead_RLC_Loop_GenToBoard", redCol, redMat, goldMat,
                new Vector3(2.60f, 0.885f, 2.45f), new Vector3(3.05f, 0.885f, 2.45f)));

            // Lead 2: Core Loop Board Return -> AC Meter Pos (Red)
            leads.Add(CreateLeadAssembly(leadsRoot.transform, "Lead_RLC_Loop_BoardToMeter", redCol, redMat, goldMat,
                new Vector3(3.20f, 0.885f, 2.45f), new Vector3(4.35f, 0.885f, 2.38f)));

            // Lead 3: Core Loop AC Meter Neg -> Gen Neg (Black)
            leads.Add(CreateLeadAssembly(leadsRoot.transform, "Lead_RLC_Loop_MeterToGen", blackCol, blackMat, goldMat,
                new Vector3(4.40f, 0.885f, 2.35f), new Vector3(2.65f, 0.885f, 2.42f)));

            // Lead 4: Scope CH1 Signal (Yellow) -> Board TP Vin+
            leads.Add(CreateLeadAssembly(leadsRoot.transform, "Lead_RLC_Scope_CH1_Signal", yellowCol, redMat, goldMat,
                new Vector3(3.35f, 0.885f, 2.45f), new Vector3(4.55f, 0.885f, 2.70f)));

            // Lead 5: Scope CH1 Ground (Black) -> Board TP Vin-
            leads.Add(CreateLeadAssembly(leadsRoot.transform, "Lead_RLC_Scope_CH1_Ground", blackCol, blackMat, goldMat,
                new Vector3(3.38f, 0.885f, 2.42f), new Vector3(4.58f, 0.885f, 2.68f)));

            // Lead 6: Scope CH2 Signal (Cyan) -> Board TP Cap+
            leads.Add(CreateLeadAssembly(leadsRoot.transform, "Lead_RLC_Scope_CH2_Signal", cyanCol, redMat, goldMat,
                new Vector3(3.65f, 0.885f, 2.45f), new Vector3(4.62f, 0.885f, 2.70f)));

            // Lead 7: Scope CH2 Ground (Black) -> Board TP Cap-
            leads.Add(CreateLeadAssembly(leadsRoot.transform, "Lead_RLC_Scope_CH2_Ground", blackCol, blackMat, goldMat,
                new Vector3(3.75f, 0.885f, 2.42f), new Vector3(4.65f, 0.885f, 2.68f)));

            return leads;
        }

        private static XRLeadAssembly CreateLeadAssembly(Transform parent, string name, Color leadCol, Material colMat, Material goldMat, Vector3 restA, Vector3 restB)
        {
            var existing = parent.Find(name);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

            var leadGo = new GameObject(name);
            leadGo.transform.SetParent(parent, false);

            var assembly = leadGo.AddComponent<XRLeadAssembly>();
            var conA = CreateConnector(leadGo.transform, "Connector_A", leadCol, colMat, goldMat, restA);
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

            sock.SetIdentity(id, pol, label);

            var snap = term.Find("SnapPoint");
            if (snap == null)
            {
                var snapGo = new GameObject("SnapPoint");
                snapGo.transform.SetParent(term, false);
                snapGo.transform.localPosition = Vector3.zero;
                snapGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }

        private static GameObject CreateTerminalObject(Transform parent, string name, Vector3 localPos, Material goldMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = "Post";
            post.transform.SetParent(go.transform, false);
            post.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            post.transform.localScale = new Vector3(0.015f, 0.02f, 0.015f);
            if (goldMat != null) post.GetComponent<MeshRenderer>().material = goldMat;

            return go;
        }

        private static (RLCFrequencyResponseGraphic, XRRLCPracticalGuide, TextMeshPro, XRRLCLiveTelemetry) SetupDisplayBoard(GameObject displayBoard, Material darkMat, Material cyanMat)
        {
            // Position matches RLCStation DisplayBoard center at X = +3.50, Y = 2.15, Z = 4.90
            Vector3 boardCenter = new Vector3(3.50f, 2.15f, 4.90f);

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
            titleTmp.text = "LIVE RLC RESONANCE TELEMETRY";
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

            // 6 Telemetry Tiles in a balanced 2-column grid
            var freqTmp = CreateTelemetryTile(telGo.transform, "Tile_Freq", "GENERATOR FREQ (f)", new Vector2(0.04f, 0.54f), new Vector2(0.48f, 0.76f), new Color(0.0f, 0.90f, 1.0f));
            var resFreqTmp = CreateTelemetryTile(telGo.transform, "Tile_ResFreq", "RESONANT FREQ (f_0)", new Vector2(0.52f, 0.54f), new Vector2(0.96f, 0.76f), new Color(1.0f, 0.90f, 0.2f));
            
            var zTmp = CreateTelemetryTile(telGo.transform, "Tile_Impedance", "TOTAL IMPEDANCE (|Z|)", new Vector2(0.04f, 0.29f), new Vector2(0.48f, 0.51f), Color.white);
            var iRmsTmp = CreateTelemetryTile(telGo.transform, "Tile_Current", "RMS CURRENT (I_rms)", new Vector2(0.52f, 0.29f), new Vector2(0.96f, 0.51f), new Color(0.0f, 1.0f, 0.5f));
            
            var phaseTmp = CreateTelemetryTile(telGo.transform, "Tile_Phase", "PHASE ANGLE (φ)", new Vector2(0.04f, 0.04f), new Vector2(0.48f, 0.26f), new Color(1.0f, 0.75f, 0.2f));
            var capVTmp = CreateTelemetryTile(telGo.transform, "Tile_CapVoltage", "CAPACITOR VOLTAGE (V_C)", new Vector2(0.52f, 0.04f), new Vector2(0.96f, 0.26f), new Color(0.0f, 0.90f, 1.0f));

            var telemetry = telGo.GetComponent<XRRLCLiveTelemetry>() ?? telGo.AddComponent<XRRLCLiveTelemetry>();
            telemetry.BindComponents(badgeTmp, freqTmp, resFreqTmp, zTmp, iRmsTmp, phaseTmp, capVTmp);

            // Optional Practical Guide reference preserved
            var guide = telGo.GetComponent<XRRLCPracticalGuide>();

            // Right Side: Resonance Frequency Response Graph
            var graphPanelGo = bgGo.transform.Find("Panel_Graph")?.gameObject;
            if (graphPanelGo != null) UnityEngine.Object.DestroyImmediate(graphPanelGo);

            graphPanelGo = new GameObject("Panel_Graph");
            graphPanelGo.transform.SetParent(bgGo.transform, false);
            var graphPanelRect = graphPanelGo.AddComponent<RectTransform>();
            graphPanelRect.anchorMin = new Vector2(0.50f, 0.05f);
            graphPanelRect.anchorMax = new Vector2(0.98f, 0.95f);
            graphPanelRect.sizeDelta = Vector2.zero;
            var graphPanelImg = graphPanelGo.AddComponent<Image>();
            graphPanelImg.color = new Color(0.08f, 0.13f, 0.20f, 0.85f);

            var graphGo = graphPanelGo.transform.Find("Graph_Graphic")?.gameObject;
            if (graphGo == null)
            {
                graphGo = new GameObject("Graph_Graphic");
                graphGo.transform.SetParent(graphPanelGo.transform, false);
                var graphRect = graphGo.AddComponent<RectTransform>();
                graphRect.anchorMin = Vector2.zero;
                graphRect.anchorMax = Vector2.one;
                graphRect.offsetMin = new Vector2(20, 50);
                graphRect.offsetMax = new Vector2(-20, -50);
            }
            var graph = graphGo.GetComponent<RLCFrequencyResponseGraphic>();
            if (graph == null) graph = graphGo.AddComponent<RLCFrequencyResponseGraphic>();

            // Title and labels
            var gTitleTmp = CreatePanelText(graphPanelGo.transform, "Text_Title", "<b><size=24><color=#00E5FF>R-L-C SERIES RESONANCE FREQUENCY RESPONSE</color></size></b>", new Vector2(0f, 380f));
            var xLabelTmp = CreatePanelText(graphPanelGo.transform, "Text_XLabel", "Frequency f (Hz) [Log Scale]", new Vector2(0f, -390f));
            var yLabelTmp = CreatePanelText(graphPanelGo.transform, "Text_YLabel", "RMS Current I_rms (mA)", new Vector2(-460f, 0f), 90f);
            var opTmp = CreatePanelText(graphPanelGo.transform, "Text_OperatingPoint", "OPERATING POINT: STANDBY", new Vector2(0f, -350f));

            var xTicks = new List<TextMeshProUGUI>();
            var xTickVals = new string[] { "100", "300", "1k", "3.06k", "10k" };
            float[] xNorms = { 0.10f, 0.32f, 0.52f, 0.72f, 0.92f };
            for (int i = 0; i < xNorms.Length; i++)
            {
                float px = -420f + xNorms[i] * 900f;
                var t = CreatePanelText(graphPanelGo.transform, "Text_XTick_" + i, xTickVals[i], new Vector2(px, -330f));
                t.fontSize = 18f;
                xTicks.Add(t);
            }

            var yTicks = new List<TextMeshProUGUI>();
            for (int i = 0; i <= 4; i++)
            {
                float py = -270f + (i / 4f) * 580f;
                var t = CreatePanelText(graphPanelGo.transform, "Text_YTick_" + i, (i * 10).ToString(), new Vector2(-460f, py));
                t.fontSize = 18f;
                yTicks.Add(t);
            }

            graph.LinkTextReferences(gTitleTmp, xLabelTmp, yLabelTmp, opTmp, xTicks, yTicks);

            // Bottom Banner on DisplayBoard: Live Status
            var statusBannerGo = displayBoard.transform.Find("Text_CircuitStatusBanner")?.gameObject;
            if (statusBannerGo == null)
            {
                statusBannerGo = new GameObject("Text_CircuitStatusBanner");
                statusBannerGo.transform.SetParent(displayBoard.transform, false);
            }
            statusBannerGo.transform.position = new Vector3(3.50f, 1.55f, 4.90f);
            statusBannerGo.transform.localRotation = Quaternion.identity;
            statusBannerGo.transform.localScale = new Vector3(0.18f, 0.18f, 0.18f);

            var statusTmp = statusBannerGo.GetComponent<TextMeshPro>();
            if (statusTmp == null) statusTmp = statusBannerGo.AddComponent<TextMeshPro>();
            statusTmp.fontSize = 2.6f;
            statusTmp.alignment = TextAlignmentOptions.Center;
            statusTmp.text = "<color=#FFB300><b>[ OPEN CIRCUIT: Connect R-L-C circuit leads ]</b></color>";

            return (graph, guide, statusTmp, telemetry);
        }

        private static TextMeshProUGUI CreatePanelText(Transform parent, string name, string text, Vector2 anchoredPos, float rotZ = 0f)
        {
            var go = parent.Find(name)?.gameObject;
            if (go == null)
            {
                go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var r = go.AddComponent<RectTransform>();
                r.anchoredPosition = anchoredPos;
                r.sizeDelta = new Vector2(800, 40);
                if (Mathf.Abs(rotZ) > 0.01f) r.localRotation = Quaternion.Euler(0f, 0f, rotZ);
            }
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (tmp == null) tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 18f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            return tmp;
        }

        private static void WireConvenienceButtons(GameObject displayBoard, XRRLCPracticalController controller)
        {
            var darkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ElectroLab/MAT_BenchFrame.mat");

            var barGo = displayBoard.transform.Find("ActionBar_Convenience")?.gameObject;
            if (barGo != null) UnityEngine.Object.DestroyImmediate(barGo);

            barGo = new GameObject("ActionBar_Convenience");
            barGo.transform.SetParent(displayBoard.transform, false);
            barGo.transform.position = new Vector3(3.50f, 1.35f, 4.90f);

            var qw = CreatePhysicalButton(barGo.transform, "Btn_QuickWire", "WIRE ALL", new Vector3(-0.40f, 0f, 0f), new Vector3(0.16f, 0.045f, 0.02f), darkMat, () => controller.QuickWireAll());
            var up = CreatePhysicalButton(barGo.transform, "Btn_UnplugAll", "UNPLUG ALL", new Vector3(-0.20f, 0f, 0f), new Vector3(0.16f, 0.045f, 0.02f), darkMat, () => controller.UnplugAllLeads());
            var res = CreatePhysicalButton(barGo.transform, "Btn_SetResonance", "PRESET: RESONANCE", new Vector3(0.04f, 0f, 0f), new Vector3(0.24f, 0.045f, 0.02f), darkMat, () => controller.SetPresetResonance());
            var b100 = CreatePhysicalButton(barGo.transform, "Btn_Set100Hz", "PRESET: 100 Hz", new Vector3(0.26f, 0f, 0f), new Vector3(0.18f, 0.045f, 0.02f), darkMat, () => controller.SetPreset100Hz());
            var b10k = CreatePhysicalButton(barGo.transform, "Btn_Set10kHz", "PRESET: 10 kHz", new Vector3(0.46f, 0f, 0f), new Vector3(0.18f, 0.045f, 0.02f), darkMat, () => controller.SetPreset10kHz());

            // By default, convenience action bar is hidden during student practical
            barGo.SetActive(false);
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

        private static XRPhysicalButton CreatePhysicalButton(Transform parent, string name, string label, Vector3 localPos, Vector3 size, Material darkMat, Action onClick)
        {
            var btnGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            btnGo.name = name;
            btnGo.transform.SetParent(parent, false);
            btnGo.transform.localPosition = localPos;
            btnGo.transform.localScale = size;
            if (darkMat != null) btnGo.GetComponent<MeshRenderer>().material = darkMat;

            var interactable = btnGo.GetComponent<XRSimpleInteractable>();
            if (interactable == null) interactable = btnGo.AddComponent<XRSimpleInteractable>();

            var physBtn = btnGo.AddComponent<XRPhysicalButton>();
            physBtn.Configure(
                label,
                btnGo.transform,
                btnGo.GetComponent<MeshRenderer>(),
                new Color(0.10f, 0.18f, 0.28f),
                new Color(0.00f, 0.85f, 1.00f),
                new Color(0.00f, 1.00f, 0.75f)
            );

            if (onClick != null)
            {
                physBtn.onClick.AddListener(new UnityEngine.Events.UnityAction(onClick));
            }

            // Text Label with uniform scale
            var textGo = new GameObject("Text_Label");
            textGo.transform.SetParent(btnGo.transform, false);
            textGo.transform.localPosition = new Vector3(0f, 0f, -0.55f);
            textGo.transform.localRotation = Quaternion.identity;
            
            float sf = 0.035f;
            textGo.transform.localScale = new Vector3(sf / size.x, sf / size.y, sf / size.z);

            var tmp = textGo.AddComponent<TextMeshPro>();
            tmp.text = label;
            tmp.fontSize = 2.8f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.0f, 0.95f, 1.0f);
            var rect = tmp.rectTransform;
            rect.sizeDelta = new Vector2(4f, 2f);

            return physBtn;
        }
    }
}
