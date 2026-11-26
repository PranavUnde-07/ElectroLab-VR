using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor;
using ElectroLab.Quiz;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace ElectroLab.Editor
{
    public static class MCQAssessmentBuilder
    {
        [MenuItem("ElectroLab/Build MCQ Assessment Panels")]
        public static void BuildAllPanels()
        {
            var mainCamGo = GameObject.Find("Main Camera");
            Camera eventCam = mainCamGo != null ? mainCamGo.GetComponent<Camera>() : Camera.main;

            // Load Materials
            Material matFrame = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ElectroLab/MAT_LabAccent.mat");
            Material matCyan = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ElectroLab/MAT_LabCyanAccent.mat");

            // Load Font
            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

            // Remove any leftover duplicate small boards
            RemoveIfFound("LabProtocolsBoard_Left");
            RemoveIfFound("SafetyBoard_Right");

            // 1. Build Diode Station MCQ Panel on Wall_Left
            // Seated Diode chair: (-3.50, 1.25, 1.70). Wall bay center: Z = 2.50.
            // Wall_Left surface: X = -6.96. Height center: Y = 1.95.
            // Facing into room (+X): Euler(0, 270, 0)
            Transform diodeStation = GameObject.Find("DiodeStation")?.transform;
            BuildPanel(
                "MCQAssessment_DiodeStation",
                diodeStation,
                new Vector3(-6.96f, 1.95f, 2.50f),
                Quaternion.Euler(0f, 270f, 0f),
                "PN & ZENER DIODE KNOWLEDGE ASSESSMENT",
                "Solid-State Semiconductor Laboratory Verification",
                "Welcome to the ElectroLab Diode Assessment module. This assessment evaluates your theoretical understanding and empirical analysis of PN junction and Zener diode physics, forward and reverse bias conduction, breakdown characteristics, voltage regulation, and laboratory circuit analysis.",
                "• Depletion region dynamics & barrier potential in forward / reverse bias\n" +
                "• Turn-on knee threshold voltage for silicon PN junctions (~0.7 V)\n" +
                "• Critical role of current-limiting series resistors in semiconductor safety\n" +
                "• Zener reverse breakdown phenomena and stable DC voltage regulation (Vz)\n" +
                "• Voltmeter and ammeter placement, meter polarity, and impedance loops",
                GetDiodeQuestions(),
                eventCam,
                matFrame,
                matCyan,
                fontAsset
            );

            // 2. Build RLC Station MCQ Panel on Wall_Right
            // Seated RLC chair: (3.50, 1.25, 1.70). Wall bay center: Z = 2.50.
            // Wall_Right surface: X = 6.96. Height center: Y = 1.95.
            // Facing into room (-X): Euler(0, 90, 0)
            Transform rlcStation = GameObject.Find("RLCStation")?.transform;
            BuildPanel(
                "MCQAssessment_RLCStation",
                rlcStation,
                new Vector3(6.96f, 1.95f, 2.50f),
                Quaternion.Euler(0f, 90f, 0f),
                "R-L-C SERIES RESONANCE KNOWLEDGE ASSESSMENT",
                "AC Circuit Dynamics & Resonant Telemetry Verification",
                "Welcome to the ElectroLab RLC Resonance Assessment module. This assessment evaluates your comprehension of alternating current resonance, frequency-dependent inductive and capacitive reactances, loop impedance minimization, and frequency-response curve analysis in series R-L-C circuits.",
                "• Series R-L-C circuit topology and common instantaneous loop current (I)\n" +
                "• Frequency dependence of inductive (XL = 2*pi*f*L) and capacitive (XC = 1/(2*pi*f*C)) reactance\n" +
                "• Series resonance criteria (XL = XC, net reactance = 0, and circuit impedance Z = R)\n" +
                "• Mathematical formulation of resonance frequency: fr = 1 / (2*pi*sqrt(L*C))\n" +
                "• Circuit damping, Quality Factor (Q), and series resistance effect on peak current and bandwidth",
                GetRLCQuestions(),
                eventCam,
                matFrame,
                matCyan,
                fontAsset
            );

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene()
            );

            Debug.Log("[MCQAssessmentBuilder] Built and centered enlarged MCQ Assessment Panels for both workstations with high-readability typography.");
        }

        private static void RemoveIfFound(string name)
        {
            var go = GameObject.Find(name);
            if (go != null)
            {
                Undo.DestroyObjectImmediate(go);
            }
        }

        private static GameObject BuildPanel(
            string objectName,
            Transform parent,
            Vector3 position,
            Quaternion rotation,
            string title,
            string subtitle,
            string overview,
            string topics,
            List<MCQQuestion> questions,
            Camera eventCam,
            Material matFrame,
            Material matCyan,
            TMP_FontAsset fontAsset)
        {
            RemoveIfFound(objectName);

            GameObject root = new GameObject(objectName);
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = rotation;

            // Physical Dimensions: Substantially enlarged to 3.30m (W) x 2.00m (H) x 0.04m (D)
            float panelWidth = 3.30f;
            float panelHeight = 2.00f;

            // 1. Physical Bezel Frame (flush against wall, local Z = +0.02)
            GameObject frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frame.name = "BezelFrame";
            frame.transform.SetParent(root.transform, false);
            frame.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            frame.transform.localScale = new Vector3(panelWidth, panelHeight, 0.04f);
            if (matFrame != null) frame.GetComponent<MeshRenderer>().sharedMaterial = matFrame;
            UnityEngine.Object.DestroyImmediate(frame.GetComponent<Collider>());

            // 2. Cyan Top & Bottom Accent Trims
            GameObject trimTop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trimTop.name = "Trim_Top";
            trimTop.transform.SetParent(root.transform, false);
            trimTop.transform.localPosition = new Vector3(0f, (panelHeight * 0.5f) - 0.012f, -0.005f);
            trimTop.transform.localScale = new Vector3(panelWidth + 0.02f, 0.024f, 0.015f);
            if (matCyan != null) trimTop.GetComponent<MeshRenderer>().sharedMaterial = matCyan;
            UnityEngine.Object.DestroyImmediate(trimTop.GetComponent<Collider>());

            GameObject trimBottom = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trimBottom.name = "Trim_Bottom";
            trimBottom.transform.SetParent(root.transform, false);
            trimBottom.transform.localPosition = new Vector3(0f, -(panelHeight * 0.5f) + 0.012f, -0.005f);
            trimBottom.transform.localScale = new Vector3(panelWidth + 0.02f, 0.024f, 0.015f);
            if (matCyan != null) trimBottom.GetComponent<MeshRenderer>().sharedMaterial = matCyan;
            UnityEngine.Object.DestroyImmediate(trimBottom.GetComponent<Collider>());

            // 3. World-Space Canvas (Placed 1.5 cm in front of frame towards room: local Z = -0.015f)
            GameObject canvasGo = new GameObject("AssessmentCanvas");
            canvasGo.transform.SetParent(root.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 0f, -0.015f);
            canvasGo.transform.localRotation = Quaternion.identity;

            float canvasWidth = 2062f;
            float canvasHeight = 1250f;
            float scaleFactor = panelWidth / canvasWidth; // ~0.0016
            canvasGo.transform.localScale = new Vector3(scaleFactor, scaleFactor, scaleFactor);

            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = eventCam;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 10f;

            canvasGo.AddComponent<GraphicRaycaster>();
            canvasGo.AddComponent<TrackedDeviceGraphicRaycaster>();

            RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(canvasWidth, canvasHeight);

            // Canvas Deep Navy Background
            GameObject bgGo = CreateUIObject("CanvasBackground", canvasGo.transform);
            SetRect(bgGo, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.04f, 0.07f, 0.12f, 0.98f);

            // Controller Component
            MCQAssessmentController controller = root.AddComponent<MCQAssessmentController>();

            // ==================== HEADER CONTAINER (Top 120px) ====================
            GameObject headerGo = CreateUIObject("HeaderPanel", canvasGo.transform);
            SetRect(headerGo, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(0f, 120f));
            Image headerBg = headerGo.AddComponent<Image>();
            headerBg.color = new Color(0.06f, 0.12f, 0.20f, 1.0f);

            // Header Cyan Accent Line
            GameObject hLine = CreateUIObject("HeaderCyanLine", headerGo.transform);
            SetRect(hLine, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(0f, 4f));
            Image hLineImg = hLine.AddComponent<Image>();
            hLineImg.color = new Color(0.0f, 0.90f, 1.0f, 1.0f);

            // Title Text: Large, prominent station title (46pt bold cyan)
            GameObject titleGo = CreateUIObject("Text_Title", headerGo.transform);
            SetRect(titleGo, new Vector2(0f, 0.46f), new Vector2(0.72f, 0.98f), new Vector2(0f, 0.5f), new Vector2(40f, 0f), Vector2.zero);
            TextMeshProUGUI textTitle = titleGo.AddComponent<TextMeshProUGUI>();
            textTitle.font = fontAsset;
            textTitle.text = title;
            textTitle.fontSize = 46f;
            textTitle.fontStyle = FontStyles.Bold;
            textTitle.color = new Color(0.0f, 0.95f, 1.0f, 1.0f);
            textTitle.alignment = TextAlignmentOptions.MidlineLeft;

            // Subtitle Text: 26pt clear cyan/blue
            GameObject subGo = CreateUIObject("Text_Subtitle", headerGo.transform);
            SetRect(subGo, new Vector2(0f, 0.06f), new Vector2(0.72f, 0.46f), new Vector2(0f, 0.5f), new Vector2(40f, 0f), Vector2.zero);
            TextMeshProUGUI textSub = subGo.AddComponent<TextMeshProUGUI>();
            textSub.font = fontAsset;
            textSub.text = subtitle;
            textSub.fontSize = 26f;
            textSub.color = new Color(0.70f, 0.86f, 0.98f, 1.0f);
            textSub.alignment = TextAlignmentOptions.MidlineLeft;

            // Progress Badge Container: Enlarged badge (320 x 62 px)
            GameObject progBadge = CreateUIObject("ProgressBadge", headerGo.transform);
            SetRect(progBadge, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(320f, 62f));
            Image badgeImg = progBadge.AddComponent<Image>();
            badgeImg.color = new Color(0.0f, 0.80f, 0.95f, 1.0f);

            GameObject progTextGo = CreateUIObject("Text_Progress", progBadge.transform);
            SetRect(progTextGo, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI textProg = progTextGo.AddComponent<TextMeshProUGUI>();
            textProg.font = fontAsset;
            textProg.text = "QUESTION 1 OF 5";
            textProg.fontSize = 28f;
            textProg.fontStyle = FontStyles.Bold;
            textProg.color = new Color(0.02f, 0.07f, 0.14f, 1.0f);
            textProg.alignment = TextAlignmentOptions.Center;

            // Content Area (y: 15px to 1115px, width: 2002px, height: 1100px)
            GameObject contentArea = CreateUIObject("ContentArea", canvasGo.transform);
            SetRect(contentArea, Vector2.zero, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(-60f, -150f));

            // ==================== PANEL 1: INTRO ====================
            GameObject panelIntro = CreateUIObject("Panel_Intro", contentArea.transform);
            SetRect(panelIntro, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            GameObject introCard = CreateUIObject("IntroCard", panelIntro.transform);
            SetRect(introCard, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero);
            Image introCardImg = introCard.AddComponent<Image>();
            introCardImg.color = new Color(0.06f, 0.11f, 0.19f, 0.96f);

            // Intro Title: 50pt bold white
            GameObject introTitleGo = CreateUIObject("IntroTitle", introCard.transform);
            SetRect(introTitleGo, new Vector2(0.04f, 0.86f), new Vector2(0.96f, 0.97f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI introTitleText = introTitleGo.AddComponent<TextMeshProUGUI>();
            introTitleText.font = fontAsset;
            introTitleText.text = title;
            introTitleText.fontSize = 50f;
            introTitleText.fontStyle = FontStyles.Bold;
            introTitleText.color = Color.white;
            introTitleText.alignment = TextAlignmentOptions.Center;

            // Intro Subtitle: 28pt cyan
            GameObject introSubGo = CreateUIObject("IntroSub", introCard.transform);
            SetRect(introSubGo, new Vector2(0.04f, 0.79f), new Vector2(0.96f, 0.86f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI introSubText = introSubGo.AddComponent<TextMeshProUGUI>();
            introSubText.font = fontAsset;
            introSubText.text = subtitle;
            introSubText.fontSize = 28f;
            introSubText.color = new Color(0.0f, 0.90f, 1.0f, 1.0f);
            introSubText.alignment = TextAlignmentOptions.Center;

            // Experiment Overview Section: 30pt high readability
            GameObject introOverGo = CreateUIObject("IntroOverview", introCard.transform);
            SetRect(introOverGo, new Vector2(0.05f, 0.60f), new Vector2(0.95f, 0.78f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI introOverText = introOverGo.AddComponent<TextMeshProUGUI>();
            introOverText.font = fontAsset;
            introOverText.text = overview;
            introOverText.fontSize = 30f;
            introOverText.color = new Color(0.85f, 0.92f, 0.98f, 1.0f);
            introOverText.alignment = TextAlignmentOptions.TopLeft;
            introOverText.textWrappingMode = TextWrappingModes.Normal;

            // Topics Covered Inset Box: Spacious box (height ~360px)
            GameObject topicsBox = CreateUIObject("TopicsBox", introCard.transform);
            SetRect(topicsBox, new Vector2(0.05f, 0.22f), new Vector2(0.95f, 0.58f), Vector2.zero, Vector2.zero);
            Image topicsBoxImg = topicsBox.AddComponent<Image>();
            topicsBoxImg.color = new Color(0.04f, 0.08f, 0.15f, 0.95f);

            GameObject topicsAccent = CreateUIObject("AccentBar", topicsBox.transform);
            SetRect(topicsAccent, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(8f, 0f));
            Image topicsAccentImg = topicsAccent.AddComponent<Image>();
            topicsAccentImg.color = new Color(0.0f, 0.88f, 1.0f, 1.0f);

            GameObject topicsHeaderGo = CreateUIObject("TopicsHeader", topicsBox.transform);
            SetRect(topicsHeaderGo, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(30f, -12f), new Vector2(-40f, 40f));
            TextMeshProUGUI topicsHeaderText = topicsHeaderGo.AddComponent<TextMeshProUGUI>();
            topicsHeaderText.font = fontAsset;
            topicsHeaderText.text = "CURRICULUM TOPICS EVALUATED:";
            topicsHeaderText.fontSize = 28f;
            topicsHeaderText.fontStyle = FontStyles.Bold;
            topicsHeaderText.color = new Color(0.0f, 0.90f, 1.0f, 1.0f);
            topicsHeaderText.alignment = TextAlignmentOptions.MidlineLeft;

            GameObject introTopicsGo = CreateUIObject("IntroTopics", topicsBox.transform);
            SetRect(introTopicsGo, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(30f, 12f), new Vector2(-35f, -54f));
            TextMeshProUGUI introTopicsText = introTopicsGo.AddComponent<TextMeshProUGUI>();
            introTopicsText.font = fontAsset;
            introTopicsText.text = topics;
            introTopicsText.fontSize = 28f;
            introTopicsText.color = new Color(0.90f, 0.95f, 1.0f, 1.0f);
            introTopicsText.alignment = TextAlignmentOptions.TopLeft;
            introTopicsText.textWrappingMode = TextWrappingModes.Normal;

            // Format & Target Pill: 30pt
            GameObject metaGo = CreateUIObject("IntroMeta", introCard.transform);
            SetRect(metaGo, new Vector2(0.05f, 0.13f), new Vector2(0.95f, 0.20f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI introMetaText = metaGo.AddComponent<TextMeshProUGUI>();
            introMetaText.font = fontAsset;
            introMetaText.text = "<b>Assessment Format:</b>  5 Technical Questions   •   4 Options (A, B, C, D)   •   <b>80% Mastery Benchmark</b>";
            introMetaText.fontSize = 30f;
            introMetaText.color = new Color(0.75f, 0.88f, 0.98f, 1.0f);
            introMetaText.alignment = TextAlignmentOptions.Center;

            // Start Assessment Button: 560 x 88 px, 34pt bold text
            GameObject btnStartGo = CreateUIObject("Button_StartQuiz", introCard.transform);
            SetRect(btnStartGo, new Vector2(0.5f, 0.06f), new Vector2(0.5f, 0.06f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 88f));
            Image btnStartImg = btnStartGo.AddComponent<Image>();
            btnStartImg.color = new Color(0.0f, 0.82f, 0.96f, 1.0f);
            Button btnStart = btnStartGo.AddComponent<Button>();
            SetButtonColors(btnStart, new Color(0.0f, 0.82f, 0.96f, 1.0f), new Color(0.2f, 0.95f, 1.0f, 1.0f), new Color(0.0f, 0.65f, 0.82f, 1.0f));

            GameObject startLabelGo = CreateUIObject("Label", btnStartGo.transform);
            SetRect(startLabelGo, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            TextMeshProUGUI startLabel = startLabelGo.AddComponent<TextMeshProUGUI>();
            startLabel.font = fontAsset;
            startLabel.text = "START ASSESSMENT";
            startLabel.fontSize = 34f;
            startLabel.fontStyle = FontStyles.Bold;
            startLabel.color = new Color(0.02f, 0.06f, 0.12f, 1.0f);
            startLabel.alignment = TextAlignmentOptions.Center;

            // ==================== PANEL 2: QUESTION ====================
            GameObject panelQuestion = CreateUIObject("Panel_Question", contentArea.transform);
            SetRect(panelQuestion, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Question Card Box: Height increased to 240px to comfortably hold 60pt font (2.07x increase)
            GameObject qCardGo = CreateUIObject("QuestionCard", panelQuestion.transform);
            SetRect(qCardGo, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(0f, 240f));
            Image qCardImg = qCardGo.AddComponent<Image>();
            qCardImg.color = new Color(0.06f, 0.11f, 0.19f, 0.96f);

            GameObject qCyanStrip = CreateUIObject("CyanStrip", qCardGo.transform);
            SetRect(qCyanStrip, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(8f, 0f));
            Image qCyanStripImg = qCyanStrip.AddComponent<Image>();
            qCyanStripImg.color = new Color(0.0f, 0.88f, 1.0f, 1.0f);

            GameObject qTextGo = CreateUIObject("Text_Question", qCardGo.transform);
            SetRect(qTextGo, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(30f, 15f), new Vector2(-30f, -15f));
            TextMeshProUGUI textQuestion = qTextGo.AddComponent<TextMeshProUGUI>();
            textQuestion.font = fontAsset;
            textQuestion.text = "Sample Question Text";
            textQuestion.fontSize = 60f;
            textQuestion.fontStyle = FontStyles.Bold;
            textQuestion.color = Color.white;
            textQuestion.alignment = TextAlignmentOptions.MidlineLeft;
            textQuestion.textWrappingMode = TextWrappingModes.Normal;

            // 4 Options Container: Positioned at y = -255px (height 474px: 4 x 108px + 3 x 14px)
            GameObject optContainer = CreateUIObject("OptionsContainer", panelQuestion.transform);
            SetRect(optContainer, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -255f), new Vector2(0f, 474f));

            Button[] optionButtons = new Button[4];
            TextMeshProUGUI[] optionTexts = new TextMeshProUGUI[4];
            Image[] optionBackgrounds = new Image[4];

            string[] optBadges = new string[] { "A", "B", "C", "D" };
            float optHeight = 108f;
            float optSpacing = 14f;

            for (int i = 0; i < 4; i++)
            {
                float yOffset = -(i * (optHeight + optSpacing));
                GameObject optBtnGo = CreateUIObject("Button_Option_" + optBadges[i], optContainer.transform);
                SetRect(optBtnGo, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, yOffset), new Vector2(0f, optHeight));

                Image optBg = optBtnGo.AddComponent<Image>();
                optBg.color = new Color(0.08f, 0.18f, 0.32f, 0.95f);
                optionBackgrounds[i] = optBg;

                Button optBtn = optBtnGo.AddComponent<Button>();
                SetButtonColors(optBtn, new Color(0.08f, 0.18f, 0.32f, 0.95f), new Color(0.14f, 0.32f, 0.52f, 1.0f), new Color(0.0f, 0.50f, 0.75f, 1.0f));
                optionButtons[i] = optBtn;

                // Letter Badge Box: Enlarged to 68 x 68 px with 42pt letter
                GameObject badgeGo = CreateUIObject("Badge_" + optBadges[i], optBtnGo.transform);
                SetRect(badgeGo, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(68f, 68f));
                Image badgeBImg = badgeGo.AddComponent<Image>();
                badgeBImg.color = new Color(0.0f, 0.78f, 0.92f, 0.95f);

                GameObject badgeTextGo = CreateUIObject("Text", badgeGo.transform);
                SetRect(badgeTextGo, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                TextMeshProUGUI bText = badgeTextGo.AddComponent<TextMeshProUGUI>();
                bText.font = fontAsset;
                bText.text = optBadges[i];
                bText.fontSize = 42f;
                bText.fontStyle = FontStyles.Bold;
                bText.color = new Color(0.02f, 0.07f, 0.14f, 1.0f);
                bText.alignment = TextAlignmentOptions.Center;

                // Option Text: Increased font size to 38pt with ample horizontal space
                GameObject optTextGo = CreateUIObject("Text_Option", optBtnGo.transform);
                SetRect(optTextGo, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(104f, 6f), new Vector2(-24f, -6f));
                TextMeshProUGUI optText = optTextGo.AddComponent<TextMeshProUGUI>();
                optText.font = fontAsset;
                optText.text = "Option " + optBadges[i];
                optText.fontSize = 38f;
                optText.color = Color.white;
                optText.alignment = TextAlignmentOptions.MidlineLeft;
                optText.textWrappingMode = TextWrappingModes.Normal;
                optionTexts[i] = optText;
            }

            // Feedback Card: Anchored at bottom (height 265px)
            GameObject fbCardGo = CreateUIObject("FeedbackCard", panelQuestion.transform);
            SetRect(fbCardGo, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 15f), new Vector2(0f, 265f));
            Image fbCardImg = fbCardGo.AddComponent<Image>();
            fbCardImg.color = new Color(0.05f, 0.10f, 0.17f, 0.98f);

            GameObject fbAccent = CreateUIObject("LeftAccent", fbCardGo.transform);
            SetRect(fbAccent, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(8f, 0f));
            Image fbAccentImg = fbAccent.AddComponent<Image>();
            fbAccentImg.color = new Color(0.0f, 0.88f, 1.0f, 1.0f);

            // Feedback Banner Text: 38pt bold status text
            GameObject fbBannerGo = CreateUIObject("Text_Banner", fbCardGo.transform);
            SetRect(fbBannerGo, new Vector2(0f, 0.70f), new Vector2(0.75f, 0.96f), new Vector2(35f, 0f), new Vector2(-20f, 0f));
            TextMeshProUGUI fbBannerText = fbBannerGo.AddComponent<TextMeshProUGUI>();
            fbBannerText.font = fontAsset;
            fbBannerText.text = "[CORRECT]  Well Done!";
            fbBannerText.fontSize = 38f;
            fbBannerText.fontStyle = FontStyles.Bold;
            fbBannerText.color = new Color(0.15f, 0.90f, 0.38f, 1.0f);
            fbBannerText.alignment = TextAlignmentOptions.MidlineLeft;

            // Explanation Text: 30pt readable scientific explanation
            GameObject fbExplGo = CreateUIObject("Text_Explanation", fbCardGo.transform);
            SetRect(fbExplGo, new Vector2(0f, 0.08f), new Vector2(0.75f, 0.70f), new Vector2(35f, 0f), new Vector2(-20f, 0f));
            TextMeshProUGUI fbExplText = fbExplGo.AddComponent<TextMeshProUGUI>();
            fbExplText.font = fontAsset;
            fbExplText.text = "Explanation text goes here.";
            fbExplText.fontSize = 30f;
            fbExplText.color = new Color(0.88f, 0.94f, 1.0f, 1.0f);
            fbExplText.alignment = TextAlignmentOptions.TopLeft;
            fbExplText.textWrappingMode = TextWrappingModes.Normal;

            // Next Question Button: 360 x 82 px with 28pt bold label
            GameObject btnNextGo = CreateUIObject("Button_NextQuestion", fbCardGo.transform);
            SetRect(btnNextGo, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-35f, 0f), new Vector2(360f, 82f));
            Image btnNextImg = btnNextGo.AddComponent<Image>();
            btnNextImg.color = new Color(0.0f, 0.82f, 0.96f, 1.0f);
            Button btnNext = btnNextGo.AddComponent<Button>();
            SetButtonColors(btnNext, new Color(0.0f, 0.82f, 0.96f, 1.0f), new Color(0.2f, 0.95f, 1.0f, 1.0f), new Color(0.0f, 0.65f, 0.82f, 1.0f));

            GameObject nextLabelGo = CreateUIObject("Label", btnNextGo.transform);
            SetRect(nextLabelGo, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            TextMeshProUGUI nextLabel = nextLabelGo.AddComponent<TextMeshProUGUI>();
            nextLabel.font = fontAsset;
            nextLabel.text = "NEXT QUESTION";
            nextLabel.fontSize = 28f;
            nextLabel.fontStyle = FontStyles.Bold;
            nextLabel.color = new Color(0.02f, 0.07f, 0.14f, 1.0f);
            nextLabel.alignment = TextAlignmentOptions.Center;

            // ==================== PANEL 3: RESULT ====================
            GameObject panelResult = CreateUIObject("Panel_Result", contentArea.transform);
            SetRect(panelResult, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            GameObject resCard = CreateUIObject("ResultCard", panelResult.transform);
            SetRect(resCard, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.95f), Vector2.zero, Vector2.zero);
            Image resCardImg = resCard.AddComponent<Image>();
            resCardImg.color = new Color(0.06f, 0.11f, 0.19f, 0.96f);

            // Result Title: 52pt bold cyan
            GameObject resTitleGo = CreateUIObject("ResultTitle", resCard.transform);
            SetRect(resTitleGo, new Vector2(0f, 0.80f), new Vector2(1f, 0.95f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI resTitleText = resTitleGo.AddComponent<TextMeshProUGUI>();
            resTitleText.font = fontAsset;
            resTitleText.text = "ASSESSMENT COMPLETED";
            resTitleText.fontSize = 52f;
            resTitleText.fontStyle = FontStyles.Bold;
            resTitleText.color = new Color(0.0f, 0.88f, 1.0f, 1.0f);
            resTitleText.alignment = TextAlignmentOptions.Center;

            // Score Value: 110pt bold white
            GameObject scoreValGo = CreateUIObject("Text_ScoreValue", resCard.transform);
            SetRect(scoreValGo, new Vector2(0f, 0.54f), new Vector2(1f, 0.80f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI scoreValText = scoreValGo.AddComponent<TextMeshProUGUI>();
            scoreValText.font = fontAsset;
            scoreValText.text = "5 / 5";
            scoreValText.fontSize = 110f;
            scoreValText.fontStyle = FontStyles.Bold;
            scoreValText.color = Color.white;
            scoreValText.alignment = TextAlignmentOptions.Center;

            // Score Percentage: 44pt bold green
            GameObject scorePctGo = CreateUIObject("Text_ScorePercentage", resCard.transform);
            SetRect(scorePctGo, new Vector2(0f, 0.42f), new Vector2(1f, 0.54f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI scorePctText = scorePctGo.AddComponent<TextMeshProUGUI>();
            scorePctText.font = fontAsset;
            scorePctText.text = "100% SCORE";
            scorePctText.fontSize = 44f;
            scorePctText.fontStyle = FontStyles.Bold;
            scorePctText.color = new Color(0.15f, 0.90f, 0.38f, 1.0f);
            scorePctText.alignment = TextAlignmentOptions.Center;

            // Feedback Summary: 32pt white
            GameObject resSummGo = CreateUIObject("Text_FeedbackSummary", resCard.transform);
            SetRect(resSummGo, new Vector2(0.08f, 0.22f), new Vector2(0.92f, 0.40f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI resSummText = resSummGo.AddComponent<TextMeshProUGUI>();
            resSummText.font = fontAsset;
            resSummText.text = "Performance feedback goes here.";
            resSummText.fontSize = 32f;
            resSummText.color = Color.white;
            resSummText.alignment = TextAlignmentOptions.Center;
            resSummText.textWrappingMode = TextWrappingModes.Normal;

            // Retry Button: 480 x 85 px with 32pt bold label
            GameObject btnRetryGo = CreateUIObject("Button_RetryQuiz", resCard.transform);
            SetRect(btnRetryGo, new Vector2(0.5f, 0.10f), new Vector2(0.5f, 0.10f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480f, 85f));
            Image btnRetryImg = btnRetryGo.AddComponent<Image>();
            btnRetryImg.color = new Color(0.0f, 0.82f, 0.96f, 1.0f);
            Button btnRetry = btnRetryGo.AddComponent<Button>();
            SetButtonColors(btnRetry, new Color(0.0f, 0.82f, 0.96f, 1.0f), new Color(0.2f, 0.95f, 1.0f, 1.0f), new Color(0.0f, 0.65f, 0.82f, 1.0f));

            GameObject retryLabelGo = CreateUIObject("Label", btnRetryGo.transform);
            SetRect(retryLabelGo, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            TextMeshProUGUI retryLabel = retryLabelGo.AddComponent<TextMeshProUGUI>();
            retryLabel.font = fontAsset;
            retryLabel.text = "RETRY ASSESSMENT";
            retryLabel.fontSize = 32f;
            retryLabel.fontStyle = FontStyles.Bold;
            retryLabel.color = new Color(0.02f, 0.07f, 0.14f, 1.0f);
            retryLabel.alignment = TextAlignmentOptions.Center;

            // ==================== WIRE CONTROLLER SERIALIZED FIELDS ====================
            SetField(controller, "assessmentTitle", title);
            SetField(controller, "assessmentSubtitle", subtitle);
            SetField(controller, "experimentOverview", overview);
            SetField(controller, "topicsCovered", topics);
            SetField(controller, "panelIntro", panelIntro);
            SetField(controller, "panelQuestion", panelQuestion);
            SetField(controller, "panelResult", panelResult);
            SetField(controller, "textIntroTitle", introTitleText);
            SetField(controller, "textIntroSubtitle", introSubText);
            SetField(controller, "textIntroOverview", introOverText);
            SetField(controller, "textIntroTopics", introTopicsText);
            SetField(controller, "textIntroMeta", introMetaText);
            SetField(controller, "btnStartQuiz", btnStart);
            SetField(controller, "textStationHeader", textTitle);
            SetField(controller, "textProgress", textProg);
            SetField(controller, "textQuestion", textQuestion);
            SetField(controller, "optionButtons", optionButtons);
            SetField(controller, "optionTexts", optionTexts);
            SetField(controller, "optionBackgrounds", optionBackgrounds);
            SetField(controller, "feedbackCard", fbCardGo);
            SetField(controller, "textFeedbackBanner", fbBannerText);
            SetField(controller, "textExplanation", fbExplText);
            SetField(controller, "btnNextQuestion", btnNext);
            SetField(controller, "textNextButtonLabel", nextLabel);
            SetField(controller, "textResultTitle", resTitleText);
            SetField(controller, "textScoreValue", scoreValText);
            SetField(controller, "textScorePercentage", scorePctText);
            SetField(controller, "textFeedbackSummary", resSummText);
            SetField(controller, "btnRetryQuiz", btnRetry);

            // Populate Questions and configure
            controller.Configure(title, subtitle, overview, topics, questions);

            return root;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void SetRect(GameObject go, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }

        private static void SetRect(GameObject go, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        private static void SetButtonColors(Button btn, Color normal, Color highlighted, Color pressed)
        {
            ColorBlock cb = btn.colors;
            cb.normalColor = normal;
            cb.highlightedColor = highlighted;
            cb.pressedColor = pressed;
            cb.selectedColor = highlighted;
            cb.disabledColor = new Color(normal.r, normal.g, normal.b, 0.4f);
            btn.colors = cb;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(target, value);
            }
        }

        public static List<MCQQuestion> GetDiodeQuestions()
        {
            return new List<MCQQuestion>()
            {
                new MCQQuestion(
                    "Under forward bias, how do the depletion region width and barrier potential of a silicon PN junction change?",
                    "Depletion region widens, barrier potential increases",
                    "Depletion region narrows, barrier potential decreases",
                    "Depletion region and barrier potential remain unaffected",
                    "Depletion region widens, barrier potential drops to zero",
                    1,
                    "In forward bias (anode positive relative to cathode), the applied electric field opposes the built-in potential barrier, narrowing the depletion layer and allowing majority carriers to cross."
                ),
                new MCQQuestion(
                    "What is the typical turn-on (knee) threshold voltage for a standard silicon PN junction diode at room temperature?",
                    "Approximately 0.2 V",
                    "Approximately 0.7 V",
                    "Approximately 1.5 V",
                    "Approximately 5.1 V",
                    1,
                    "Silicon diodes require approximately 0.6 V to 0.7 V of forward bias to overcome the internal barrier potential and enter the steep conduction state."
                ),
                new MCQQuestion(
                    "Why is a current-limiting series resistor connected in series with the diode in the test circuit?",
                    "To increase reverse breakdown voltage of the diode",
                    "To convert alternating current directly into high-frequency AC",
                    "To prevent excessive current from exceeding the diode maximum power dissipation",
                    "To cancel out junction capacitance under reverse bias",
                    2,
                    "Once a diode turns on, its dynamic internal resistance drops to a tiny fraction of an ohm. A series resistor is essential to limit current and protect the semiconductor junction from thermal destruction."
                ),
                new MCQQuestion(
                    "In which operational region is a Zener diode specifically designed to operate for stable voltage regulation?",
                    "Forward bias above 2.0 V",
                    "Reverse breakdown region beyond its Zener voltage (Vz)",
                    "Reverse bias strictly below knee voltage with zero leakage",
                    "Unbiased thermal equilibrium state",
                    1,
                    "In reverse breakdown, a Zener diode maintains an almost constant clamp voltage across wide variations in reverse current, making it an excellent voltage reference and regulator."
                ),
                new MCQQuestion(
                    "When measuring diode I-V characteristics, how are the DC voltmeter and DC milliammeter correctly connected?",
                    "Voltmeter in series with the diode; ammeter across the power supply",
                    "Both meters connected in series with each other and the diode",
                    "Voltmeter connected across the diode; ammeter connected in series with the diode",
                    "Both meters connected in parallel across the DC power supply",
                    2,
                    "An ammeter has very low impedance and must be in series with the diode branch to measure current; a voltmeter has very high impedance and must be connected across the diode terminals to measure junction drop."
                )
            };
        }

        public static List<MCQQuestion> GetRLCQuestions()
        {
            return new List<MCQQuestion>()
            {
                new MCQQuestion(
                    "In a series RLC circuit excited by a sinusoidal AC voltage source, which quantity is identical through all three components?",
                    "Voltage drop across each individual component",
                    "Instantaneous electrical loop current (I)",
                    "Component inductive reactance (XL)",
                    "Phase angle between current and source voltage",
                    1,
                    "In a series circuit, there is only a single closed conduction path, so the instantaneous and RMS current flowing through R, L, and C is identical at every point."
                ),
                new MCQQuestion(
                    "How do inductive reactance (XL) and capacitive reactance (XC) change as the excitation frequency increases?",
                    "XL increases linearly with frequency, while XC decreases inversely",
                    "XL decreases inversely, while XC increases linearly",
                    "Both XL and XC increase proportionally with frequency",
                    "Both XL and XC remain constant regardless of frequency",
                    0,
                    "Inductive reactance XL = 2*pi*f*L (proportional to f), whereas capacitive reactance XC = 1/(2*pi*f*C) (inversely proportional to f)."
                ),
                new MCQQuestion(
                    "At the series resonant frequency (fr), what is the relationship between reactances and total circuit impedance (Z)?",
                    "XL = 0, XC = infinity, and impedance Z reaches maximum infinity",
                    "XL = XC, net reactance is zero, and impedance Z equals resistance R (minimum)",
                    "XL + XC = R, and circuit behaves as a pure inductor",
                    "Impedance Z drops to 0 ohms regardless of resistor value",
                    1,
                    "At resonance, inductive and capacitive reactances exactly cancel out (XL - XC = 0). Circuit impedance drops to its minimum value Z = R, resulting in maximum loop current."
                ),
                new MCQQuestion(
                    "What is the correct mathematical expression for calculating the series resonance frequency (fr) of an RLC circuit?",
                    "fr = 1 / (2 * pi * sqrt(L * C))",
                    "fr = 2 * pi * sqrt(L * C)",
                    "fr = sqrt(L / C) / (2 * pi * R)",
                    "fr = R / (2 * pi * L * C)",
                    0,
                    "Setting XL = XC yields 2*pi*f*L = 1/(2*pi*f*C). Rearranging gives f^2 = 1/(4*pi^2*L*C), leading to fr = 1 / (2 * pi * sqrt(L * C))."
                ),
                new MCQQuestion(
                    "On the frequency-response curve of a series RLC circuit, how does increasing series resistance R affect the resonance peak and bandwidth?",
                    "Peak current increases and the resonance curve becomes much sharper",
                    "Peak current decreases and bandwidth widens (lower Quality Factor Q)",
                    "Resonant frequency fr shifts to a significantly higher frequency",
                    "Bandwidth drops to zero and circuit current becomes infinite",
                    1,
                    "Because peak current at resonance is Imax = Vsource / R, larger resistance reduces the maximum current and broadens the frequency-response peak (reducing Quality Factor Q = fr / Delta_f)."
                )
            };
        }
    }
}
