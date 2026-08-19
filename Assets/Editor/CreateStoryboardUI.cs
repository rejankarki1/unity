using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MetaQuestWindowRetrofit;
using MetaAdvancedFeatures.SceneUnderstanding;

namespace MetaAdvancedFeatures.Editor
{
    /// <summary>
    /// Editor Script that automatically generates all 11 Storyboard UI Panels under Canvas
    /// and assigns all Panel, Text, and InputField references to ARAppFlowManager.
    /// </summary>
    [InitializeOnLoad]
    public static class CreateStoryboardUI
    {
        static CreateStoryboardUI()
        {
            EditorApplication.delayCall += GenerateUIComponents;
        }

        [MenuItem("Meta XR/Generate Storyboard UI Panels in Canvas")]
        public static void GenerateUIComponents()
        {
            // Automatically clean up any missing script components across scene GameObjects
#pragma warning disable CS0618
            GameObject[] allObjs = Object.FindObjectsOfType<GameObject>(true);
            foreach (GameObject go in allObjs)
            {
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
            }

            // Find existing Canvas or create one
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null) canvas = Object.FindObjectOfType<Canvas>();
#pragma warning restore CS0618

            // Configure Main Camera for Meta Quest Passthrough underlay across all UI panels
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                OVRPassthroughLayer passthrough = mainCam.GetComponent<OVRPassthroughLayer>();
                if (passthrough == null)
                {
                    passthrough = mainCam.gameObject.AddComponent<OVRPassthroughLayer>();
                }
#pragma warning disable CS0618
                passthrough.overlayType = OVROverlay.OverlayType.Underlay;
#pragma warning restore CS0618
                passthrough.enabled = true;
            }

            if (canvas == null)
            {
                GameObject canvasObj = new GameObject("Canvas");
                canvas = canvasObj.AddComponent<Canvas>();
                canvasObj.AddComponent<CanvasScaler>();
                canvasObj.AddComponent<GraphicRaycaster>();
            }

            canvas.renderMode = RenderMode.WorldSpace;
            canvas.transform.position = new Vector3(0, 1.4f, 1.2f);
            canvas.transform.localScale = new Vector3(0.0012f, 0.0012f, 0.0012f);

            // Ensure StoryboardContainer exists under Canvas
            Transform container = canvas.transform.Find("StoryboardContainer");
            if (container == null)
            {
                GameObject containerObj = new GameObject("StoryboardContainer");
                containerObj.transform.SetParent(canvas.transform, false);
                RectTransform containerRT = containerObj.AddComponent<RectTransform>();
                containerRT.anchorMin = Vector2.zero;
                containerRT.anchorMax = Vector2.one;
                containerRT.sizeDelta = Vector2.zero;
                container = containerObj.transform;
            }

            // Create individual UI panels if they don't exist
            GameObject welcomePanel = EnsurePanel(container, "WelcomePanel", "WELCOME TO WINDOW RETROFIT AR", "Analyze energy efficiency & payback for your physical windows in Mixed Reality.", "GET STARTED", true);
            GameObject locationPanel = EnsurePanel(container, "LocationPanel", "SELECT WINDOW LOCATION", "Enter Zip Code or use default location (San Marcos, TX 78666):", "CONFIRM LOCATION & MEASURE", false);
            GameObject scanInstructionPanel = EnsureScanInstructionPanel(container, "ScanInstructionPanel", "Look at the target window to start analysis.", "Next", false);
            GameObject measurementPanel = EnsureMeasurementInstructionPanel(container, "MeasurementPanel", false);
            GameObject uValueInputPanel = EnsureUValueInputPanel(container, "UValueInputPanel", false);
            GameObject currentAnalysisPanel = EnsureCurrentAnalysisPanel(container, "CurrentAnalysisPanel", false);
            GameObject retrofitCategoryPanel = EnsureUnifiedRetrofitOptionsPanel(container, "RetrofitCategoryPanel", false);
            GameObject retrofitSelectPanel = EnsurePanel(container, "RetrofitSelectPanel", "RETROFIT UPGRADE SELECTION", "Browse available high-efficiency window options:", "SELECT THIS UPGRADE", false);
            GameObject retrofittedAnalysisPanel = EnsureRetrofittedAnalysisPanel(container, "RetrofittedAnalysisPanel", false);
            GameObject comparisonPanel = EnsureComparisonPanel(container, "ComparisonPanel", false);

            // Locate ARAppFlowManager on MeasurementController
#pragma warning disable CS0618
            ARAppFlowManager flowManager = Object.FindFirstObjectByType<ARAppFlowManager>();
            if (flowManager == null) flowManager = Object.FindObjectOfType<ARAppFlowManager>();
#pragma warning restore CS0618

            if (flowManager == null)
            {
                GameObject controllerObj = GameObject.Find("MeasurementController");
                if (controllerObj == null) controllerObj = new GameObject("MeasurementController");
                flowManager = controllerObj.AddComponent<ARAppFlowManager>();
            }

            // Assign Panel references to ARAppFlowManager
            flowManager.welcomePanel = welcomePanel;
            flowManager.locationPanel = locationPanel;
            flowManager.scanInstructionPanel = scanInstructionPanel;
            flowManager.measurementPanel = measurementPanel;
            flowManager.uValueInputPanel = uValueInputPanel;
            flowManager.currentAnalysisPanel = currentAnalysisPanel;
            flowManager.retrofitCategoryPanel = retrofitCategoryPanel;
            flowManager.retrofitSelectPanel = retrofitSelectPanel;
            flowManager.retrofittedAnalysisPanel = retrofittedAnalysisPanel;
            flowManager.comparisonPanel = comparisonPanel;

#pragma warning disable CS0618
            CustomLaserPointer laserPointer = Object.FindFirstObjectByType<CustomLaserPointer>();
            if (laserPointer == null) laserPointer = Object.FindObjectOfType<CustomLaserPointer>();
#pragma warning restore CS0618
            if (laserPointer != null) flowManager.laserPointer = laserPointer;

            // Wire input fields
            TMP_InputField uValField = uValueInputPanel.GetComponentInChildren<TMP_InputField>(true);
            if (uValField != null) flowManager.uValueInput = uValField;

            // Wire season radio indicators & buttons
            Transform leftCard = currentAnalysisPanel.transform.Find("LeftAnalysisCard");
            if (leftCard != null)
            {
                Image summerImg = leftCard.Find("SummerRadioBtn/Icon")?.GetComponent<Image>();
                Image winterImg = leftCard.Find("WinterRadioBtn/Icon")?.GetComponent<Image>();
                if (summerImg != null) flowManager.summerRadioIndicator = summerImg;
                if (winterImg != null) flowManager.winterRadioIndicator = winterImg;

                Button summerBtn = leftCard.Find("SummerRadioBtn")?.GetComponent<Button>();
                if (summerBtn != null)
                {
                    summerBtn.onClick.RemoveAllListeners();
                    summerBtn.onClick.AddListener(() => flowManager.SetSeasonSummer());
                }

                Button winterBtn = leftCard.Find("WinterRadioBtn")?.GetComponent<Button>();
                if (winterBtn != null)
                {
                    winterBtn.onClick.RemoveAllListeners();
                    winterBtn.onClick.AddListener(() => flowManager.SetSeasonWinter());
                }
            }

            // Wire unified retrofit sub-panels & controls
            Transform retrofitLeftCard = retrofitCategoryPanel.transform.Find("LeftRetrofitNavCard");
            if (retrofitLeftCard != null)
            {
                Image sizeImg = retrofitLeftCard.Find("SizeRadioBtn/Icon")?.GetComponent<Image>();
                Image upgImg = retrofitLeftCard.Find("UpgradeRadioBtn/Icon")?.GetComponent<Image>();
                Image trtImg = retrofitLeftCard.Find("TreatmentRadioBtn/Icon")?.GetComponent<Image>();
                if (sizeImg != null) flowManager.sizeRadioIndicator = sizeImg;
                if (upgImg != null) flowManager.upgradeRadioIndicator = upgImg;
                if (trtImg != null) flowManager.treatmentRadioIndicator = trtImg;

                Button sizeBtn = retrofitLeftCard.Find("SizeRadioBtn")?.GetComponent<Button>();
                if (sizeBtn != null)
                {
                    sizeBtn.onClick.RemoveAllListeners();
                    sizeBtn.onClick.AddListener(() => flowManager.SetRetrofitTabSize());
                }

                Button upgBtn = retrofitLeftCard.Find("UpgradeRadioBtn")?.GetComponent<Button>();
                if (upgBtn != null)
                {
                    upgBtn.onClick.RemoveAllListeners();
                    upgBtn.onClick.AddListener(() => flowManager.SetRetrofitTabUpgrade());
                }

                Button trtBtn = retrofitLeftCard.Find("TreatmentRadioBtn")?.GetComponent<Button>();
                if (trtBtn != null)
                {
                    trtBtn.onClick.RemoveAllListeners();
                    trtBtn.onClick.AddListener(() => flowManager.SetRetrofitTabTreatment());
                }

                TextMeshProUGUI notesTxt = retrofitLeftCard.Find("RetrofitNotesText")?.GetComponent<TextMeshProUGUI>();
                if (notesTxt != null) flowManager.retrofitNotesText = notesTxt;

                Button nextBtn = retrofitLeftCard.Find("CardActionButton")?.GetComponent<Button>();
                if (nextBtn != null)
                {
                    nextBtn.onClick.RemoveAllListeners();
                    nextBtn.onClick.AddListener(() => flowManager.OnClickRetrofitNext());
                }
            }

            Transform sizeCard = retrofitCategoryPanel.transform.Find("SizeSubCard");
            Transform upgCard = retrofitCategoryPanel.transform.Find("UpgradeSubCard");
            Transform trtCard = retrofitCategoryPanel.transform.Find("TreatmentSubCard");

            if (sizeCard != null)
            {
                flowManager.sizeSubPanel = sizeCard.gameObject;
                TMP_InputField bField = sizeCard.Find("BreadthInputField")?.GetComponent<TMP_InputField>();
                TMP_InputField hField = sizeCard.Find("HeightInputField")?.GetComponent<TMP_InputField>();
                if (bField != null) flowManager.breadthInput = bField;
                if (hField != null) flowManager.heightInput = hField;

                Button enterBtn = sizeCard.Find("EnterButton")?.GetComponent<Button>();
                if (enterBtn != null)
                {
                    enterBtn.onClick.RemoveAllListeners();
                    enterBtn.onClick.AddListener(() => flowManager.OnClickRetrofitNext());
                }
            }

            if (upgCard != null)
            {
                flowManager.upgradeSubPanel = upgCard.gameObject;
                Button prevBtn = upgCard.Find("CarouselControls/PrevBtn")?.GetComponent<Button>();
                Button nextBtn = upgCard.Find("CarouselControls/NextBtn")?.GetComponent<Button>();
                Button selectBtn = upgCard.Find("SelectButton")?.GetComponent<Button>();

                if (prevBtn != null) { prevBtn.onClick.RemoveAllListeners(); prevBtn.onClick.AddListener(() => flowManager.OnPreviousUpgradeOption()); }
                if (nextBtn != null) { nextBtn.onClick.RemoveAllListeners(); nextBtn.onClick.AddListener(() => flowManager.OnNextUpgradeOption()); }
                if (selectBtn != null) { selectBtn.onClick.RemoveAllListeners(); selectBtn.onClick.AddListener(() => flowManager.OnClickRetrofitNext()); }
            }

            if (trtCard != null)
            {
                flowManager.treatmentSubPanel = trtCard.gameObject;
                Button prevBtn = trtCard.Find("CarouselControls/PrevBtn")?.GetComponent<Button>();
                Button nextBtn = trtCard.Find("CarouselControls/NextBtn")?.GetComponent<Button>();
                Button selectBtn = trtCard.Find("SelectButton")?.GetComponent<Button>();

                if (prevBtn != null) { prevBtn.onClick.RemoveAllListeners(); prevBtn.onClick.AddListener(() => flowManager.OnPreviousTreatmentOption()); }
                if (nextBtn != null) { nextBtn.onClick.RemoveAllListeners(); nextBtn.onClick.AddListener(() => flowManager.OnNextTreatmentOption()); }
                if (selectBtn != null) { selectBtn.onClick.RemoveAllListeners(); selectBtn.onClick.AddListener(() => flowManager.OnClickRetrofitNext()); }
            }

