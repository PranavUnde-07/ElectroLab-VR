using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;
using TMPro;
using ElectroLab.Menu;

namespace ElectroLab.EditorTools
{
    /// <summary>
    /// Editor automation tool that constructs the AAA VR Opening Menu scene (ElectroLab_Menu.unity).
    /// Features:
    /// - Ergonomic VR world-space frosted glass floating window fitted to comfortable Quest 3S field of view
    /// - High-resolution, razor-sharp TextMeshPro rendering without blur or pixelation
    /// - Elimination of all unsupported Unicode emoji characters
    /// - Complete mouse and VR controller raycast interactivity with audio-haptic feedback
    /// - Asynchronous scene loading transition into ElectroLab_Main
    /// </summary>
    public static class VROpeningMenuSceneBuilder
    {
        [MenuItem("ElectroLab/Rebuild Opening Menu Scene (Clean & Sharp)", false, 10)]
        public static string BuildScene()
        {
            // 1. Create a fresh scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 2. Load Assets & Resources
            var tmpFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            var buttonPopClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/DemoAssets/Audio/Button Pop.wav");
            var panel9Slice = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/Menu/TEX_GlassPanel_9Slice.png");
            var btn9Slice = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/Menu/TEX_GlassButton_9Slice.png");
            var glass3DMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Menu/M_FrostedGlass_Window.mat");
            var xrRigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab");
            var simPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Samples/XR Interaction Toolkit/3.6.1/XR Device Simulator/XR Device Simulator.prefab");

            // 3. Setup Atmospheric Lighting
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.04f, 0.08f, 0.16f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.02f, 0.05f, 0.12f);
            RenderSettings.fogDensity = 0.035f;

            var keyLightGo = new GameObject("Menu_SpecularKeyLight");
            var keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Point;
            keyLight.color = new Color(0.40f, 0.85f, 1.00f);
            keyLight.intensity = 1.2f;
            keyLight.range = 4.0f;
            keyLightGo.transform.position = new Vector3(0.0f, 1.50f, 1.00f);

            // 4. Setup XR Interaction Manager
            var xrMgrGo = new GameObject("XR Interaction Manager");
            xrMgrGo.AddComponent<XRInteractionManager>();

            // 5. Instantiate XR Origin (XR Rig)
            GameObject xrRigGo = null;
            if (xrRigPrefab != null)
            {
                xrRigGo = (GameObject)PrefabUtility.InstantiatePrefab(xrRigPrefab);
                xrRigGo.name = "XR Origin (XR Rig)";
            }
            else
            {
                xrRigGo = new GameObject("XR Origin (XR Rig)");
                xrRigGo.AddComponent<Unity.XR.CoreUtils.XROrigin>();
            }
            xrRigGo.transform.position = Vector3.zero;
            xrRigGo.transform.rotation = Quaternion.identity;

            // In opening menu, disable locomotion
            var locomotion = xrRigGo.transform.Find("Locomotion");
            if (locomotion != null)
            {
                locomotion.gameObject.SetActive(false);
            }

            var mainCam = xrRigGo.GetComponentInChildren<Camera>(true);
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.Skybox;
                mainCam.backgroundColor = new Color(0.02f, 0.04f, 0.12f);
                mainCam.allowMSAA = true;
                var uac = mainCam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                if (uac == null) uac = mainCam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                uac.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing;
            }

            // Ensure CharacterController has valid non-zero dimensions
            var rigCc = xrRigGo.GetComponent<CharacterController>();
            if (rigCc != null)
            {
                rigCc.height = 1.36144f;
                rigCc.radius = 0.15f;
                rigCc.center = new Vector3(0f, 0.76f, 0f);
                rigCc.enabled = true;
            }

            // Instantiate XR Device Simulator for desktop editor testing
            if (simPrefab != null)
            {
                var simInst = (GameObject)PrefabUtility.InstantiatePrefab(simPrefab);
                simInst.name = "XR Device Simulator";
                simInst.transform.position = Vector3.zero;
                simInst.transform.rotation = Quaternion.identity;
            }