            // Assign text displays
            flowManager.locationStatusText = GetOrCreateText(locationPanel, "DescriptionText", "Geolocating your position...\nPlease wait a moment.");
            flowManager.currentPerHourText = GetOrCreateText(currentAnalysisPanel, "CurrentPerHourText", "Energy cost per hour: $0.00");
            flowManager.currentPerDayText = GetOrCreateText(currentAnalysisPanel, "CurrentPerDayText", "Energy cost per day: $0.00");
            flowManager.currentPerMonthText = GetOrCreateText(currentAnalysisPanel, "CurrentPerMonthText", "Energy cost per month: $0.00");

            // Wire retrofitted season radio indicators & buttons
            Transform retroLeftCard = retrofittedAnalysisPanel.transform.Find("LeftRetrofittedCard");
            if (retroLeftCard != null)
            {
                Image summerImg = retroLeftCard.Find("SummerRadioBtn/Icon")?.GetComponent<Image>();
                Image winterImg = retroLeftCard.Find("WinterRadioBtn/Icon")?.GetComponent<Image>();
                if (summerImg != null) flowManager.retroSummerRadioIndicator = summerImg;
                if (winterImg != null) flowManager.retroWinterRadioIndicator = winterImg;

                Button summerBtn = retroLeftCard.Find("SummerRadioBtn")?.GetComponent<Button>();
                if (summerBtn != null)
                {
                    summerBtn.onClick.RemoveAllListeners();
                    summerBtn.onClick.AddListener(() => flowManager.SetSeasonSummer());
                }

                Button winterBtn = retroLeftCard.Find("WinterRadioBtn")?.GetComponent<Button>();
                if (winterBtn != null)
                {
                    winterBtn.onClick.RemoveAllListeners();
                    winterBtn.onClick.AddListener(() => flowManager.SetSeasonWinter());
                }
            }

            flowManager.retroPerHourText = GetOrCreateText(retrofittedAnalysisPanel, "RetroPerHourText", "Energy cost per hour: $0.00");
            flowManager.retroPerDayText = GetOrCreateText(retrofittedAnalysisPanel, "RetroPerDayText", "Energy cost per day: $0.00");
            flowManager.retroPerMonthText = GetOrCreateText(retrofittedAnalysisPanel, "RetroPerMonthText", "Energy cost per month: $0.00");

            flowManager.retrofitTitleText = GetOrCreateText(retrofitSelectPanel, "RetrofitTitleText", "Thermally Broken Single Hung Window");
            flowManager.retrofitSpecsText = GetOrCreateText(retrofitSelectPanel, "RetrofitSpecsText", "Size: 35.25 in. x 59.25 in.\nU-Value: 0.40");

            // Wire comparison matrix season radio indicators & buttons
            Transform compCard = comparisonPanel.transform.Find("LeftComparisonCard");
            if (compCard != null)
            {
                Image summerImg = compCard.Find("SummerRadioBtn/Icon")?.GetComponent<Image>();
                Image winterImg = compCard.Find("WinterRadioBtn/Icon")?.GetComponent<Image>();
                if (summerImg != null) flowManager.compSummerRadioIndicator = summerImg;
                if (winterImg != null) flowManager.compWinterRadioIndicator = winterImg;

                Button summerBtn = compCard.Find("SummerRadioBtn")?.GetComponent<Button>();
                if (summerBtn != null)
                {
                    summerBtn.onClick.RemoveAllListeners();
                    summerBtn.onClick.AddListener(() => flowManager.SetSeasonSummer());
                }

                Button winterBtn = compCard.Find("WinterRadioBtn")?.GetComponent<Button>();
                if (winterBtn != null)
                {
                    winterBtn.onClick.RemoveAllListeners();
                    winterBtn.onClick.AddListener(() => flowManager.SetSeasonWinter());
                }

                Button otherBtn = compCard.Find("OtherRetrofitButton")?.GetComponent<Button>();
                if (otherBtn != null)
                {
                    otherBtn.onClick.RemoveAllListeners();
                    otherBtn.onClick.AddListener(() => flowManager.ShowPanel(retrofitCategoryPanel));
                }

                Button endBtn = compCard.Find("EndButton")?.GetComponent<Button>();
                if (endBtn != null)
                {
                    endBtn.onClick.RemoveAllListeners();
                    endBtn.onClick.AddListener(() => flowManager.ShowPanel(welcomePanel));
                }
            }

            flowManager.compCurrentHour = GetOrCreateText(comparisonPanel, "CompCurrentHour", "$0.00");
            flowManager.compRetroHour = GetOrCreateText(comparisonPanel, "CompRetroHour", "$0.00");
            flowManager.compCurrentDay = GetOrCreateText(comparisonPanel, "CompCurrentDay", "$0.00");
            flowManager.compRetroDay = GetOrCreateText(comparisonPanel, "CompRetroDay", "$0.00");
            flowManager.compCurrentMonth = GetOrCreateText(comparisonPanel, "CompCurrentMonth", "$0.00");
            flowManager.compRetroMonth = GetOrCreateText(comparisonPanel, "CompRetroMonth", "$0.00");

            // Attach button onClick events
            SetupButtonEvent(welcomePanel, () => flowManager.OnWelcomeStartClicked());
            SetupButtonEvent(locationPanel, () => flowManager.OnLocationConfirmed(true));
            SetupButtonEvent(scanInstructionPanel, () => flowManager.ShowPanel(measurementPanel));
            SetupButtonEvent(measurementPanel, () => flowManager.ShowPanel(uValueInputPanel));
            SetupButtonEvent(uValueInputPanel, () => flowManager.SubmitUValueAndCalculate());
            SetupButtonEvent(currentAnalysisPanel, () => flowManager.ShowPanel(retrofitCategoryPanel));
            SetupButtonEvent(retrofitCategoryPanel, () => flowManager.OnClickRetrofitNext());
            SetupButtonEvent(retrofitSelectPanel, () => flowManager.OnClickRetrofitNext());
            SetupButtonEvent(retrofittedAnalysisPanel, () => flowManager.ShowComparisonMatrix());
            SetupButtonEvent(comparisonPanel, () => flowManager.ShowPanel(welcomePanel));

            // Generate Universal Global Menu Bar & Modals matching screenshot
            EnsureGlobalMenuOverlay(container, flowManager);