            // 6. Setup EventSystem with XRUIInputModule
            var eventSystemGo = new GameObject("EventSystem");
            var eventSystem = eventSystemGo.AddComponent<EventSystem>();
            var xruiModule = eventSystemGo.AddComponent<XRUIInputModule>();
            xruiModule.enableXRInput = true;
            xruiModule.enableMouseInput = true;
            xruiModule.enableTouchInput = false;
            xruiModule.enableBuiltinActionsAsFallback = true;
            xruiModule.uiCamera = mainCam;

            // 7. Setup Floating Glass Menu Window Root
            // Positioned at eye level (1.36m height, 1.85m viewing distance)
            Vector3 menuPosition = new Vector3(0.0f, 1.36f, 1.85f);
            var menuRoot = new GameObject("FloatingMenu_Window");
            menuRoot.transform.position = menuPosition;
            menuRoot.transform.rotation = Quaternion.identity;

            // Subtle Floating Motion
            var floatMotion = menuRoot.AddComponent<VRMenuFloatMotion>();

            // Master Menu Controller & Loading Controller
            var menuController = menuRoot.AddComponent<VROpeningMenuController>();
            var loadingController = menuRoot.AddComponent<VRLoadingScreenController>();

            // Physical 3D Frosted Glass Backing Slab (matches 1.325m x 0.85m canvas)
            var glassSlabGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            glassSlabGo.name = "Glass_PhysicalBackplate";
            glassSlabGo.transform.SetParent(menuRoot.transform, false);
            glassSlabGo.transform.localPosition = new Vector3(0.0f, 0.0f, 0.012f);
            glassSlabGo.transform.localScale = new Vector3(1.36f, 0.88f, 0.015f);
            var slabCol = glassSlabGo.GetComponent<Collider>();
            if (slabCol != null) UnityEngine.Object.DestroyImmediate(slabCol);
            if (glass3DMat != null) glassSlabGo.GetComponent<MeshRenderer>().material = glass3DMat;

            // Thin Illuminated Cyan Border Frame around Slab
            var frameGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            frameGo.name = "Glass_IlluminatedBorderTrim";
            frameGo.transform.SetParent(menuRoot.transform, false);
            frameGo.transform.localPosition = new Vector3(0.0f, 0.0f, 0.004f);
            frameGo.transform.localScale = new Vector3(1.37f, 0.89f, 1.0f);
            var frameCol = frameGo.GetComponent<Collider>();
            if (frameCol != null) UnityEngine.Object.DestroyImmediate(frameCol);
            if (glass3DMat != null) frameGo.GetComponent<MeshRenderer>().material = glass3DMat;

            // 8. World Space Canvas
            // 1060 x 680 at 0.00125 scale -> 1.325m wide by 0.85m tall. Fits comfortable 40 deg FOV.
            var canvasGo = new GameObject("Menu_Canvas");
            canvasGo.transform.SetParent(menuRoot.transform, false);
            canvasGo.transform.localPosition = Vector3.zero;
            canvasGo.transform.localRotation = Quaternion.identity;
            canvasGo.transform.localScale = new Vector3(0.00125f, 0.00125f, 0.00125f);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = mainCam;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 25; // High dynamic resolution for razor-sharp text

            canvasGo.AddComponent<GraphicRaycaster>();
            canvasGo.AddComponent<TrackedDeviceGraphicRaycaster>();