            EditorUtility.SetDirty(flowManager);
            if (container != null && container.gameObject != null)
            {
                EditorUtility.SetDirty(container.gameObject);
            }
            Debug.Log("[CreateStoryboardUI] Automatically generated & connected all 11 Storyboard UI Panels & Global Action Menu under Canvas to ARAppFlowManager!");
        }

        private static GameObject EnsureScanInstructionPanel(Transform parent, string panelName, string instructionText, string buttonText, bool startActive)
        {
            GameObject panel = null;
            Transform existing = parent.Find(panelName);
            if (existing != null)
            {
                panel = existing.gameObject;
            }
            else
            {
                panel = new GameObject(panelName);
                panel.transform.SetParent(parent, false);
            }

            RectTransform rt = panel.GetComponent<RectTransform>();
            if (rt == null) rt = panel.AddComponent<RectTransform>();

            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero; // Transparent panel layout

            // 1. Top dark banner card matching screenshot ("Look at the target window to start analysis.")
            Transform topBannerTransform = panel.transform.Find("TopBannerCard");
            GameObject topBannerObj = null;
            if (topBannerTransform != null)
            {
                topBannerObj = topBannerTransform.gameObject;
            }
            else
            {
                topBannerObj = new GameObject("TopBannerCard");
                topBannerObj.transform.SetParent(panel.transform, false);
            }

            RectTransform topBannerRT = topBannerObj.GetComponent<RectTransform>();
            if (topBannerRT == null) topBannerRT = topBannerObj.AddComponent<RectTransform>();
            topBannerRT.anchorMin = new Vector2(0.5f, 0.5f);
            topBannerRT.anchorMax = new Vector2(0.5f, 0.5f);
            topBannerRT.pivot = new Vector2(0.5f, 0.5f);
            topBannerRT.anchoredPosition = new Vector2(0, 180); // Top center
            topBannerRT.sizeDelta = new Vector2(520, 90);

            Image topBannerBg = topBannerObj.GetComponent<Image>();
            if (topBannerBg == null) topBannerBg = topBannerObj.AddComponent<Image>();
            topBannerBg.color = new Color(0.05f, 0.05f, 0.05f, 1.0f); // Solid dark black card

            TextMeshProUGUI bannerTmp = GetOrCreateText(topBannerObj, "InstructionText", instructionText, Vector2.zero, 20, FontStyles.Normal);
            bannerTmp.rectTransform.sizeDelta = new Vector2(480, 80);

            // 2. Bottom vibrant blue button matching screenshot ("Next")
            Transform btnTransform = panel.transform.Find("ActionButton");
            GameObject btnObj = null;
            if (btnTransform != null)
            {
                btnObj = btnTransform.gameObject;
            }
            else
            {
                btnObj = new GameObject("ActionButton");
                btnObj.transform.SetParent(panel.transform, false);
            }

            RectTransform btnRT = btnObj.GetComponent<RectTransform>();
            if (btnRT == null) btnRT = btnObj.AddComponent<RectTransform>();
            btnRT.anchorMin = new Vector2(0.5f, 0.5f);
            btnRT.anchorMax = new Vector2(0.5f, 0.5f);
            btnRT.pivot = new Vector2(0.5f, 0.5f);
            btnRT.anchoredPosition = new Vector2(0, -180); // Bottom center
            btnRT.sizeDelta = new Vector2(200, 50);

            Image btnBg = btnObj.GetComponent<Image>();
            if (btnBg == null) btnBg = btnObj.AddComponent<Image>();
            btnBg.color = new Color(0.10f, 0.15f, 0.85f, 1.0f); // Royal blue button

            Button btn = btnObj.GetComponent<Button>();
            if (btn == null) btn = btnObj.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = new Color(0.20f, 0.25f, 0.95f, 1.0f);
            btn.colors = cb;

            GetOrCreateText(btnObj, "ButtonText", buttonText, Vector2.zero, 18, FontStyles.Bold);

            panel.SetActive(startActive);
            return panel;
        }

        private static GameObject EnsureMeasurementInstructionPanel(Transform parent, string panelName, bool startActive)
        {
            GameObject panel = null;
            Transform existing = parent.Find(panelName);
            if (existing != null)
            {
                panel = existing.gameObject;
            }
            else
            {
                panel = new GameObject(panelName);
                panel.transform.SetParent(parent, false);
            }

            RectTransform rt = panel.GetComponent<RectTransform>();
            if (rt == null) rt = panel.AddComponent<RectTransform>();

            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero; // Transparent overlay canvas

            // 1. Left Card Container (dark rounded rectangle matching screenshot)
            Transform cardTransform = panel.transform.Find("LeftInstructionCard");
            GameObject cardObj = null;
            if (cardTransform != null)
            {
                cardObj = cardTransform.gameObject;
            }
            else
            {
                cardObj = new GameObject("LeftInstructionCard");
                cardObj.transform.SetParent(panel.transform, false);
            }

            RectTransform cardRT = cardObj.GetComponent<RectTransform>();
            if (cardRT == null) cardRT = cardObj.AddComponent<RectTransform>();
            cardRT.anchorMin = new Vector2(0.5f, 0.5f);
            cardRT.anchorMax = new Vector2(0.5f, 0.5f);
            cardRT.pivot = new Vector2(0.5f, 0.5f);
            cardRT.anchoredPosition = new Vector2(-320, 20); // Positioned at left side
            cardRT.sizeDelta = new Vector2(460, 520);

            Image cardBg = cardObj.GetComponent<Image>();
            if (cardBg == null) cardBg = cardObj.AddComponent<Image>();
            cardBg.color = new Color(0.05f, 0.05f, 0.05f, 1.0f); // Solid dark black card

            // Main Title
            GetOrCreateText(cardObj, "TitleText", "Select the Window\nArea Using Controllers", new Vector2(0, 190), 22, FontStyles.Bold);

            // Subtitle
            TextMeshProUGUI subTmp = GetOrCreateText(cardObj, "SubtitleText", "How to overlay rectangular area over the window?", new Vector2(0, 115), 14, FontStyles.Bold);
            subTmp.alignment = TextAlignmentOptions.Left;
            subTmp.rectTransform.sizeDelta = new Vector2(400, 30);

            // Bullet Points
            string bulletContent =
                "• Use the <b>left controller</b> to point to one corner of the window.\n" +
                "• Press the button located near your <b>left index finger</b> to mark the first point.\n" +
                "• Use the <b>right controller</b> to point to the opposite corner of the window.\n" +
                "• Press the button located near your <b>right index finger</b> to mark the second point.\n" +
                "• A <b>green rectangular box</b> will appear over the window area.";

            TextMeshProUGUI bulletTmp = GetOrCreateText(cardObj, "BulletText", bulletContent, new Vector2(0, -20), 13, FontStyles.Normal);
            bulletTmp.alignment = TextAlignmentOptions.Left;
            bulletTmp.rectTransform.sizeDelta = new Vector2(410, 220);
#pragma warning disable CS0618
            bulletTmp.enableWordWrapping = true;
#pragma warning restore CS0618

            // Footer Text "Click next."
            GetOrCreateText(cardObj, "FooterText", "Click next.", new Vector2(0, -165), 15, FontStyles.Bold);

            // Card Action Button ("Next")
            Transform cardBtnTransform = cardObj.transform.Find("CardActionButton");
            GameObject cardBtnObj = null;
            if (cardBtnTransform != null)
            {
                cardBtnObj = cardBtnTransform.gameObject;
            }
            else
            {
                cardBtnObj = new GameObject("CardActionButton");
                cardBtnObj.transform.SetParent(cardObj.transform, false);
            }

            RectTransform cardBtnRT = cardBtnObj.GetComponent<RectTransform>();
            if (cardBtnRT == null) cardBtnRT = cardBtnObj.AddComponent<RectTransform>();
            cardBtnRT.anchoredPosition = new Vector2(0, -215);
            cardBtnRT.sizeDelta = new Vector2(180, 45);

            Image cardBtnBg = cardBtnObj.GetComponent<Image>();
            if (cardBtnBg == null) cardBtnBg = cardBtnObj.AddComponent<Image>();
            cardBtnBg.color = new Color(0.10f, 0.15f, 0.85f, 1.0f); // Royal blue button

            Button cardBtn = cardBtnObj.GetComponent<Button>();
            if (cardBtn == null) cardBtn = cardBtnObj.AddComponent<Button>();

            GetOrCreateText(cardBtnObj, "ButtonText", "Next", Vector2.zero, 18, FontStyles.Bold);

            // 2. Bottom Center Button ("Next") matching screenshot
            Transform bottomBtnTransform = panel.transform.Find("ActionButton");
            GameObject bottomBtnObj = null;
            if (bottomBtnTransform != null)
            {
                bottomBtnObj = bottomBtnTransform.gameObject;
            }
            else
            {
                bottomBtnObj = new GameObject("ActionButton");
                bottomBtnObj.transform.SetParent(panel.transform, false);
            }

            RectTransform bottomBtnRT = bottomBtnObj.GetComponent<RectTransform>();
            if (bottomBtnRT == null) bottomBtnRT = bottomBtnObj.AddComponent<RectTransform>();
            bottomBtnRT.anchorMin = new Vector2(0.5f, 0.5f);
            bottomBtnRT.anchorMax = new Vector2(0.5f, 0.5f);
            bottomBtnRT.pivot = new Vector2(0.5f, 0.5f);
            bottomBtnRT.anchoredPosition = new Vector2(0, -190); // Bottom center
            bottomBtnRT.sizeDelta = new Vector2(200, 50);

            Image bottomBtnBg = bottomBtnObj.GetComponent<Image>();
            if (bottomBtnBg == null) bottomBtnBg = bottomBtnObj.AddComponent<Image>();
            bottomBtnBg.color = new Color(0.10f, 0.15f, 0.85f, 1.0f); // Royal blue button

            Button bottomBtn = bottomBtnObj.GetComponent<Button>();
            if (bottomBtn == null) bottomBtn = bottomBtnObj.AddComponent<Button>();

            GetOrCreateText(bottomBtnObj, "ButtonText", "Next", Vector2.zero, 18, FontStyles.Bold);

            panel.SetActive(startActive);
            return panel;
        }

        private static GameObject EnsureUValueInputPanel(Transform parent, string panelName, bool startActive)
        {
            GameObject panel = null;
            Transform existing = parent.Find(panelName);
            if (existing != null)
            {
                panel = existing.gameObject;
            }
            else
            {
                panel = new GameObject(panelName);
                panel.transform.SetParent(parent, false);
            }

            RectTransform rt = panel.GetComponent<RectTransform>();
            if (rt == null) rt = panel.AddComponent<RectTransform>();

            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero; // Transparent overlay canvas

            // 1. Left Card Container (dark rounded rectangle matching screenshot)
            Transform cardTransform = panel.transform.Find("LeftUValueCard");
            GameObject cardObj = null;
            if (cardTransform != null)
            {
                cardObj = cardTransform.gameObject;
            }
            else
            {
                cardObj = new GameObject("LeftUValueCard");
                cardObj.transform.SetParent(panel.transform, false);
            }

            RectTransform cardRT = cardObj.GetComponent<RectTransform>();
            if (cardRT == null) cardRT = cardObj.AddComponent<RectTransform>();
            cardRT.anchorMin = new Vector2(0.5f, 0.5f);
            cardRT.anchorMax = new Vector2(0.5f, 0.5f);
            cardRT.pivot = new Vector2(0.5f, 0.5f);
            cardRT.anchoredPosition = new Vector2(-320, 20); // Positioned at left side
            cardRT.sizeDelta = new Vector2(460, 560);

            Image cardBg = cardObj.GetComponent<Image>();
            if (cardBg == null) cardBg = cardObj.AddComponent<Image>();
            cardBg.color = new Color(0.05f, 0.05f, 0.05f, 1.0f); // Solid dark black card

            // Title: "Enter U-value of the window if known:"
            GetOrCreateText(cardObj, "TitleText", "Enter U-value of the\nwindow if known:", new Vector2(0, 220), 22, FontStyles.Bold);

            // Input Field Box for U-Value
            Transform inputTransform = cardObj.transform.Find("UValueInputField");
            GameObject inputObj = null;
            if (inputTransform != null)
            {
                inputObj = inputTransform.gameObject;
            }
            else
            {
                inputObj = new GameObject("UValueInputField");
                inputObj.transform.SetParent(cardObj.transform, false);
            }

            RectTransform inputRT = inputObj.GetComponent<RectTransform>();
            if (inputRT == null) inputRT = inputObj.AddComponent<RectTransform>();
            inputRT.anchoredPosition = new Vector2(0, 160);
            inputRT.sizeDelta = new Vector2(320, 45);

            Image inputBg = inputObj.GetComponent<Image>();
            if (inputBg == null) inputBg = inputObj.AddComponent<Image>();
            inputBg.color = new Color(0.55f, 0.55f, 0.58f, 1.0f); // Gray input field matching screenshot

            TMP_InputField inputField = inputObj.GetComponent<TMP_InputField>();
            if (inputField == null) inputField = inputObj.AddComponent<TMP_InputField>();

            TextMeshProUGUI inputText = GetOrCreateText(inputObj, "Text", "", Vector2.zero, 18, FontStyles.Normal);
            inputText.color = Color.black;
            inputText.alignment = TextAlignmentOptions.Center;

            TextMeshProUGUI placeholderText = GetOrCreateText(inputObj, "Placeholder", "e.g. 0.48", Vector2.zero, 18, FontStyles.Italic);
            placeholderText.color = new Color(0.3f, 0.3f, 0.3f, 0.8f);
            placeholderText.alignment = TextAlignmentOptions.Center;

            inputField.textComponent = inputText;
            inputField.placeholder = placeholderText;

            // Middle Section 1 & 2 Text
            string infoContent =
                "<b>What is U-Value?</b>\n" +
                "<b>U-Value</b> measures how much heat passes through a window, door, or wall. It indicates the material's insulating performance.\n" +
                "Unit: Btu/hr·ft²·°F\n\n" +
                "<b>Where Can I Find the U-Value?</b>\n" +
                "You can usually find the U-Value from:\n" +
                "• Window manufacturer's label or website.\n" +
                "• Product specification sheet.";

            TextMeshProUGUI infoTmp = GetOrCreateText(cardObj, "InfoText", infoContent, new Vector2(0, 20), 13, FontStyles.Normal);
            infoTmp.alignment = TextAlignmentOptions.Left;
            infoTmp.rectTransform.sizeDelta = new Vector2(410, 200);
#pragma warning disable CS0618
            infoTmp.enableWordWrapping = true;
#pragma warning restore CS0618

            // Bottom Section 3 Text (Fallback Notice)
            string fallbackContent =
                "<b>Don't know? Click next.</b>\n" +
                "Maximum U-value of a window from International Energy Conservation Code (IECC) or Residential Building Code (RBC) will be used.";

            TextMeshProUGUI fallbackTmp = GetOrCreateText(cardObj, "FallbackText", fallbackContent, new Vector2(0, -145), 13, FontStyles.Normal);
            fallbackTmp.alignment = TextAlignmentOptions.Left;
            fallbackTmp.rectTransform.sizeDelta = new Vector2(410, 80);
#pragma warning disable CS0618
            fallbackTmp.enableWordWrapping = true;
#pragma warning restore CS0618

            // Card Action Button ("Next")
            Transform cardBtnTransform = cardObj.transform.Find("CardActionButton");
            GameObject cardBtnObj = null;
            if (cardBtnTransform != null)
            {
                cardBtnObj = cardBtnTransform.gameObject;
            }
            else
            {
                cardBtnObj = new GameObject("CardActionButton");
                cardBtnObj.transform.SetParent(cardObj.transform, false);
            }

            RectTransform cardBtnRT = cardBtnObj.GetComponent<RectTransform>();
            if (cardBtnRT == null) cardBtnRT = cardBtnObj.AddComponent<RectTransform>();
            cardBtnRT.anchoredPosition = new Vector2(0, -225);
            cardBtnRT.sizeDelta = new Vector2(180, 45);

            Image cardBtnBg = cardBtnObj.GetComponent<Image>();
            if (cardBtnBg == null) cardBtnBg = cardBtnObj.AddComponent<Image>();
            cardBtnBg.color = new Color(0.10f, 0.15f, 0.85f, 1.0f); // Royal blue button

            Button cardBtn = cardBtnObj.GetComponent<Button>();
            if (cardBtn == null) cardBtn = cardBtnObj.AddComponent<Button>();

            GetOrCreateText(cardBtnObj, "ButtonText", "Next", Vector2.zero, 18, FontStyles.Bold);

            // Bottom Center Button ("Next") matching screenshot
            Transform bottomBtnTransform = panel.transform.Find("ActionButton");
            GameObject bottomBtnObj = null;
            if (bottomBtnTransform != null)
            {
                bottomBtnObj = bottomBtnTransform.gameObject;
            }
            else
            {
                bottomBtnObj = new GameObject("ActionButton");
                bottomBtnObj.transform.SetParent(panel.transform, false);
            }

            RectTransform bottomBtnRT = bottomBtnObj.GetComponent<RectTransform>();
            if (bottomBtnRT == null) bottomBtnRT = bottomBtnObj.AddComponent<RectTransform>();
            bottomBtnRT.anchorMin = new Vector2(0.5f, 0.5f);
            bottomBtnRT.anchorMax = new Vector2(0.5f, 0.5f);
            bottomBtnRT.pivot = new Vector2(0.5f, 0.5f);
            bottomBtnRT.anchoredPosition = new Vector2(0, -190); // Bottom center
            bottomBtnRT.sizeDelta = new Vector2(200, 50);

            Image bottomBtnBg = bottomBtnObj.GetComponent<Image>();
            if (bottomBtnBg == null) bottomBtnBg = bottomBtnObj.AddComponent<Image>();
            bottomBtnBg.color = new Color(0.10f, 0.15f, 0.85f, 1.0f); // Royal blue button

            Button bottomBtn = bottomBtnObj.GetComponent<Button>();
            if (bottomBtn == null) bottomBtn = bottomBtnObj.AddComponent<Button>();

            GetOrCreateText(bottomBtnObj, "ButtonText", "Next", Vector2.zero, 18, FontStyles.Bold);

            panel.SetActive(startActive);
            return panel;
        }

        private static GameObject EnsureCurrentAnalysisPanel(Transform parent, string panelName, bool startActive)
        {
            GameObject panel = null;
            Transform existing = parent.Find(panelName);
            if (existing != null)
            {
                panel = existing.gameObject;
            }
            else
            {
                panel = new GameObject(panelName);
                panel.transform.SetParent(parent, false);
            }

            RectTransform rt = panel.GetComponent<RectTransform>();
            if (rt == null) rt = panel.AddComponent<RectTransform>();

            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero; // Transparent overlay canvas

            // 1. Left Card Container (dark rounded rectangle matching screenshot)
            Transform cardTransform = panel.transform.Find("LeftAnalysisCard");
            GameObject cardObj = null;
            if (cardTransform != null)
            {
                cardObj = cardTransform.gameObject;
            }
            else
            {
                cardObj = new GameObject("LeftAnalysisCard");
                cardObj.transform.SetParent(panel.transform, false);
            }

            RectTransform cardRT = cardObj.GetComponent<RectTransform>();
            if (cardRT == null) cardRT = cardObj.AddComponent<RectTransform>();
            cardRT.anchorMin = new Vector2(0.5f, 0.5f);
            cardRT.anchorMax = new Vector2(0.5f, 0.5f);
            cardRT.pivot = new Vector2(0.5f, 0.5f);
            cardRT.anchoredPosition = new Vector2(-320, 20); // Left side
            cardRT.sizeDelta = new Vector2(460, 560);

            Image cardBg = cardObj.GetComponent<Image>();
            if (cardBg == null) cardBg = cardObj.AddComponent<Image>();
            cardBg.color = new Color(0.05f, 0.05f, 0.05f, 1.0f); // Solid dark black card

            // Header Title: "Current window energy cost analysis"
            GetOrCreateText(cardObj, "TitleText", "Current window\nenergy cost analysis", new Vector2(0, 220), 22, FontStyles.Bold);

            // Divider Line 1
            EnsureDividerLine(cardObj, "Divider1", new Vector2(0, 165), 410);

            // Season Selector Label: "Select season"
            TextMeshProUGUI seasonLabel = GetOrCreateText(cardObj, "SelectSeasonLabel", "Select season", new Vector2(-120, 140), 16, FontStyles.Bold);
            seasonLabel.alignment = TextAlignmentOptions.Left;

            // Summer Radio Button
            GameObject summerBtnObj = EnsureSubObject(cardObj, "SummerRadioBtn");
            RectTransform summerRT = summerBtnObj.GetComponent<RectTransform>();
            summerRT.anchoredPosition = new Vector2(-110, 105);
            summerRT.sizeDelta = new Vector2(130, 30);

            Image summerIcon = EnsureSubObject(summerBtnObj, "Icon").GetComponent<Image>();
            summerIcon.color = new Color(0.12f, 0.45f, 1.0f, 1.0f); // Blue radio circle
            RectTransform summerIconRT = summerIcon.GetComponent<RectTransform>();
            summerIconRT.anchoredPosition = new Vector2(-45, 0);
            summerIconRT.sizeDelta = new Vector2(20, 20);

            TextMeshProUGUI summerText = GetOrCreateText(summerBtnObj, "Text", "Summer", new Vector2(15, 0), 16, FontStyles.Bold);
            summerText.alignment = TextAlignmentOptions.Left;
            Button sBtn = summerBtnObj.GetComponent<Button>();
            if (sBtn == null) summerBtnObj.AddComponent<Button>();

            // Winter Radio Button
            GameObject winterBtnObj = EnsureSubObject(cardObj, "WinterRadioBtn");
            RectTransform winterRT = winterBtnObj.GetComponent<RectTransform>();
            winterRT.anchoredPosition = new Vector2(40, 105);
            winterRT.sizeDelta = new Vector2(130, 30);

            Image winterIcon = EnsureSubObject(winterBtnObj, "Icon").GetComponent<Image>();
            winterIcon.color = Color.white; // White radio circle when unselected
            RectTransform winterIconRT = winterIcon.GetComponent<RectTransform>();
            winterIconRT.anchoredPosition = new Vector2(-45, 0);
            winterIconRT.sizeDelta = new Vector2(20, 20);

            TextMeshProUGUI winterText = GetOrCreateText(winterBtnObj, "Text", "Winter", new Vector2(15, 0), 16, FontStyles.Bold);
            winterText.alignment = TextAlignmentOptions.Left;
            Button wBtn = winterBtnObj.GetComponent<Button>();
            if (wBtn == null) winterBtnObj.AddComponent<Button>();

            // Energy Cost Texts
            TextMeshProUGUI hourText = GetOrCreateText(cardObj, "CurrentPerHourText", "Energy cost per hour: $ 10.00", new Vector2(-20, 65), 16, FontStyles.Bold);
            hourText.alignment = TextAlignmentOptions.Left;
            hourText.rectTransform.sizeDelta = new Vector2(400, 30);

            TextMeshProUGUI dayText = GetOrCreateText(cardObj, "CurrentPerDayText", "Energy cost per day: $ 240.00", new Vector2(-20, 30), 16, FontStyles.Bold);
            dayText.alignment = TextAlignmentOptions.Left;
            dayText.rectTransform.sizeDelta = new Vector2(400, 30);

            TextMeshProUGUI monthText = GetOrCreateText(cardObj, "CurrentPerMonthText", "Energy cost per month: $ 7200.00", new Vector2(-20, -5), 16, FontStyles.Bold);
            monthText.alignment = TextAlignmentOptions.Left;
            monthText.rectTransform.sizeDelta = new Vector2(400, 30);

            // Yearly Trend Label & Bar Chart Icon
            TextMeshProUGUI trendLabel = GetOrCreateText(cardObj, "YearlyTrendLabel", "Yearly trend:", new Vector2(-120, -45), 16, FontStyles.Bold);
            trendLabel.alignment = TextAlignmentOptions.Left;

            GameObject chartObj = EnsureSubObject(cardObj, "BarChartIcon");
            RectTransform chartRT = chartObj.GetComponent<RectTransform>();
            chartRT.anchoredPosition = new Vector2(20, -85);
            chartRT.sizeDelta = new Vector2(120, 80);

            // Build 5 vertical bars matching screenshot chart icon
            int[] barHeights = new int[] { 35, 25, 45, 55, 70 };
            for (int i = 0; i < 5; i++)
            {
                GameObject bar = EnsureSubObject(chartObj, "Bar_" + i);
                Image barImg = bar.GetComponent<Image>();
                barImg.color = Color.white;
                RectTransform barRT = bar.GetComponent<RectTransform>();
                barRT.anchoredPosition = new Vector2(-40 + (i * 20), -40 + (barHeights[i] / 2));
                barRT.sizeDelta = new Vector2(12, barHeights[i]);
            }

            // Divider Line 2
            EnsureDividerLine(cardObj, "Divider2", new Vector2(0, -145), 410);

            // Footer Notice
            GetOrCreateText(cardObj, "FooterText", "Click next to select retrofit options.", new Vector2(0, -175), 14, FontStyles.Bold);

            // Card Action Button ("Next")
            Transform cardBtnTransform = cardObj.transform.Find("CardActionButton");
            GameObject cardBtnObj = null;
            if (cardBtnTransform != null) cardBtnObj = cardBtnTransform.gameObject;
            else cardBtnObj = new GameObject("CardActionButton");
            cardBtnObj.transform.SetParent(cardObj.transform, false);

            RectTransform cardBtnRT = cardBtnObj.GetComponent<RectTransform>();
            if (cardBtnRT == null) cardBtnRT = cardBtnObj.AddComponent<RectTransform>();
            cardBtnRT.anchoredPosition = new Vector2(0, -225);
            cardBtnRT.sizeDelta = new Vector2(180, 45);

            Image cardBtnBg = cardBtnObj.GetComponent<Image>();
            if (cardBtnBg == null) cardBtnBg = cardBtnObj.AddComponent<Image>();
            cardBtnBg.color = new Color(0.10f, 0.15f, 0.85f, 1.0f);

            Button cardBtn = cardBtnObj.GetComponent<Button>();
            if (cardBtn == null) cardBtn = cardBtnObj.AddComponent<Button>();
            GetOrCreateText(cardBtnObj, "ButtonText", "Next", Vector2.zero, 18, FontStyles.Bold);

            // Bottom Center Button ("Next")
            Transform bottomBtnTransform = panel.transform.Find("ActionButton");
            GameObject bottomBtnObj = null;
            if (bottomBtnTransform != null) bottomBtnObj = bottomBtnTransform.gameObject;
            else bottomBtnObj = new GameObject("ActionButton");
            bottomBtnObj.transform.SetParent(panel.transform, false);

            RectTransform bottomBtnRT = bottomBtnObj.GetComponent<RectTransform>();
            if (bottomBtnRT == null) bottomBtnRT = bottomBtnObj.AddComponent<RectTransform>();
            bottomBtnRT.anchorMin = new Vector2(0.5f, 0.5f);
            bottomBtnRT.anchorMax = new Vector2(0.5f, 0.5f);
            bottomBtnRT.pivot = new Vector2(0.5f, 0.5f);
            bottomBtnRT.anchoredPosition = new Vector2(0, -190);
            bottomBtnRT.sizeDelta = new Vector2(200, 50);

            Image bottomBtnBg = bottomBtnObj.GetComponent<Image>();
            if (bottomBtnBg == null) bottomBtnBg = bottomBtnObj.AddComponent<Image>();
            bottomBtnBg.color = new Color(0.10f, 0.15f, 0.85f, 1.0f);

            Button bottomBtn = bottomBtnObj.GetComponent<Button>();
            if (bottomBtn == null) bottomBtn = bottomBtnObj.AddComponent<Button>();
            GetOrCreateText(bottomBtnObj, "ButtonText", "Next", Vector2.zero, 18, FontStyles.Bold);

            panel.SetActive(startActive);
            return panel;
        }

        private static GameObject EnsureSubObject(GameObject parent, string name)
        {
            Transform existing = parent.transform.Find(name);
            if (existing != null) return existing.gameObject;
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent.transform, false);
            obj.AddComponent<RectTransform>();
            obj.AddComponent<Image>();
            return obj;
        }

        private static void EnsureDividerLine(GameObject parent, string name, Vector2 position, float width)
        {
            GameObject lineObj = EnsureSubObject(parent, name);
            RectTransform rt = lineObj.GetComponent<RectTransform>();
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(width, 2);
            Image img = lineObj.GetComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.4f);
        }

        private static GameObject EnsureUnifiedRetrofitOptionsPanel(Transform parent, string panelName, bool startActive)
        {
            GameObject panel = null;
            Transform existing = parent.Find(panelName);
            if (existing != null)
            {
                panel = existing.gameObject;
            }
            else
            {
                panel = new GameObject(panelName);
                panel.transform.SetParent(parent, false);
            }

            RectTransform rt = panel.GetComponent<RectTransform>();
            if (rt == null) rt = panel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            // 1. Left Navigation Card matching screenshot ("Retrofit options")
            Transform leftCardTransform = panel.transform.Find("LeftRetrofitNavCard");
            GameObject leftCardObj = (leftCardTransform != null) ? leftCardTransform.gameObject : new GameObject("LeftRetrofitNavCard");
            leftCardObj.transform.SetParent(panel.transform, false);

            RectTransform leftCardRT = leftCardObj.GetComponent<RectTransform>();
            if (leftCardRT == null) leftCardRT = leftCardObj.AddComponent<RectTransform>();
            leftCardRT.anchorMin = new Vector2(0.5f, 0.5f);
            leftCardRT.anchorMax = new Vector2(0.5f, 0.5f);
            leftCardRT.pivot = new Vector2(0.5f, 0.5f);
            leftCardRT.anchoredPosition = new Vector2(-320, 20);
            leftCardRT.sizeDelta = new Vector2(460, 560);

            Image leftCardBg = leftCardObj.GetComponent<Image>();
            if (leftCardBg == null) leftCardBg = leftCardObj.AddComponent<Image>();
            leftCardBg.color = new Color(0.05f, 0.05f, 0.05f, 1.0f); // Solid dark black card

            GetOrCreateText(leftCardObj, "TitleText", "Retrofit options", new Vector2(-110, 220), 22, FontStyles.Bold);
            EnsureDividerLine(leftCardObj, "Divider1", new Vector2(0, 180), 410);

            // Radio Button 1: Size
            GameObject sizeRadioObj = EnsureSubObject(leftCardObj, "SizeRadioBtn");
            RectTransform sizeRadioRT = sizeRadioObj.GetComponent<RectTransform>();
            sizeRadioRT.anchoredPosition = new Vector2(-110, 140);
            sizeRadioRT.sizeDelta = new Vector2(200, 30);

            Image sizeIcon = EnsureSubObject(sizeRadioObj, "Icon").GetComponent<Image>();
            sizeIcon.color = new Color(0.12f, 0.45f, 1.0f, 1.0f); // Blue radio icon
            RectTransform sizeIconRT = sizeIcon.GetComponent<RectTransform>();
            sizeIconRT.anchoredPosition = new Vector2(-80, 0);
            sizeIconRT.sizeDelta = new Vector2(20, 20);

            TextMeshProUGUI sizeTxt = GetOrCreateText(sizeRadioObj, "Text", "Size", new Vector2(-20, 0), 16, FontStyles.Bold);
            sizeTxt.alignment = TextAlignmentOptions.Left;
            if (sizeRadioObj.GetComponent<Button>() == null) sizeRadioObj.AddComponent<Button>();

            // Radio Button 2: Types of upgrade
            GameObject upgradeRadioObj = EnsureSubObject(leftCardObj, "UpgradeRadioBtn");
            RectTransform upgradeRadioRT = upgradeRadioObj.GetComponent<RectTransform>();
            upgradeRadioRT.anchoredPosition = new Vector2(-110, 95);
            upgradeRadioRT.sizeDelta = new Vector2(200, 30);

            Image upgradeIcon = EnsureSubObject(upgradeRadioObj, "Icon").GetComponent<Image>();
            upgradeIcon.color = Color.white; // White radio icon
            RectTransform upgradeIconRT = upgradeIcon.GetComponent<RectTransform>();
            upgradeIconRT.anchoredPosition = new Vector2(-80, 0);
            upgradeIconRT.sizeDelta = new Vector2(20, 20);

            TextMeshProUGUI upgradeTxt = GetOrCreateText(upgradeRadioObj, "Text", "Types of upgrade", new Vector2(-20, 0), 16, FontStyles.Bold);
            upgradeTxt.alignment = TextAlignmentOptions.Left;
            if (upgradeRadioObj.GetComponent<Button>() == null) upgradeRadioObj.AddComponent<Button>();

            // Radio Button 3: Treatment
            GameObject treatmentRadioObj = EnsureSubObject(leftCardObj, "TreatmentRadioBtn");
            RectTransform treatmentRadioRT = treatmentRadioObj.GetComponent<RectTransform>();
            treatmentRadioRT.anchoredPosition = new Vector2(-110, 50);
            treatmentRadioRT.sizeDelta = new Vector2(200, 30);

            Image treatmentIcon = EnsureSubObject(treatmentRadioObj, "Icon").GetComponent<Image>();
            treatmentIcon.color = Color.white; // White radio icon
            RectTransform treatmentIconRT = treatmentIcon.GetComponent<RectTransform>();
            treatmentIconRT.anchoredPosition = new Vector2(-80, 0);
            treatmentIconRT.sizeDelta = new Vector2(20, 20);

            TextMeshProUGUI treatmentTxt = GetOrCreateText(treatmentRadioObj, "Text", "Treatment", new Vector2(-20, 0), 16, FontStyles.Bold);
            treatmentTxt.alignment = TextAlignmentOptions.Left;
            if (treatmentRadioObj.GetComponent<Button>() == null) treatmentRadioObj.AddComponent<Button>();

            EnsureDividerLine(leftCardObj, "Divider2", new Vector2(0, 20), 410);

            // Notes / Product Specs Text Area
            string defaultNotes =
                "<b>Notes:</b>\n" +
                "• Three types of window available for selection.\n" +
                "• Curtain and blinder available for treatment selection.";

            TextMeshProUGUI notesTmp = GetOrCreateText(leftCardObj, "RetrofitNotesText", defaultNotes, new Vector2(-10, -50), 13, FontStyles.Normal);
            notesTmp.alignment = TextAlignmentOptions.Left;
            notesTmp.rectTransform.sizeDelta = new Vector2(400, 110);
#pragma warning disable CS0618
            notesTmp.enableWordWrapping = true;
#pragma warning restore CS0618

            EnsureDividerLine(leftCardObj, "Divider3", new Vector2(0, -135), 410);

            GetOrCreateText(leftCardObj, "FooterText", "Click next to find energy cost\nanalysis of selected option.", new Vector2(0, -170), 14, FontStyles.Bold);

            // Card Action Button ("Next")
            GameObject cardBtnObj = EnsureSubObject(leftCardObj, "CardActionButton");
            RectTransform cardBtnRT = cardBtnObj.GetComponent<RectTransform>();
            cardBtnRT.anchoredPosition = new Vector2(0, -225);
            cardBtnRT.sizeDelta = new Vector2(180, 45);

            Image cardBtnBg = cardBtnObj.GetComponent<Image>();
            cardBtnBg.color = new Color(0.10f, 0.15f, 0.85f, 1.0f);
            if (cardBtnObj.GetComponent<Button>() == null) cardBtnObj.AddComponent<Button>();
            GetOrCreateText(cardBtnObj, "ButtonText", "Next", Vector2.zero, 18, FontStyles.Bold);

            // 2. Right Sub-Card 1: Enter Size (Breadth & Height Input)
            GameObject sizeCardObj = EnsureSubObject(panel, "SizeSubCard");
            RectTransform sizeCardRT = sizeCardObj.GetComponent<RectTransform>();
            sizeCardRT.anchorMin = new Vector2(0.5f, 0.5f);
            sizeCardRT.anchorMax = new Vector2(0.5f, 0.5f);
            sizeCardRT.pivot = new Vector2(0.5f, 0.5f);
            sizeCardRT.anchoredPosition = new Vector2(120, 20);
            sizeCardRT.sizeDelta = new Vector2(320, 420);

            Image sizeCardBg = sizeCardObj.GetComponent<Image>();
            sizeCardBg.color = new Color(0.05f, 0.05f, 0.05f, 1.0f); // Solid dark black card

            GetOrCreateText(sizeCardObj, "TitleText", "Enter size", new Vector2(-60, 160), 20, FontStyles.Bold);
            EnsureDividerLine(sizeCardObj, "Divider1", new Vector2(0, 125), 280);

            // Breadth Input Field
            TextMeshProUGUI bLabel = GetOrCreateText(sizeCardObj, "BreadthLabel", "Breadth", new Vector2(-80, 85), 15, FontStyles.Bold);
            bLabel.alignment = TextAlignmentOptions.Left;

            GameObject bInputObj = EnsureSubObject(sizeCardObj, "BreadthInputField");
            RectTransform bInputRT = bInputObj.GetComponent<RectTransform>();
            bInputRT.anchoredPosition = new Vector2(0, 45);
            bInputRT.sizeDelta = new Vector2(260, 40);

            Image bInputBg = bInputObj.GetComponent<Image>();
            bInputBg.color = new Color(0.55f, 0.55f, 0.58f, 1.0f);
            TMP_InputField bField = bInputObj.GetComponent<TMP_InputField>();
            if (bField == null) bField = bInputObj.AddComponent<TMP_InputField>();
            TextMeshProUGUI bText = GetOrCreateText(bInputObj, "Text", "", Vector2.zero, 16, FontStyles.Normal);
            bText.color = Color.black;
            bText.alignment = TextAlignmentOptions.Center;
            bField.textComponent = bText;

            // Height Input Field
            TextMeshProUGUI hLabel = GetOrCreateText(sizeCardObj, "HeightLabel", "Height", new Vector2(-80, 0), 15, FontStyles.Bold);
            hLabel.alignment = TextAlignmentOptions.Left;

            GameObject hInputObj = EnsureSubObject(sizeCardObj, "HeightInputField");
            RectTransform hInputRT = hInputObj.GetComponent<RectTransform>();
            hInputRT.anchoredPosition = new Vector2(0, -40);
            hInputRT.sizeDelta = new Vector2(260, 40);

            Image hInputBg = hInputObj.GetComponent<Image>();
            hInputBg.color = new Color(0.55f, 0.55f, 0.58f, 1.0f);
            TMP_InputField hField = hInputObj.GetComponent<TMP_InputField>();
            if (hField == null) hField = hInputObj.AddComponent<TMP_InputField>();
            TextMeshProUGUI hText = GetOrCreateText(hInputObj, "Text", "", Vector2.zero, 16, FontStyles.Normal);
            hText.color = Color.black;
            hText.alignment = TextAlignmentOptions.Center;
            hField.textComponent = hText;

            // Enter Button
            GameObject enterBtnObj = EnsureSubObject(sizeCardObj, "EnterButton");
            RectTransform enterBtnRT = enterBtnObj.GetComponent<RectTransform>();
            enterBtnRT.anchoredPosition = new Vector2(0, -120);
            enterBtnRT.sizeDelta = new Vector2(160, 45);

            Image enterBtnBg = enterBtnObj.GetComponent<Image>();
            enterBtnBg.color = new Color(0.12f, 0.45f, 1.0f, 1.0f);
            if (enterBtnObj.GetComponent<Button>() == null) enterBtnObj.AddComponent<Button>();
            GetOrCreateText(enterBtnObj, "ButtonText", "Enter", Vector2.zero, 18, FontStyles.Bold);

            // 3. Right Sub-Card 2: Window Upgrade Options (Carousel)
            GameObject upgCardObj = EnsureSubObject(panel, "UpgradeSubCard");
            RectTransform upgCardRT = upgCardObj.GetComponent<RectTransform>();
            upgCardRT.anchorMin = new Vector2(0.5f, 0.5f);
            upgCardRT.anchorMax = new Vector2(0.5f, 0.5f);
            upgCardRT.pivot = new Vector2(0.5f, 0.5f);
            upgCardRT.anchoredPosition = new Vector2(120, 20);
            upgCardRT.sizeDelta = new Vector2(340, 540);

            Image upgCardBg = upgCardObj.GetComponent<Image>();
            upgCardBg.color = new Color(0.05f, 0.05f, 0.05f, 1.0f); // Solid dark black card

            GetOrCreateText(upgCardObj, "TitleText", "Window upgrade\noptions", new Vector2(0, 210), 20, FontStyles.Bold);
            EnsureDividerLine(upgCardObj, "Divider1", new Vector2(0, 165), 300);

            // Image Preview Frame
            GameObject upgFrameObj = EnsureSubObject(upgCardObj, "ImageFrame");
            RectTransform upgFrameRT = upgFrameObj.GetComponent<RectTransform>();
            upgFrameRT.anchoredPosition = new Vector2(0, 30);
            upgFrameRT.sizeDelta = new Vector2(220, 220);
            Image upgFrameBg = upgFrameObj.GetComponent<Image>();
            upgFrameBg.color = new Color(0.9f, 0.9f, 0.9f, 1.0f);

            // Carousel Controls (Prev Arrow, 3 Dot Indicators, Next Arrow)
            GameObject upgControlsObj = EnsureSubObject(upgCardObj, "CarouselControls");
            RectTransform upgControlsRT = upgControlsObj.GetComponent<RectTransform>();
            upgControlsRT.anchoredPosition = new Vector2(0, -110);
            upgControlsRT.sizeDelta = new Vector2(260, 40);

            GameObject upgPrevBtn = EnsureSubObject(upgControlsObj, "PrevBtn");
            RectTransform upgPrevRT = upgPrevBtn.GetComponent<RectTransform>();
            upgPrevRT.anchoredPosition = new Vector2(-90, 0);
            upgPrevRT.sizeDelta = new Vector2(30, 30);
            if (upgPrevBtn.GetComponent<Button>() == null) upgPrevBtn.AddComponent<Button>();
            GetOrCreateText(upgPrevBtn, "Arrow", "◀", Vector2.zero, 18, FontStyles.Bold);

            GameObject upgNextBtn = EnsureSubObject(upgControlsObj, "NextBtn");
            RectTransform upgNextRT = upgNextBtn.GetComponent<RectTransform>();
            upgNextRT.anchoredPosition = new Vector2(90, 0);
            upgNextRT.sizeDelta = new Vector2(30, 30);
            if (upgNextBtn.GetComponent<Button>() == null) upgNextBtn.AddComponent<Button>();
            GetOrCreateText(upgNextBtn, "Arrow", "▶", Vector2.zero, 18, FontStyles.Bold);

            // 3 Dot Indicators
            for (int i = 0; i < 3; i++)
            {
                GameObject dot = EnsureSubObject(upgControlsObj, "Dot_" + i);
                Image dotImg = dot.GetComponent<Image>();
                dotImg.color = (i == 1) ? new Color(0.12f, 0.45f, 1.0f, 1.0f) : Color.white;
                RectTransform dotRT = dot.GetComponent<RectTransform>();
                dotRT.anchoredPosition = new Vector2(-30 + (i * 30), 0);
                dotRT.sizeDelta = new Vector2(16, 16);
            }

            EnsureDividerLine(upgCardObj, "Divider2", new Vector2(0, -150), 300);

            // Select Button
            GameObject upgSelectBtn = EnsureSubObject(upgCardObj, "SelectButton");
            RectTransform upgSelectRT = upgSelectBtn.GetComponent<RectTransform>();
            upgSelectRT.anchoredPosition = new Vector2(0, -200);
            upgSelectRT.sizeDelta = new Vector2(160, 45);
            Image upgSelectBg = upgSelectBtn.GetComponent<Image>();
            upgSelectBg.color = new Color(0.12f, 0.45f, 1.0f, 1.0f);
            if (upgSelectBtn.GetComponent<Button>() == null) upgSelectBtn.AddComponent<Button>();
            GetOrCreateText(upgSelectBtn, "ButtonText", "Select", Vector2.zero, 18, FontStyles.Bold);

            // 4. Right Sub-Card 3: Window Treatment Options (Carousel)
            GameObject trtCardObj = EnsureSubObject(panel, "TreatmentSubCard");
            RectTransform trtCardRT = trtCardObj.GetComponent<RectTransform>();
            trtCardRT.anchorMin = new Vector2(0.5f, 0.5f);
            trtCardRT.anchorMax = new Vector2(0.5f, 0.5f);
            trtCardRT.pivot = new Vector2(0.5f, 0.5f);
            trtCardRT.anchoredPosition = new Vector2(120, 20);
            trtCardRT.sizeDelta = new Vector2(340, 540);

            Image trtCardBg = trtCardObj.GetComponent<Image>();
            trtCardBg.color = new Color(0.05f, 0.05f, 0.05f, 1.0f); // Solid dark black card

            GetOrCreateText(trtCardObj, "TitleText", "Window treatment\noptions", new Vector2(0, 210), 20, FontStyles.Bold);
            EnsureDividerLine(trtCardObj, "Divider1", new Vector2(0, 165), 300);

            // Image Preview Frame
            GameObject trtFrameObj = EnsureSubObject(trtCardObj, "ImageFrame");
            RectTransform trtFrameRT = trtFrameObj.GetComponent<RectTransform>();
            trtFrameRT.anchoredPosition = new Vector2(0, 30);
            trtFrameRT.sizeDelta = new Vector2(220, 220);
            Image trtFrameBg = trtFrameObj.GetComponent<Image>();
            trtFrameBg.color = new Color(0.9f, 0.9f, 0.9f, 1.0f);

            // Carousel Controls (Prev Arrow, 2 Dot Indicators, Next Arrow)
            GameObject trtControlsObj = EnsureSubObject(trtCardObj, "CarouselControls");
            RectTransform trtControlsRT = trtControlsObj.GetComponent<RectTransform>();
            trtControlsRT.anchoredPosition = new Vector2(0, -110);
            trtControlsRT.sizeDelta = new Vector2(260, 40);

            GameObject trtPrevBtn = EnsureSubObject(trtControlsObj, "PrevBtn");
            RectTransform trtPrevRT = trtPrevBtn.GetComponent<RectTransform>();
            trtPrevRT.anchoredPosition = new Vector2(-90, 0);
            trtPrevRT.sizeDelta = new Vector2(30, 30);
            if (trtPrevBtn.GetComponent<Button>() == null) trtPrevBtn.AddComponent<Button>();
            GetOrCreateText(trtPrevBtn, "Arrow", "◀", Vector2.zero, 18, FontStyles.Bold);

            GameObject trtNextBtn = EnsureSubObject(trtControlsObj, "NextBtn");
            RectTransform trtNextRT = trtNextBtn.GetComponent<RectTransform>();
            trtNextRT.anchoredPosition = new Vector2(90, 0);
            trtNextRT.sizeDelta = new Vector2(30, 30);
            if (trtNextBtn.GetComponent<Button>() == null) trtNextBtn.AddComponent<Button>();
            GetOrCreateText(trtNextBtn, "Arrow", "▶", Vector2.zero, 18, FontStyles.Bold);

            // 2 Dot Indicators
            for (int i = 0; i < 2; i++)
            {
                GameObject dot = EnsureSubObject(trtControlsObj, "Dot_" + i);
                Image dotImg = dot.GetComponent<Image>();
                dotImg.color = (i == 0) ? new Color(0.12f, 0.45f, 1.0f, 1.0f) : Color.white;
                RectTransform dotRT = dot.GetComponent<RectTransform>();
                dotRT.anchoredPosition = new Vector2(-15 + (i * 30), 0);
                dotRT.sizeDelta = new Vector2(16, 16);
            }

            EnsureDividerLine(trtCardObj, "Divider2", new Vector2(0, -150), 300);

            // Select Button
            GameObject trtSelectBtn = EnsureSubObject(trtCardObj, "SelectButton");
            RectTransform trtSelectRT = trtSelectBtn.GetComponent<RectTransform>();
            trtSelectRT.anchoredPosition = new Vector2(0, -200);
            trtSelectRT.sizeDelta = new Vector2(160, 45);
            Image trtSelectBg = trtSelectBtn.GetComponent<Image>();
            trtSelectBg.color = new Color(0.12f, 0.45f, 1.0f, 1.0f);
            if (trtSelectBtn.GetComponent<Button>() == null) trtSelectBtn.AddComponent<Button>();
            GetOrCreateText(trtSelectBtn, "ButtonText", "Select", Vector2.zero, 18, FontStyles.Bold);

            // Set initial sub-panel visibility
            sizeCardObj.SetActive(true);
            upgCardObj.SetActive(false);
            trtCardObj.SetActive(false);

            panel.SetActive(startActive);
            return panel;
        }

        private static GameObject EnsureRetrofittedAnalysisPanel(Transform parent, string panelName, bool startActive)
        {
            GameObject panel = null;
            Transform existing = parent.Find(panelName);
            if (existing != null)
            {
                panel = existing.gameObject;
            }
            else
            {
                panel = new GameObject(panelName);
                panel.transform.SetParent(parent, false);
            }

            RectTransform rt = panel.GetComponent<RectTransform>();
            if (rt == null) rt = panel.AddComponent<RectTransform>();

            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero; // Transparent overlay canvas

            // 1. Left Card Container (dark rounded rectangle matching screenshot)
            Transform cardTransform = panel.transform.Find("LeftRetrofittedCard");
            GameObject cardObj = (cardTransform != null) ? cardTransform.gameObject : new GameObject("LeftRetrofittedCard");
            cardObj.transform.SetParent(panel.transform, false);

            RectTransform cardRT = cardObj.GetComponent<RectTransform>();
            if (cardRT == null) cardRT = cardObj.AddComponent<RectTransform>();
            cardRT.anchorMin = new Vector2(0.5f, 0.5f);
            cardRT.anchorMax = new Vector2(0.5f, 0.5f);
            cardRT.pivot = new Vector2(0.5f, 0.5f);
            cardRT.anchoredPosition = new Vector2(-320, 20); // Left side
            cardRT.sizeDelta = new Vector2(460, 560);

            Image cardBg = cardObj.GetComponent<Image>();
            if (cardBg == null) cardBg = cardObj.AddComponent<Image>();
            cardBg.color = new Color(0.05f, 0.05f, 0.05f, 1.0f); // Solid dark black card

            // Header Title: "Retrofitted window energy cost analysis"
            GetOrCreateText(cardObj, "TitleText", "Retrofitted window\nenergy cost analysis", new Vector2(0, 220), 22, FontStyles.Bold);

            // Divider Line 1
            EnsureDividerLine(cardObj, "Divider1", new Vector2(0, 165), 410);

            // Season Selector Label: "Select season"
            TextMeshProUGUI seasonLabel = GetOrCreateText(cardObj, "SelectSeasonLabel", "Select season", new Vector2(-120, 140), 16, FontStyles.Bold);
            seasonLabel.alignment = TextAlignmentOptions.Left;

            // Summer Radio Button
            GameObject summerBtnObj = EnsureSubObject(cardObj, "SummerRadioBtn");
            RectTransform summerRT = summerBtnObj.GetComponent<RectTransform>();
            summerRT.anchoredPosition = new Vector2(-110, 105);
            summerRT.sizeDelta = new Vector2(130, 30);

            Image summerIcon = EnsureSubObject(summerBtnObj, "Icon").GetComponent<Image>();
            summerIcon.color = new Color(0.12f, 0.45f, 1.0f, 1.0f); // Blue radio circle
            RectTransform summerIconRT = summerIcon.GetComponent<RectTransform>();
            summerIconRT.anchoredPosition = new Vector2(-45, 0);
            summerIconRT.sizeDelta = new Vector2(20, 20);

            TextMeshProUGUI summerText = GetOrCreateText(summerBtnObj, "Text", "Summer", new Vector2(15, 0), 16, FontStyles.Bold);
            summerText.alignment = TextAlignmentOptions.Left;
            if (summerBtnObj.GetComponent<Button>() == null) summerBtnObj.AddComponent<Button>();

            // Winter Radio Button
            GameObject winterBtnObj = EnsureSubObject(cardObj, "WinterRadioBtn");
            RectTransform winterRT = winterBtnObj.GetComponent<RectTransform>();
            winterRT.anchoredPosition = new Vector2(40, 105);
            winterRT.sizeDelta = new Vector2(130, 30);

            Image winterIcon = EnsureSubObject(winterBtnObj, "Icon").GetComponent<Image>();
            winterIcon.color = Color.white; // White radio circle when unselected
            RectTransform winterIconRT = winterIcon.GetComponent<RectTransform>();
            winterIconRT.anchoredPosition = new Vector2(-45, 0);
            winterIconRT.sizeDelta = new Vector2(20, 20);

            TextMeshProUGUI winterText = GetOrCreateText(winterBtnObj, "Text", "Winter", new Vector2(15, 0), 16, FontStyles.Bold);
            winterText.alignment = TextAlignmentOptions.Left;
            if (winterBtnObj.GetComponent<Button>() == null) winterBtnObj.AddComponent<Button>();

            // Energy Cost Texts
            TextMeshProUGUI hourText = GetOrCreateText(cardObj, "RetroPerHourText", "Energy cost per hour: $ 5.00", new Vector2(-20, 65), 16, FontStyles.Bold);
            hourText.alignment = TextAlignmentOptions.Left;
            hourText.rectTransform.sizeDelta = new Vector2(400, 30);

            TextMeshProUGUI dayText = GetOrCreateText(cardObj, "RetroPerDayText", "Energy cost per day: $ 120.00", new Vector2(-20, 30), 16, FontStyles.Bold);
            dayText.alignment = TextAlignmentOptions.Left;
            dayText.rectTransform.sizeDelta = new Vector2(400, 30);

            TextMeshProUGUI monthText = GetOrCreateText(cardObj, "RetroPerMonthText", "Energy cost per month: $ 3600.00", new Vector2(-20, -5), 16, FontStyles.Bold);
            monthText.alignment = TextAlignmentOptions.Left;
            monthText.rectTransform.sizeDelta = new Vector2(400, 30);

            // Yearly Trend Label & Bar Chart Icon
            TextMeshProUGUI trendLabel = GetOrCreateText(cardObj, "YearlyTrendLabel", "Yearly trend:", new Vector2(-120, -45), 16, FontStyles.Bold);
            trendLabel.alignment = TextAlignmentOptions.Left;

            GameObject chartObj = EnsureSubObject(cardObj, "BarChartIcon");
            RectTransform chartRT = chartObj.GetComponent<RectTransform>();
            chartRT.anchoredPosition = new Vector2(20, -85);
            chartRT.sizeDelta = new Vector2(120, 80);

            // Build 5 vertical bars matching screenshot chart icon
            int[] barHeights = new int[] { 35, 25, 45, 55, 70 };
            for (int i = 0; i < 5; i++)
            {
                GameObject bar = EnsureSubObject(chartObj, "Bar_" + i);
                Image barImg = bar.GetComponent<Image>();
                barImg.color = Color.white;
                RectTransform barRT = bar.GetComponent<RectTransform>();
                barRT.anchoredPosition = new Vector2(-40 + (i * 20), -40 + (barHeights[i] / 2));
                barRT.sizeDelta = new Vector2(12, barHeights[i]);
            }

            // Divider Line 2
            EnsureDividerLine(cardObj, "Divider2", new Vector2(0, -145), 410);

            // Footer Notice
            GetOrCreateText(cardObj, "FooterText", "Click next to see comparative analysis.", new Vector2(0, -175), 14, FontStyles.Bold);

            // Card Action Button ("Next")
            GameObject cardBtnObj = EnsureSubObject(cardObj, "CardActionButton");
            RectTransform cardBtnRT = cardBtnObj.GetComponent<RectTransform>();
            cardBtnRT.anchoredPosition = new Vector2(0, -225);
            cardBtnRT.sizeDelta = new Vector2(180, 45);

            Image cardBtnBg = cardBtnObj.GetComponent<Image>();
            cardBtnBg.color = new Color(0.10f, 0.15f, 0.85f, 1.0f);
            if (cardBtnObj.GetComponent<Button>() == null) cardBtnObj.AddComponent<Button>();
            GetOrCreateText(cardBtnObj, "ButtonText", "Next", Vector2.zero, 18, FontStyles.Bold);

            // Bottom Center Button ("Next")
            GameObject bottomBtnObj = EnsureSubObject(panel, "ActionButton");
            RectTransform bottomBtnRT = bottomBtnObj.GetComponent<RectTransform>();
            bottomBtnRT.anchorMin = new Vector2(0.5f, 0.5f);
            bottomBtnRT.anchorMax = new Vector2(0.5f, 0.5f);
            bottomBtnRT.pivot = new Vector2(0.5f, 0.5f);
            bottomBtnRT.anchoredPosition = new Vector2(0, -190);
            bottomBtnRT.sizeDelta = new Vector2(200, 50);

            Image bottomBtnBg = bottomBtnObj.GetComponent<Image>();
            bottomBtnBg.color = new Color(0.10f, 0.15f, 0.85f, 1.0f);
            if (bottomBtnObj.GetComponent<Button>() == null) bottomBtnObj.AddComponent<Button>();
            GetOrCreateText(bottomBtnObj, "ButtonText", "Next", Vector2.zero, 18, FontStyles.Bold);

            panel.SetActive(startActive);
            return panel;
        }

        private static GameObject EnsureComparisonPanel(Transform parent, string panelName, bool startActive)
        {
            GameObject panel = null;
            Transform existing = parent.Find(panelName);
            if (existing != null)
            {
                panel = existing.gameObject;
            }
            else
            {
                panel = new GameObject(panelName);
                panel.transform.SetParent(parent, false);
            }

            RectTransform rt = panel.GetComponent<RectTransform>();
            if (rt == null) rt = panel.AddComponent<RectTransform>();

            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero; // Transparent overlay canvas

            // 1. Left Card Container matching screenshot ("Comparative analysis")
            Transform cardTransform = panel.transform.Find("LeftComparisonCard");
            GameObject cardObj = (cardTransform != null) ? cardTransform.gameObject : new GameObject("LeftComparisonCard");
            cardObj.transform.SetParent(panel.transform, false);

            RectTransform cardRT = cardObj.GetComponent<RectTransform>();
            if (cardRT == null) cardRT = cardObj.AddComponent<RectTransform>();
            cardRT.anchorMin = new Vector2(0.5f, 0.5f);
            cardRT.anchorMax = new Vector2(0.5f, 0.5f);
            cardRT.pivot = new Vector2(0.5f, 0.5f);
            cardRT.anchoredPosition = new Vector2(-320, 20); // Left side
            cardRT.sizeDelta = new Vector2(460, 560);

            Image cardBg = cardObj.GetComponent<Image>();
            if (cardBg == null) cardBg = cardObj.AddComponent<Image>();
            cardBg.color = new Color(0.05f, 0.05f, 0.05f, 1.0f); // Solid dark black card

            // Header Title: "Comparative analysis" (Exact title requested!)
            GetOrCreateText(cardObj, "TitleText", "Comparative analysis", new Vector2(0, 220), 22, FontStyles.Bold);

            // Divider Line 1
            EnsureDividerLine(cardObj, "Divider1", new Vector2(0, 180), 410);

            // Season Selector Label: "Select season"
            TextMeshProUGUI seasonLabel = GetOrCreateText(cardObj, "SelectSeasonLabel", "Select season", new Vector2(-120, 150), 16, FontStyles.Bold);
            seasonLabel.alignment = TextAlignmentOptions.Left;

            // Summer Radio Button
            GameObject summerBtnObj = EnsureSubObject(cardObj, "SummerRadioBtn");
            RectTransform summerRT = summerBtnObj.GetComponent<RectTransform>();
            summerRT.anchoredPosition = new Vector2(-110, 115);
            summerRT.sizeDelta = new Vector2(130, 30);

            Image summerIcon = EnsureSubObject(summerBtnObj, "Icon").GetComponent<Image>();
            summerIcon.color = new Color(0.12f, 0.45f, 1.0f, 1.0f); // Blue radio circle
            RectTransform summerIconRT = summerIcon.GetComponent<RectTransform>();
            summerIconRT.anchoredPosition = new Vector2(-45, 0);
            summerIconRT.sizeDelta = new Vector2(20, 20);

            TextMeshProUGUI summerText = GetOrCreateText(summerBtnObj, "Text", "Summer", new Vector2(15, 0), 16, FontStyles.Bold);
            summerText.alignment = TextAlignmentOptions.Left;
            if (summerBtnObj.GetComponent<Button>() == null) summerBtnObj.AddComponent<Button>();

            // Winter Radio Button
            GameObject winterBtnObj = EnsureSubObject(cardObj, "WinterRadioBtn");
            RectTransform winterRT = winterBtnObj.GetComponent<RectTransform>();
            winterRT.anchoredPosition = new Vector2(40, 115);
            winterRT.sizeDelta = new Vector2(130, 30);

            Image winterIcon = EnsureSubObject(winterBtnObj, "Icon").GetComponent<Image>();
            winterIcon.color = Color.white; // White radio circle when unselected
            RectTransform winterIconRT = winterIcon.GetComponent<RectTransform>();
            winterIconRT.anchoredPosition = new Vector2(-45, 0);
            winterIconRT.sizeDelta = new Vector2(20, 20);

            TextMeshProUGUI winterText = GetOrCreateText(winterBtnObj, "Text", "Winter", new Vector2(15, 0), 16, FontStyles.Bold);
            winterText.alignment = TextAlignmentOptions.Left;
            if (winterBtnObj.GetComponent<Button>() == null) winterBtnObj.AddComponent<Button>();

            // 2. Comparison Matrix Table Grid (Matching Screenshot)
            // Table Header: Energy cost | Current Window | Retrofitted Window
            GetOrCreateText(cardObj, "HeaderCol0", "Energy\ncost", new Vector2(-135, 60), 14, FontStyles.Bold).alignment = TextAlignmentOptions.Left;
            GetOrCreateText(cardObj, "HeaderCol1", "Current\nWindow", new Vector2(-20, 60), 14, FontStyles.Bold).alignment = TextAlignmentOptions.Left;
            GetOrCreateText(cardObj, "HeaderCol2", "Retrofitted\nWindow", new Vector2(95, 60), 14, FontStyles.Bold).alignment = TextAlignmentOptions.Left;

            EnsureDividerLine(cardObj, "GridLineHoriz1", new Vector2(0, 30), 410);

            // Row 1: Per hour | $ 10.00 | $ 5.00
            GetOrCreateText(cardObj, "Row1Label", "Per hour", new Vector2(-135, 5), 14, FontStyles.Normal).alignment = TextAlignmentOptions.Left;
            GetOrCreateText(cardObj, "CompCurrentHour", "$ 10.00", new Vector2(-20, 5), 14, FontStyles.Normal).alignment = TextAlignmentOptions.Left;
            GetOrCreateText(cardObj, "CompRetroHour", "$ 5.00", new Vector2(95, 5), 14, FontStyles.Normal).alignment = TextAlignmentOptions.Left;

            EnsureDividerLine(cardObj, "GridLineHoriz2", new Vector2(0, -15), 410);

            // Row 2: Per day | $ 240.00 | $ 120.00
            GetOrCreateText(cardObj, "Row2Label", "Per day", new Vector2(-135, -40), 14, FontStyles.Normal).alignment = TextAlignmentOptions.Left;
            GetOrCreateText(cardObj, "CompCurrentDay", "$ 240.00", new Vector2(-20, -40), 14, FontStyles.Normal).alignment = TextAlignmentOptions.Left;
            GetOrCreateText(cardObj, "CompRetroDay", "$ 120.00", new Vector2(95, -40), 14, FontStyles.Normal).alignment = TextAlignmentOptions.Left;

            EnsureDividerLine(cardObj, "GridLineHoriz3", new Vector2(0, -60), 410);

            // Row 3: Per month | $ 7200.00 | $ 3600.00
            GetOrCreateText(cardObj, "Row3Label", "Per month", new Vector2(-135, -85), 14, FontStyles.Normal).alignment = TextAlignmentOptions.Left;
            GetOrCreateText(cardObj, "CompCurrentMonth", "$ 7200.00", new Vector2(-20, -85), 14, FontStyles.Normal).alignment = TextAlignmentOptions.Left;
            GetOrCreateText(cardObj, "CompRetroMonth", "$ 3600.00", new Vector2(95, -85), 14, FontStyles.Normal).alignment = TextAlignmentOptions.Left;

            EnsureDividerLine(cardObj, "GridLineHoriz4", new Vector2(0, -110), 410);

            // Row 4: Yearly trend | Bar Chart Icon 1 | Bar Chart Icon 2
            GetOrCreateText(cardObj, "Row4Label", "Yearly\ntrend", new Vector2(-135, -140), 14, FontStyles.Normal).alignment = TextAlignmentOptions.Left;

            // Bar Chart Graphic 1
            GameObject chartObj1 = EnsureSubObject(cardObj, "BarChartIcon1");
            RectTransform chartRT1 = chartObj1.GetComponent<RectTransform>();
            chartRT1.anchoredPosition = new Vector2(-20, -140);
            chartRT1.sizeDelta = new Vector2(60, 45);
            int[] heights = new int[] { 20, 15, 25, 30, 40 };
            for (int i = 0; i < 5; i++)
            {
                GameObject bar = EnsureSubObject(chartObj1, "Bar_" + i);
                Image barImg = bar.GetComponent<Image>();
                barImg.color = Color.white;
                RectTransform barRT = bar.GetComponent<RectTransform>();
                barRT.anchoredPosition = new Vector2(-20 + (i * 10), -20 + (heights[i] / 2));
                barRT.sizeDelta = new Vector2(6, heights[i]);
            }

            // Bar Chart Graphic 2
            GameObject chartObj2 = EnsureSubObject(cardObj, "BarChartIcon2");
            RectTransform chartRT2 = chartObj2.GetComponent<RectTransform>();
            chartRT2.anchoredPosition = new Vector2(95, -140);
            chartRT2.sizeDelta = new Vector2(60, 45);
            for (int i = 0; i < 5; i++)
            {
                GameObject bar = EnsureSubObject(chartObj2, "Bar_" + i);
                Image barImg = bar.GetComponent<Image>();
                barImg.color = Color.white;
                RectTransform barRT = bar.GetComponent<RectTransform>();
                barRT.anchoredPosition = new Vector2(-20 + (i * 10), -20 + (heights[i] / 2));
                barRT.sizeDelta = new Vector2(6, heights[i]);
            }

            EnsureDividerLine(cardObj, "Divider2", new Vector2(0, -175), 410);

            // Bottom Action Buttons: Left ("Other retrofit options") & Right ("End")
            GameObject otherBtnObj = EnsureSubObject(cardObj, "OtherRetrofitButton");
            RectTransform otherBtnRT = otherBtnObj.GetComponent<RectTransform>();
            otherBtnRT.anchoredPosition = new Vector2(-105, -220);
            otherBtnRT.sizeDelta = new Vector2(180, 45);
            Image otherBtnBg = otherBtnObj.GetComponent<Image>();
            otherBtnBg.color = new Color(0.10f, 0.15f, 0.85f, 1.0f);
            if (otherBtnObj.GetComponent<Button>() == null) otherBtnObj.AddComponent<Button>();
            GetOrCreateText(otherBtnObj, "ButtonText", "Other retrofit\noptions", Vector2.zero, 13, FontStyles.Bold);

            GameObject endBtnObj = EnsureSubObject(cardObj, "EndButton");
            RectTransform endBtnRT = endBtnObj.GetComponent<RectTransform>();
            endBtnRT.anchoredPosition = new Vector2(95, -220);
            endBtnRT.sizeDelta = new Vector2(160, 45);
            Image endBtnBg = endBtnObj.GetComponent<Image>();
            endBtnBg.color = new Color(0.10f, 0.15f, 0.85f, 1.0f);
            if (endBtnObj.GetComponent<Button>() == null) endBtnObj.AddComponent<Button>();
            GetOrCreateText(endBtnObj, "ButtonText", "End", Vector2.zero, 18, FontStyles.Bold);

            panel.SetActive(startActive);
            return panel;
        }

        private static GameObject EnsurePanel(Transform parent, string panelName, string title, string description, string buttonText, bool startActive)
        {
            GameObject panel = null;
            Transform existing = parent.Find(panelName);
            if (existing != null)
            {
                panel = existing.gameObject;
            }
            else
            {
                panel = new GameObject(panelName);
                panel.transform.SetParent(parent, false);
            }

            RectTransform rt = panel.GetComponent<RectTransform>();
            if (rt == null) rt = panel.AddComponent<RectTransform>();

            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(860, 500); // Dark panel card box

            Image bg = panel.GetComponent<Image>();
            if (bg == null) bg = panel.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.05f, 0.05f, 1.0f); // Solid dark black card

            // Title Text - Positioned inside top portion of box
            GetOrCreateText(panel, "TitleText", title, new Vector2(0, 150), 26, FontStyles.Bold);

            // Subtitle / Description Text - Positioned inside center portion of box
            GetOrCreateText(panel, "DescriptionText", description, new Vector2(0, 30), 18, FontStyles.Normal);

            // Action Button - Positioned inside bottom portion of box
            Transform btnTransform = panel.transform.Find("ActionButton");
            GameObject btnObj = null;
            if (btnTransform != null)
            {
                btnObj = btnTransform.gameObject;
            }
            else
            {
                btnObj = new GameObject("ActionButton");
                btnObj.transform.SetParent(panel.transform, false);
            }

            RectTransform btnRT = btnObj.GetComponent<RectTransform>();
            if (btnRT == null) btnRT = btnObj.AddComponent<RectTransform>();
            btnRT.anchoredPosition = new Vector2(0, -140);
            btnRT.sizeDelta = new Vector2(280, 55);

            Image btnBg = btnObj.GetComponent<Image>();
            if (btnBg == null) btnBg = btnObj.AddComponent<Image>();
            btnBg.color = new Color(0.15f, 0.55f, 0.95f, 1.0f); // Vibrant blue button

            Button btn = btnObj.GetComponent<Button>();
            if (btn == null) btn = btnObj.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = new Color(0.25f, 0.65f, 1.0f, 1.0f);
            btn.colors = cb;

            GetOrCreateText(btnObj, "ButtonText", buttonText, Vector2.zero, 18, FontStyles.Bold);

            panel.SetActive(startActive);
            return panel;
        }

        private static TextMeshProUGUI GetOrCreateText(GameObject parent, string name, string defaultContent, Vector2 position = default, float fontSize = 20, FontStyles style = FontStyles.Normal)
        {
            TextMeshProUGUI tmp = null;
            Transform existing = parent.transform.Find(name);
            if (existing != null)
            {
                tmp = existing.GetComponent<TextMeshProUGUI>();
            }

            if (tmp == null)
            {
                GameObject textObj = new GameObject(name);
                textObj.transform.SetParent(parent.transform, false);
                tmp = textObj.AddComponent<TextMeshProUGUI>();
            }

            RectTransform rt = tmp.GetComponent<RectTransform>();
            if (rt == null) rt = tmp.gameObject.AddComponent<RectTransform>();
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(780, 100);

            tmp.text = defaultContent;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.Center;
#pragma warning disable CS0618
            tmp.enableWordWrapping = true;
#pragma warning restore CS0618
            tmp.color = Color.white;

            return tmp;
        }

        private static void SetupButtonEvent(GameObject panel, UnityEngine.Events.UnityAction action)
        {
            if (panel == null) return;
            Button[] btns = panel.GetComponentsInChildren<Button>(true);
            foreach (Button btn in btns)
            {
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(action);
                }
            }
        }

        private static void EnsureGlobalMenuOverlay(Transform parent, ARAppFlowManager flowManager)
        {
            // 1. Global Hamburger Circular Button at bottom right corner (matching screenshot)
            GameObject hamburgerObj = EnsureSubObject(parent.gameObject, "GlobalHamburgerButton");
            RectTransform hamRT = hamburgerObj.GetComponent<RectTransform>();
            hamRT.anchorMin = new Vector2(0.5f, 0.5f);
            hamRT.anchorMax = new Vector2(0.5f, 0.5f);
            hamRT.pivot = new Vector2(0.5f, 0.5f);
            hamRT.anchoredPosition = new Vector2(400, -240); // Bottom Right
            hamRT.sizeDelta = new Vector2(70, 70);

            Image hamBg = hamburgerObj.GetComponent<Image>();
            hamBg.color = new Color(0.05f, 0.05f, 0.05f, 1.0f);

            Button hamBtn = hamburgerObj.GetComponent<Button>();
            if (hamBtn == null) hamBtn = hamburgerObj.AddComponent<Button>();
            hamBtn.onClick.RemoveAllListeners();
            hamBtn.onClick.AddListener(() => flowManager.ToggleGlobalMenuPopup());

            // Remove legacy IconText child if present from earlier generation
            Transform oldIcon = hamburgerObj.transform.Find("IconText");
            if (oldIcon != null) Object.DestroyImmediate(oldIcon.gameObject);

            // Create 3 procedural white horizontal bars for hamburger icon (matching screenshot)
            for (int i = 0; i < 3; i++)
            {
                GameObject bar = EnsureSubObject(hamburgerObj, "HamBar_" + i);
                Image barImg = bar.GetComponent<Image>();
                barImg.color = Color.white;
                RectTransform barRT = bar.GetComponent<RectTransform>();
                barRT.anchoredPosition = new Vector2(0, 14 - (i * 14));
                barRT.sizeDelta = new Vector2(32, 5);
            }

            // 2. Vertical Popup Menu Bar Container (Matching screenshot!)
            GameObject popupBarObj = EnsureSubObject(parent.gameObject, "GlobalMenuPopupBar");
            RectTransform popupRT = popupBarObj.GetComponent<RectTransform>();
            popupRT.anchorMin = new Vector2(0.5f, 0.5f);
            popupRT.anchorMax = new Vector2(0.5f, 0.5f);
            popupRT.pivot = new Vector2(0.5f, 0.5f);
            popupRT.anchoredPosition = new Vector2(400, 40); // Vertically aligned above hamburger button
            popupRT.sizeDelta = new Vector2(75, 420);

            Image popupBg = popupBarObj.GetComponent<Image>();
            popupBg.color = new Color(0.05f, 0.05f, 0.05f, 1.0f);
            flowManager.globalMenuPopupBar = popupBarObj;

            // 6 Menu Action Buttons matching screenshot with clean crisp labels:
            // Button 1: Play / Pause
            GameObject btn1 = EnsureMenuToolButton(popupBarObj, "PlayPauseBtn", "> ||", new Vector2(0, 175));
            btn1.GetComponent<Button>().onClick.AddListener(() => flowManager.TogglePlayPauseActivity());

            EnsureDividerLine(popupBarObj, "Div1", new Vector2(0, 140), 65);

            // Button 2: Stop / Record
            GameObject btn2 = EnsureMenuToolButton(popupBarObj, "StopBtn", "REC", new Vector2(0, 105));
            btn2.GetComponent<Button>().onClick.AddListener(() => flowManager.StopRecordActivity());

            EnsureDividerLine(popupBarObj, "Div2", new Vector2(0, 70), 65);

            // Button 3: Save Recording
            GameObject btn3 = EnsureMenuToolButton(popupBarObj, "SaveBtn", "SAVE", new Vector2(0, 35));
            btn3.GetComponent<Button>().onClick.AddListener(() => flowManager.SaveRecordedActivity());

            EnsureDividerLine(popupBarObj, "Div3", new Vector2(0, 0), 65);

            // Button 4: Folder / Recorded History
            GameObject btn4 = EnsureMenuToolButton(popupBarObj, "FolderBtn", "FILES", new Vector2(0, -35));
            btn4.GetComponent<Button>().onClick.AddListener(() => flowManager.OpenRecordedFolder());

            EnsureDividerLine(popupBarObj, "Div4", new Vector2(0, -70), 65);

            // Button 5: Settings
            GameObject btn5 = EnsureMenuToolButton(popupBarObj, "SettingsBtn", "SET", new Vector2(0, -105));
            btn5.GetComponent<Button>().onClick.AddListener(() => flowManager.OpenAppSettings());

            EnsureDividerLine(popupBarObj, "Div5", new Vector2(0, -140), 65);

            // Button 6: Information
            GameObject btn6 = EnsureMenuToolButton(popupBarObj, "InfoBtn", "INFO", new Vector2(0, -175));
            btn6.GetComponent<Button>().onClick.AddListener(() => flowManager.OpenAppInfo());

            popupBarObj.SetActive(false); // Initially hidden until hamburger button is clicked!

            // 3. Create Modals (Settings, Info, Folder)
            flowManager.settingsModalPanel = EnsureModalCard(parent, "SettingsModalPanel", "APP SETTINGS", "• Thermal Units: Fahrenheit (°F)\n• Mixed Reality Passthrough: Active\n• Audio Feedback: Enabled", flowManager);
            flowManager.infoModalPanel = EnsureModalCard(parent, "InfoModalPanel", "APP INFORMATION", "Meta Quest Window Retrofit AR v2.4\nDeveloped with Meta Quest Spatial SDK.\nAnalyze real-world window heat loss & energy costs.", flowManager);
            flowManager.folderModalPanel = EnsureModalCard(parent, "FolderModalPanel", "RECORDED ACTIVITIES FOLDER", "• Session #1: Window Measurement & Heat Loss (Saved)\n• Session #2: Double-Pane Upgrade Payback (Saved)", flowManager);
        }

        private static GameObject EnsureMenuToolButton(GameObject parent, string name, string iconText, Vector2 position)
        {
            GameObject btnObj = EnsureSubObject(parent, name);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(65, 55);

            Image img = btnObj.GetComponent<Image>();
            img.color = new Color(0, 0, 0, 0); // Transparent button background

            Button btn = btnObj.GetComponent<Button>();
            if (btn == null) btn = btnObj.AddComponent<Button>();
            btn.onClick.RemoveAllListeners();

            GetOrCreateText(btnObj, "IconText", iconText, Vector2.zero, 24, FontStyles.Bold);
            return btnObj;
        }

        private static GameObject EnsureModalCard(Transform parent, string name, string title, string content, ARAppFlowManager flowManager)
        {
            GameObject modalObj = EnsureSubObject(parent.gameObject, name);
            RectTransform rt = modalObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0, 20);
            rt.sizeDelta = new Vector2(480, 320);

            Image bg = modalObj.GetComponent<Image>();
            bg.color = new Color(0.05f, 0.05f, 0.05f, 1.0f);

            GetOrCreateText(modalObj, "TitleText", title, new Vector2(0, 110), 20, FontStyles.Bold);
            EnsureDividerLine(modalObj, "Divider1", new Vector2(0, 75), 440);

            TextMeshProUGUI bodyText = GetOrCreateText(modalObj, "BodyText", content, new Vector2(0, 0), 15, FontStyles.Normal);
            bodyText.alignment = TextAlignmentOptions.Left;
            bodyText.rectTransform.sizeDelta = new Vector2(440, 130);

            GameObject closeBtn = EnsureSubObject(modalObj, "CloseButton");
            RectTransform closeRT = closeBtn.GetComponent<RectTransform>();
            closeRT.anchoredPosition = new Vector2(0, -110);
            closeRT.sizeDelta = new Vector2(160, 40);

            Image closeBg = closeBtn.GetComponent<Image>();
            closeBg.color = new Color(0.12f, 0.45f, 1.0f, 1.0f);
            Button btn = closeBtn.GetComponent<Button>();
            if (btn == null) btn = closeBtn.AddComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => flowManager.CloseAllModals());

            GetOrCreateText(closeBtn, "ButtonText", "Close", Vector2.zero, 16, FontStyles.Bold);

            modalObj.SetActive(false);
            return modalObj;
        }
    }
}