            var canvasRect = canvasGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1060f, 680f);

            // Canvas Frosted Background Panel
            var panelBgGo = new GameObject("Panel_FrostedBackground");
            panelBgGo.transform.SetParent(canvasGo.transform, false);
            var panelBgRect = panelBgGo.AddComponent<RectTransform>();
            panelBgRect.anchorMin = Vector2.zero;
            panelBgRect.anchorMax = Vector2.one;
            panelBgRect.sizeDelta = Vector2.zero;
            var panelBgImg = panelBgGo.AddComponent<Image>();
            if (panel9Slice != null)
            {
                panelBgImg.sprite = panel9Slice;
                panelBgImg.type = Image.Type.Sliced;
            }
            panelBgImg.color = new Color(0.03f, 0.07f, 0.15f, 0.90f);

            // Header Container
            var headerGo = new GameObject("Container_Header");
            headerGo.transform.SetParent(canvasGo.transform, false);
            var headerRect = headerGo.AddComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0.05f, 0.74f);
            headerRect.anchorMax = new Vector2(0.95f, 0.97f);
            headerRect.sizeDelta = Vector2.zero;

            // Title: ElectroLab
            var titleGo = new GameObject("Text_Title");
            titleGo.transform.SetParent(headerGo.transform, false);
            var tr = titleGo.AddComponent<RectTransform>();
            tr.anchorMin = new Vector2(0.0f, 0.40f);
            tr.anchorMax = new Vector2(1.0f, 1.00f);
            tr.sizeDelta = Vector2.zero;
            var titleTmp = titleGo.AddComponent<TextMeshProUGUI>();
            if (tmpFont != null) titleTmp.font = tmpFont;
            titleTmp.text = "ElectroLab";
            titleTmp.fontSize = 54;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = Color.white;
            titleTmp.characterSpacing = 2.5f;

            // Subtitle: IMMERSIVE VIRTUAL ELECTRONICS LABORATORY
            var subGo = new GameObject("Text_Subtitle");
            subGo.transform.SetParent(headerGo.transform, false);
            var sr = subGo.AddComponent<RectTransform>();
            sr.anchorMin = new Vector2(0.0f, 0.08f);
            sr.anchorMax = new Vector2(1.0f, 0.38f);
            sr.sizeDelta = Vector2.zero;
            var subTmp = subGo.AddComponent<TextMeshProUGUI>();
            if (tmpFont != null) subTmp.font = tmpFont;
            subTmp.text = "IMMERSIVE VIRTUAL ELECTRONICS LABORATORY";
            subTmp.fontSize = 16;
            subTmp.fontStyle = FontStyles.Bold;
            subTmp.alignment = TextAlignmentOptions.Center;
            subTmp.color = new Color(0.0f, 0.92f, 1.0f, 1.0f);
            subTmp.characterSpacing = 3.0f;

            // Horizontal Luminous Divider
            var divGo = new GameObject("Divider_CyanGlow");
            divGo.transform.SetParent(headerGo.transform, false);
            var dr = divGo.AddComponent<RectTransform>();
            dr.anchorMin = new Vector2(0.15f, 0.01f);
            dr.anchorMax = new Vector2(0.85f, 0.035f);
            dr.sizeDelta = Vector2.zero;
            var divImg = divGo.AddComponent<Image>();
            divImg.color = new Color(0.0f, 0.92f, 1.0f, 0.65f);

            // =========================================================================
            // VIEW 1: MAIN MENU (Active by default)
            // =========================================================================
            var viewMainGo = new GameObject("View_MainMenu");
            viewMainGo.transform.SetParent(canvasGo.transform, false);
            var vmr = viewMainGo.AddComponent<RectTransform>();
            vmr.anchorMin = new Vector2(0.05f, 0.05f);
            vmr.anchorMax = new Vector2(0.95f, 0.72f);
            vmr.sizeDelta = Vector2.zero;
            var groupMain = viewMainGo.AddComponent<CanvasGroup>();
            viewMainGo.SetActive(true);

            // Four Symmetrical Menu Buttons (Centered Stack)
            float btnWidth = 480f;
            float btnHeight = 72f;
            float startY = 125f;
            float stepY = 82f;

            var btnStart = CreateGlassButton(viewMainGo.transform, "Btn_StartLab", "START LAB", "Enter Virtual Laboratory",
                new Vector2(0f, startY), new Vector2(btnWidth, btnHeight), btn9Slice, tmpFont, buttonPopClip,
                () => menuController.OnStartLabClicked(), isPrimary: true);

            var btnExp = CreateGlassButton(viewMainGo.transform, "Btn_Experiments", "EXPERIMENTS", "Direct Workstation Selection",
                new Vector2(0f, startY - stepY), new Vector2(btnWidth, btnHeight), btn9Slice, tmpFont, buttonPopClip,
                () => menuController.OnExperimentsClicked());

            var btnHow = CreateGlassButton(viewMainGo.transform, "Btn_HowToUse", "HOW TO USE", "Controls & Interaction Guide",
                new Vector2(0f, startY - stepY * 2), new Vector2(btnWidth, btnHeight), btn9Slice, tmpFont, buttonPopClip,
                () => menuController.OnHowToUseClicked());

            var btnExit = CreateGlassButton(viewMainGo.transform, "Btn_ExitApp", "EXIT APPLICATION", "Close ElectroLab",
                new Vector2(0f, startY - stepY * 3), new Vector2(btnWidth, btnHeight), btn9Slice, tmpFont, buttonPopClip,
                () => menuController.OnExitApplicationClicked());

            // =========================================================================
            // VIEW 2: EXPERIMENTS SUBMENU
            // =========================================================================
            var viewExpGo = new GameObject("View_Experiments");
            viewExpGo.transform.SetParent(canvasGo.transform, false);
            var ver = viewExpGo.AddComponent<RectTransform>();
            ver.anchorMin = new Vector2(0.05f, 0.05f);
            ver.anchorMax = new Vector2(0.95f, 0.72f);
            ver.sizeDelta = Vector2.zero;
            var groupExp = viewExpGo.AddComponent<CanvasGroup>();
            viewExpGo.SetActive(false);

            var expTitleGo = new GameObject("Text_ExpTitle");
            expTitleGo.transform.SetParent(viewExpGo.transform, false);
            var etr = expTitleGo.AddComponent<RectTransform>();
            etr.anchoredPosition = new Vector2(0f, 160f);
            etr.sizeDelta = new Vector2(800f, 36f);
            var etmp = expTitleGo.AddComponent<TextMeshProUGUI>();
            if (tmpFont != null) etmp.font = tmpFont;
            etmp.text = "SELECT LABORATORY EXPERIMENT";
            etmp.fontSize = 22;
            etmp.fontStyle = FontStyles.Bold;
            etmp.alignment = TextAlignmentOptions.Center;
            etmp.color = Color.white;

            var expSubGo = new GameObject("Text_ExpSubtitle");
            expSubGo.transform.SetParent(viewExpGo.transform, false);
            var esr = expSubGo.AddComponent<RectTransform>();
            esr.anchoredPosition = new Vector2(0f, 125f);
            esr.sizeDelta = new Vector2(800f, 28f);
            var estmp = expSubGo.AddComponent<TextMeshProUGUI>();
            if (tmpFont != null) estmp.font = tmpFont;
            estmp.text = "Choose an experiment to enter directly at its dedicated apparatus workstation.";
            estmp.fontSize = 14;
            estmp.alignment = TextAlignmentOptions.Center;
            estmp.color = new Color(0.70f, 0.88f, 0.98f);

            var btnDiode = CreateGlassButton(viewExpGo.transform, "Btn_SelectDiode", "1.  PN & ZENER DIODE CHARACTERISTICS",
                "DC Power Supply   Dual Multimeters   Interactive Patch Leads   Live I-V Graph",
                new Vector2(0f, 50f), new Vector2(740f, 74f), btn9Slice, tmpFont, buttonPopClip,
                () => menuController.OnSelectDiodeExperiment(), isPrimary: true);

            var btnRLC = CreateGlassButton(viewExpGo.transform, "Btn_SelectRLC", "2.  R-L-C SERIES RESONANCE",
                "AC Function Generator   Dual-Trace Oscilloscope   Resonance Frequency Plot",
                new Vector2(0f, -38f), new Vector2(740f, 74f), btn9Slice, tmpFont, buttonPopClip,
                () => menuController.OnSelectRLCExperiment(), isPrimary: true);

            var btnExpBack = CreateGlassButton(viewExpGo.transform, "Btn_ExpBack", "BACK TO MAIN MENU",
                "Return to Main Options",
                new Vector2(0f, -125f), new Vector2(360f, 56f), btn9Slice, tmpFont, buttonPopClip,
                () => menuController.OnBackToMainMenu());

            // =========================================================================
            // VIEW 3: HOW TO USE (CONTROLS GUIDE)
            // =========================================================================
            var viewHowGo = new GameObject("View_HowToUse");
            viewHowGo.transform.SetParent(canvasGo.transform, false);
            var vhr = viewHowGo.AddComponent<RectTransform>();
            vhr.anchorMin = new Vector2(0.05f, 0.05f);
            vhr.anchorMax = new Vector2(0.95f, 0.72f);
            vhr.sizeDelta = Vector2.zero;
            var groupHow = viewHowGo.AddComponent<CanvasGroup>();
            viewHowGo.SetActive(false);

            var howTitleGo = new GameObject("Text_HowTitle");
            howTitleGo.transform.SetParent(viewHowGo.transform, false);
            var htr = howTitleGo.AddComponent<RectTransform>();
            htr.anchoredPosition = new Vector2(0f, 175f);
            htr.sizeDelta = new Vector2(800f, 32f);
            var htmp = howTitleGo.AddComponent<TextMeshProUGUI>();
            if (tmpFont != null) htmp.font = tmpFont;
            htmp.text = "VR CONTROLS & LABORATORY OPERATION";
            htmp.fontSize = 22;
            htmp.fontStyle = FontStyles.Bold;
            htmp.alignment = TextAlignmentOptions.Center;
            htmp.color = Color.white;

            // Three Generously Padded Cards without decorative emoji characters
            float colWidth = 310f;
            float colHeight = 265f;
            float colY = 22f;

            CreateGuideCard(viewHowGo.transform, "Card_Locomotion", "LOCOMOTION & ROTATION",
                "- <b>Left Thumbstick</b>: Smooth walking throughout the laboratory.\n\n- <b>Right Thumbstick</b>: 45 degree snap turn for comfortable rotation.\n\n- Zero motion discomfort camera orientation.",
                new Vector2(-325f, colY), new Vector2(colWidth, colHeight), panel9Slice, tmpFont);

            CreateGuideCard(viewHowGo.transform, "Card_Raycast", "INTERACTION & TOUCH",
                "- <b>Controller Ray + Trigger</b>: Point ray at menu buttons or station switches to select.\n\n- <b>Direct Poke</b>: Push 3D buttons on power supply & generator.\n\n- <b>Desktop</b>: Left mouse click supported.",
                new Vector2(0f, colY), new Vector2(colWidth, colHeight), panel9Slice, tmpFont);

            CreateGuideCard(viewHowGo.transform, "Card_Apparatus", "LEADS & PRESETS",
                "- <b>Grip Button</b>: Pick up color-coded banana patch leads.\n\n- <b>Socket Snapping</b>: Brings lead near terminal to securely lock.\n\n- <b>Action Bars</b>: Use 'Quick Wire All' & Presets on station wallboards.",
                new Vector2(325f, colY), new Vector2(colWidth, colHeight), panel9Slice, tmpFont);

            // Back Button
            var btnHowBack = CreateGlassButton(viewHowGo.transform, "Btn_HowBack", "BACK TO MAIN MENU",
                "Return to Main Options",
                new Vector2(0f, -140f), new Vector2(360f, 56f), btn9Slice, tmpFont, buttonPopClip,
                () => menuController.OnBackToMainMenu());

            // =========================================================================
            // VIEW 4: DEDICATED VR LOADING SCREEN
            // =========================================================================
            var viewLoadGo = new GameObject("View_LoadingScreen");
            viewLoadGo.transform.SetParent(canvasGo.transform, false);
            var vlr = viewLoadGo.AddComponent<RectTransform>();
            vlr.anchorMin = new Vector2(0.05f, 0.05f);
            vlr.anchorMax = new Vector2(0.95f, 0.72f);
            vlr.sizeDelta = Vector2.zero;
            viewLoadGo.SetActive(false);

            // Title
            var prepGo = new GameObject("Text_PreparingTitle");
            prepGo.transform.SetParent(viewLoadGo.transform, false);
            var pr = prepGo.AddComponent<RectTransform>();
            pr.anchoredPosition = new Vector2(0f, 130f);
            pr.sizeDelta = new Vector2(750f, 40f);
            var prepTmp = prepGo.AddComponent<TextMeshProUGUI>();
            if (tmpFont != null) prepTmp.font = tmpFont;
            prepTmp.text = "PREPARING LABORATORY...";
            prepTmp.fontSize = 26;
            prepTmp.fontStyle = FontStyles.Bold;
            prepTmp.alignment = TextAlignmentOptions.Center;
            prepTmp.color = Color.white;

            // Destination Badge
            var badgeGo = new GameObject("Text_DestinationBadge");
            badgeGo.transform.SetParent(viewLoadGo.transform, false);
            var br = badgeGo.AddComponent<RectTransform>();
            br.anchoredPosition = new Vector2(0f, 92f);
            br.sizeDelta = new Vector2(750f, 30f);
            var badgeTmp = badgeGo.AddComponent<TextMeshProUGUI>();
            if (tmpFont != null) badgeTmp.font = tmpFont;
            badgeTmp.text = "DESTINATION: <color=#00E5FF>MAIN LABORATORY ENTRANCE</color>";
            badgeTmp.fontSize = 16;
            badgeTmp.fontStyle = FontStyles.Bold;
            badgeTmp.alignment = TextAlignmentOptions.Center;
            badgeTmp.color = new Color(0.75f, 0.90f, 1.0f);

            // Animated Spinner Ring
            var spinnerGo = new GameObject("Loading_Spinner");
            spinnerGo.transform.SetParent(viewLoadGo.transform, false);
            var spinnerRect = spinnerGo.AddComponent<RectTransform>();
            spinnerRect.anchoredPosition = new Vector2(0f, 15f);
            spinnerRect.sizeDelta = new Vector2(58f, 58f);
            var spinnerImg = spinnerGo.AddComponent<Image>();
            spinnerImg.color = new Color(0.0f, 0.92f, 1.0f, 0.85f);

            // Percent Text Inside Spinner
            var pctGo = new GameObject("Text_Percent");
            pctGo.transform.SetParent(spinnerGo.transform, false);
            var pctr = pctGo.AddComponent<RectTransform>();
            pctr.anchorMin = Vector2.zero;
            pctr.anchorMax = Vector2.one;
            pctr.sizeDelta = Vector2.zero;
            var pctTmp = pctGo.AddComponent<TextMeshProUGUI>();
            if (tmpFont != null) pctTmp.font = tmpFont;
            pctTmp.text = "0%";
            pctTmp.fontSize = 16;
            pctTmp.fontStyle = FontStyles.Bold;
            pctTmp.alignment = TextAlignmentOptions.Center;
            pctTmp.color = Color.white;

            // Progress Bar Track
            var barTrackGo = new GameObject("ProgressBar_Track");
            barTrackGo.transform.SetParent(viewLoadGo.transform, false);
            var btr = barTrackGo.AddComponent<RectTransform>();
            btr.anchoredPosition = new Vector2(0f, -45f);
            btr.sizeDelta = new Vector2(540f, 12f);
            var trackImg = barTrackGo.AddComponent<Image>();
            trackImg.color = new Color(0.05f, 0.12f, 0.22f, 0.95f);

            // Progress Bar Fill
            var barFillGo = new GameObject("ProgressBar_Fill");
            barFillGo.transform.SetParent(barTrackGo.transform, false);
            var bfr = barFillGo.AddComponent<RectTransform>();
            bfr.anchorMin = Vector2.zero;
            bfr.anchorMax = Vector2.one;
            bfr.sizeDelta = Vector2.zero;
            var fillImg = barFillGo.AddComponent<Image>();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0.0f;
            fillImg.color = new Color(0.00f, 0.95f, 1.00f, 1.00f);

            // Status Milestone Text
            var statMsgGo = new GameObject("Text_StatusMilestone");
            statMsgGo.transform.SetParent(viewLoadGo.transform, false);
            var smr = statMsgGo.AddComponent<RectTransform>();
            smr.anchoredPosition = new Vector2(0f, -80f);
            smr.sizeDelta = new Vector2(750f, 28f);
            var statMsgTmp = statMsgGo.AddComponent<TextMeshProUGUI>();
            if (tmpFont != null) statMsgTmp.font = tmpFont;
            statMsgTmp.text = "Initializing simulation subsystems...";
            statMsgTmp.fontSize = 15;
            statMsgTmp.alignment = TextAlignmentOptions.Center;
            statMsgTmp.color = new Color(0.75f, 0.88f, 0.98f);

            // Bind loading controller
            loadingController.BindComponents(
                viewLoadGo,
                fillImg,
                spinnerRect,
                titleTmp,
                prepTmp,
                statMsgTmp,
                pctTmp,
                badgeTmp
            );

            // Bind menu controller views and wire buttons
            menuController.BindViews(
                viewMainGo,
                viewExpGo,
                viewHowGo,
                groupMain,
                groupExp,
                groupHow,
                loadingController
            );
            menuController.AutoWireButtons();

            // 9. Save Scene
            string scenePath = "Assets/Scenes/ElectroLab_Menu.unity";
            EditorSceneManager.SaveScene(scene, scenePath);

            // 10. Configure Build Settings (Scene 0 = ElectroLab_Menu, Scene 1 = ElectroLab_Main)
            var newBuildScenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/ElectroLab_Menu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/ElectroLab_Main.unity", true)
            };
            EditorBuildSettings.scenes = newBuildScenes;

            return "Successfully rebuilt ElectroLab_Menu.unity with crisp text and ergonomic VR dimensions!";
        }

        private static VRGlassButton CreateGlassButton(
            Transform parent,
            string goName,
            string primaryText,
            string subtitleText,
            Vector2 anchoredPos,
            Vector2 size,
            Sprite btnSprite,
            TMP_FontAsset font,
            AudioClip clickClip,
            Action clickAction,
            bool isPrimary = false)
        {
            var btnGo = new GameObject(goName);
            btnGo.transform.SetParent(parent, false);

            var rect = btnGo.AddComponent<RectTransform>();
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var bgImg = btnGo.AddComponent<Image>();
            if (btnSprite != null)
            {
                bgImg.sprite = btnSprite;
                bgImg.type = Image.Type.Sliced;
            }
            bgImg.color = isPrimary ? new Color(0.06f, 0.16f, 0.28f, 0.90f) : new Color(0.04f, 0.08f, 0.16f, 0.85f);

            // Thin Outline
            var outlineGo = new GameObject("Outline");
            outlineGo.transform.SetParent(btnGo.transform, false);
            var oRect = outlineGo.AddComponent<RectTransform>();
            oRect.anchorMin = Vector2.zero;
            oRect.anchorMax = Vector2.one;
            oRect.sizeDelta = Vector2.zero;
            var outImg = outlineGo.AddComponent<Image>();
            if (btnSprite != null)
            {
                outImg.sprite = btnSprite;
                outImg.type = Image.Type.Sliced;
            }
            outImg.color = isPrimary ? new Color(0.00f, 0.92f, 1.0f, 0.85f) : new Color(0.00f, 0.75f, 0.90f, 0.45f);

            // Label Container
            var textGo = new GameObject("Text_Label");
            textGo.transform.SetParent(btnGo.transform, false);
            var tr = textGo.AddComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.sizeDelta = Vector2.zero;
            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;

            if (string.IsNullOrEmpty(subtitleText))
            {
                tmp.text = primaryText;
                tmp.fontSize = 22;
            }
            else
            {
                tmp.text = string.Format("<b>{0}</b>\n<size=12><color=#A0E8FF>{1}</color></size>", primaryText, subtitleText);
                tmp.fontSize = 20;
            }

            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = isPrimary ? Color.white : new Color(0.90f, 0.96f, 1.0f);

            var glassBtn = btnGo.AddComponent<VRGlassButton>();
            glassBtn.Configure(tmp.text, null, clickClip, clickAction);

            return glassBtn;
        }

        private static void CreateGuideCard(
            Transform parent,
            string goName,
            string cardTitle,
            string bodyText,
            Vector2 anchoredPos,
            Vector2 size,
            Sprite cardSprite,
            TMP_FontAsset font)
        {
            var cardGo = new GameObject(goName);
            cardGo.transform.SetParent(parent, false);

            var rect = cardGo.AddComponent<RectTransform>();
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var bg = cardGo.AddComponent<Image>();
            if (cardSprite != null)
            {
                bg.sprite = cardSprite;
                bg.type = Image.Type.Sliced;
            }
            bg.color = new Color(0.04f, 0.08f, 0.16f, 0.90f);

            // Title
            var titleGo = new GameObject("Text_CardTitle");
            titleGo.transform.SetParent(cardGo.transform, false);
            var tr = titleGo.AddComponent<RectTransform>();
            tr.anchorMin = new Vector2(0.04f, 0.81f);
            tr.anchorMax = new Vector2(0.96f, 0.96f);
            tr.sizeDelta = Vector2.zero;
            var tmpTitle = titleGo.AddComponent<TextMeshProUGUI>();
            if (font != null) tmpTitle.font = font;
            tmpTitle.text = cardTitle;
            tmpTitle.fontSize = 14;
            tmpTitle.fontStyle = FontStyles.Bold;
            tmpTitle.alignment = TextAlignmentOptions.Center;
            tmpTitle.color = new Color(0.0f, 0.92f, 1.0f);

            // Divider
            var divGo = new GameObject("Divider");
            divGo.transform.SetParent(cardGo.transform, false);
            var dr = divGo.AddComponent<RectTransform>();
            dr.anchorMin = new Vector2(0.08f, 0.78f);
            dr.anchorMax = new Vector2(0.92f, 0.795f);
            dr.sizeDelta = Vector2.zero;
            var divImg = divGo.AddComponent<Image>();
            divImg.color = new Color(0.0f, 0.80f, 1.0f, 0.40f);

            // Body
            var bodyGo = new GameObject("Text_CardBody");
            bodyGo.transform.SetParent(cardGo.transform, false);
            var br = bodyGo.AddComponent<RectTransform>();
            br.anchorMin = new Vector2(0.05f, 0.04f);
            br.anchorMax = new Vector2(0.95f, 0.76f);
            br.sizeDelta = Vector2.zero;
            var tmpBody = bodyGo.AddComponent<TextMeshProUGUI>();
            if (font != null) tmpBody.font = font;
            tmpBody.text = bodyText;
            tmpBody.fontSize = 11.5f;
            tmpBody.lineSpacing = 5f;
            tmpBody.textWrappingMode = TextWrappingModes.Normal;
            tmpBody.alignment = TextAlignmentOptions.TopLeft;
            tmpBody.color = new Color(0.85f, 0.92f, 0.98f);
        }
    }
}
