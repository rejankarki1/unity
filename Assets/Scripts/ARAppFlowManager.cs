using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MetaAdvancedFeatures.SceneUnderstanding;

namespace MetaQuestWindowRetrofit
{
    /// <summary>
    /// AR Application Flow Manager for Meta Quest Window Retrofit Storyboard UI (Slides 1-11).
    /// Dynamically interfaces with WindowAnchorAreaCalculator for real-world Quest Passthrough 
    /// 2-point window measurement and financial payback calculation.
    /// </summary>
    public class ARAppFlowManager : MonoBehaviour
    {
        [Header("UI Panels (Storyboard Hierarchy)")]
        [Tooltip("Slide 1: Welcome Screen")]
        public GameObject welcomePanel;
        
        [Tooltip("Slide 2: Location Confirmation Screen")]
        public GameObject locationPanel;
        
        [Tooltip("Slide 3: Look at Target Window Prompt")]
        public GameObject scanInstructionPanel;
        
        [Tooltip("Slide 4: Controller 2-Point Selection UI")]
        public GameObject measurementPanel;
        
        [Tooltip("Slide 5: U-Value Input Screen")]
        public GameObject uValueInputPanel;
        
        [Tooltip("Slide 6: Current Energy Cost Breakdown")]
        public GameObject currentAnalysisPanel;
        
        [Tooltip("Slide 7: Retrofit Options Category Screen")]
        public GameObject retrofitCategoryPanel;
        
        [Tooltip("Slides 8 & 9: Retrofit Upgrade Selection Carousel")]
        public GameObject retrofitSelectPanel;
        
        [Tooltip("Slide 10: Retrofitted Energy Cost Breakdown")]
        public GameObject retrofittedAnalysisPanel;
        
        [Tooltip("Slide 11: Side-by-Side Comparison Matrix Screen")]
        public GameObject comparisonPanel;

        [Header("Location Inputs (Slide 2)")]
        public TextMeshProUGUI locationStatusText;
        public TMP_InputField zipCodeInput;

        [Header("U-Value Inputs (Slide 5)")]
        public TMP_InputField uValueInput;

        [Header("Current Analysis UI Texts & Season Controls (Slide 6)")]
        public TextMeshProUGUI currentPerHourText;
        public TextMeshProUGUI currentPerDayText;
        public TextMeshProUGUI currentPerMonthText;
        public Image summerRadioIndicator;
        public Image winterRadioIndicator;

        [Header("Environmental Sensors & Energy APIs")]
        public string currentSeason = "Summer";
        public float indoorRoomTempF = 70.0f; // Room temperature from Govee Wi-Fi Thermo-Hygrometer
        public float outdoorTempF = 32.0f; // Outdoor temperature from weather.gov NWS API
        public float electricityRatePerkWh = 0.16f; // Electricity cost from US EIA API ($/kWh)

        [Header("Unified Retrofit Options UI Elements")]
        public GameObject sizeSubPanel;
        public GameObject upgradeSubPanel;
        public GameObject treatmentSubPanel;

        public Image sizeRadioIndicator;
        public Image upgradeRadioIndicator;
        public Image treatmentRadioIndicator;

        public TMP_InputField breadthInput;
        public TMP_InputField heightInput;

        public TextMeshProUGUI retrofitNotesText;
        public TextMeshProUGUI retrofitTitleText;
        public TextMeshProUGUI retrofitSpecsText;
        public Image retrofitImageDisplay;

        public List<RetrofitOption> availableOptions = new List<RetrofitOption>();
        public List<RetrofitOption> windowUpgradeOptions = new List<RetrofitOption>();
        public List<RetrofitOption> windowTreatmentOptions = new List<RetrofitOption>();

        public string activeRetrofitTab = "Size"; // "Size", "Upgrade", "Treatment"
        public int currentUpgradeIndex = 0;
        public int currentTreatmentIndex = 0;

        [Header("Retrofitted Analysis UI Texts & Season Controls (Slide 10)")]
        public TextMeshProUGUI retroPerHourText;
        public TextMeshProUGUI retroPerDayText;
        public TextMeshProUGUI retroPerMonthText;
        public Image retroSummerRadioIndicator;
        public Image retroWinterRadioIndicator;
        public float selectedRetrofitUValue = 0.28f;

        [Header("Comparison Matrix UI Texts & Season Controls (Slide 11)")]
        public TextMeshProUGUI compCurrentHour;
        public TextMeshProUGUI compRetroHour;
        public TextMeshProUGUI compCurrentDay;
        public TextMeshProUGUI compRetroDay;
        public TextMeshProUGUI compCurrentMonth;
        public TextMeshProUGUI compRetroMonth;
        public Image compSummerRadioIndicator;
        public Image compWinterRadioIndicator;

        [Header("Global Menu & Modals")]
        public GameObject globalMenuPopupBar;
        public GameObject settingsModalPanel;
        public GameObject infoModalPanel;
        public GameObject folderModalPanel;
        public TextMeshProUGUI activityStatusText;

        public bool isActivityPaused = false;
        public bool isActivityRecording = false;

        [Header("3D Measurement Integration")]
        public WindowAnchorAreaCalculator areaCalculator;
        public CustomLaserPointer laserPointer;

        // Data containers
        private WindowData activeWindow = new WindowData();
        private EnergyCostReport currentReport;
        private EnergyCostReport retrofittedReport;

        private List<GameObject> panels;

        private void Awake()
        {
            // Register all panels into a unified controller list
            panels = new List<GameObject>();
            AddPanelIfNotNull(welcomePanel);
            AddPanelIfNotNull(locationPanel);
            AddPanelIfNotNull(scanInstructionPanel);
            AddPanelIfNotNull(measurementPanel);
            AddPanelIfNotNull(uValueInputPanel);
            AddPanelIfNotNull(currentAnalysisPanel);
            AddPanelIfNotNull(retrofitCategoryPanel);
            AddPanelIfNotNull(retrofitSelectPanel);
            AddPanelIfNotNull(retrofittedAnalysisPanel);
            AddPanelIfNotNull(comparisonPanel);
        }

        private void AddPanelIfNotNull(GameObject panel)
        {
            if (panel != null && !panels.Contains(panel))
            {
                panels.Add(panel);
            }
        }

        private void OnEnable()
        {
            SubscribeToMeasurementCalculator();
        }

        private void OnDisable()
        {
            if (areaCalculator != null)
            {
                areaCalculator.OnOverlayCreated -= OnWindowMeasured;
            }
        }

        private void Start()
        {
            // Ensure UI Canvas floats in 3D World Space overlaid in real-world Passthrough scene
#pragma warning disable CS0618
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null) canvas = Object.FindObjectOfType<Canvas>();
#pragma warning restore CS0618
            if (canvas != null)
            {
                canvas.renderMode = RenderMode.WorldSpace;
                if (canvas.transform.position == Vector3.zero)
                {
                    canvas.transform.position = new Vector3(0f, 1.4f, 1.2f);
                }
                if (canvas.transform.localScale == Vector3.one)
                {
                    canvas.transform.localScale = new Vector3(0.0012f, 0.0012f, 0.0012f);
                }
            }

            SubscribeToMeasurementCalculator();
            EnsurePassthroughActive();

            // Set initial screen state to Welcome if panels are configured
            if (welcomePanel != null)
            {
                ShowPanel(welcomePanel);
            }

            // Populate fallback retrofit options if empty
            if (windowUpgradeOptions == null || windowUpgradeOptions.Count == 0)
            {
                PopulateDefaultRetrofitOptions();
            }

            SetRetrofitTabSize();
        }

        private void EnsurePassthroughActive()
        {
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = new Color(0f, 0f, 0f, 0f); // Transparent background for Passthrough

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

            if (OVRManager.instance != null)
            {
                OVRManager.instance.isInsightPassthroughEnabled = true;
            }
        }

        private void SubscribeToMeasurementCalculator()
        {
            if (areaCalculator == null)
            {
                areaCalculator = Object.FindFirstObjectByType<WindowAnchorAreaCalculator>();
                if (areaCalculator == null)
                {
#pragma warning disable CS0618
                    areaCalculator = Object.FindObjectOfType<WindowAnchorAreaCalculator>();
#pragma warning restore CS0618
                }
            }

            if (areaCalculator != null)
            {
                areaCalculator.OnOverlayCreated -= OnWindowMeasured;
                areaCalculator.OnOverlayCreated += OnWindowMeasured;
            }
        }

        /// <summary>
        /// Callback triggered when 2-point Quest Passthrough measurement locks a window rectangle.
        /// </summary>
        public void OnWindowMeasured(WindowAnchorAreaCalculator.WindowAreaResult result)
        {
            float widthInInches = result.width * 39.3701f;
            float heightInInches = result.height * 39.3701f;
            SetWindowDimensions(widthInInches, heightInInches);

            // Keep measurementPanel visible & reveal NEXT button so user can review wall overlay
            GameObject targetPanel = measurementPanel != null ? measurementPanel : uValueInputPanel;
            if (targetPanel != null)
            {
                ShowPanel(targetPanel);
                Transform btnTransform = targetPanel.transform.Find("ActionButton");
                if (btnTransform != null)
                {
                    btnTransform.gameObject.SetActive(true);
                    TextMeshProUGUI btnText = btnTransform.GetComponentInChildren<TextMeshProUGUI>();
                    if (btnText != null)
                    {
                        btnText.text = "NEXT ➔ ENTER U-VALUE";
                    }
                }
            }
        }

        /// <summary>
        /// Hides all Storyboard UI panels and activates only the target panel.
        /// Laser pointer & 2-point wall overlay measurement calculator are enabled ONLY in measurementPanel (Slide 4).
        /// </summary>
        public void ShowPanel(GameObject targetPanel)
        {
            if (targetPanel == null) return;

            EnsurePassthroughActive();

            foreach (GameObject panel in panels)
            {
                if (panel != null)
                {
                    panel.SetActive(panel == targetPanel);
                }
            }

            bool isMeasurementScene = (targetPanel == measurementPanel);

            // Scope Laser Pointer visibility strictly to measurementPanel (Slide 4)
            if (laserPointer == null)
            {
#pragma warning disable CS0618
                laserPointer = Object.FindFirstObjectByType<CustomLaserPointer>();
                if (laserPointer == null) laserPointer = Object.FindObjectOfType<CustomLaserPointer>();
#pragma warning restore CS0618
            }

            if (laserPointer != null)
            {
                laserPointer.enabled = isMeasurementScene;
                laserPointer.gameObject.SetActive(isMeasurementScene);
            }

            // Scope 2-Point Rectangular Overlay Area Calculator strictly to measurementPanel (Slide 4)
            if (areaCalculator == null)
            {
#pragma warning disable CS0618
                areaCalculator = Object.FindFirstObjectByType<WindowAnchorAreaCalculator>();
                if (areaCalculator == null) areaCalculator = Object.FindObjectOfType<WindowAnchorAreaCalculator>();
#pragma warning restore CS0618
            }

            if (areaCalculator != null)
            {
                areaCalculator.enabled = isMeasurementScene;
                if (isMeasurementScene)
                {
                    areaCalculator.ResetMeasurement(); // Reset measurement state for clean overlay creation
                }
            }
        }

        // --- Slide 1 Action ---
        public void OnWelcomeStartClicked()
        {
            // Transition to Slide 2: Location Confirmation Screen & run auto-geolocation
            GameObject target = locationPanel != null ? locationPanel : scanInstructionPanel;
            ShowPanel(target);
            StartCoroutine(DetectUserLocationRoutine());
        }

        private System.Collections.IEnumerator DetectUserLocationRoutine()
        {
            if (locationStatusText != null)
            {
                locationStatusText.text = "Geolocating your position...\nPlease wait a moment.";
            }

            string detectedZip = "78666";
            string detectedCity = "San Marcos, TX";
            bool success = false;

            // Attempt IP-based geolocation lookup
            using (UnityEngine.Networking.UnityWebRequest webRequest = UnityEngine.Networking.UnityWebRequest.Get("http://ip-api.com/json/?fields=status,city,regionName,zip"))
            {
                webRequest.timeout = 5;
                yield return webRequest.SendWebRequest();

                if (webRequest.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                {
                    string json = webRequest.downloadHandler.text;
                    try
                    {
                        if (json.Contains("\"status\":\"success\""))
                        {
                            string zip = ExtractJsonField(json, "zip");
                            string city = ExtractJsonField(json, "city");
                            string region = ExtractJsonField(json, "regionName");

                            if (!string.IsNullOrEmpty(zip)) detectedZip = zip;
                            if (!string.IsNullOrEmpty(city)) detectedCity = !string.IsNullOrEmpty(region) ? $"{city}, {region}" : city;
                            success = true;
                        }
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogWarning("[ARAppFlowManager] Geolocation parse notice: " + ex.Message);
                    }
                }
            }

            activeWindow.locationZip = detectedZip;
            activeWindow.locationCity = detectedCity;

            if (zipCodeInput != null)
            {
                zipCodeInput.text = detectedZip;
            }

            if (locationStatusText != null)
            {
                if (success)
                {
                    locationStatusText.text = $"Auto-detected Location: <b>{detectedCity} (ZIP {detectedZip})</b>\n\nIs this location correct?";
                }
                else
                {
                    locationStatusText.text = $"Default Location: <b>San Marcos, TX (ZIP 78666)</b>\n\nIs this location correct, or enter custom ZIP below:";
                }
            }
        }

        private string ExtractJsonField(string json, string key)
        {
            string pattern = $"\"{key}\":\"";
            int startIndex = json.IndexOf(pattern);
            if (startIndex == -1) return string.Empty;
            startIndex += pattern.Length;
            int endIndex = json.IndexOf("\"", startIndex);
            if (endIndex == -1) return string.Empty;
            return json.Substring(startIndex, endIndex - startIndex);
        }

        // --- Slide 2: Location Action ---
        public void OnLocationConfirmed(bool isDefaultLocation)
        {
            if (!isDefaultLocation && zipCodeInput != null && !string.IsNullOrEmpty(zipCodeInput.text))
            {
                activeWindow.locationZip = zipCodeInput.text.Trim();
            }
            // Transition to Slide 3: Scan Instruction Screen ("Look at the target window to start analysis.")
            ShowPanel(scanInstructionPanel != null ? scanInstructionPanel : measurementPanel);
        }

        // --- Slide 4: Controller Measurement Integration ---
        public void SetWindowDimensions(float widthInches, float heightInches)
        {
            activeWindow.widthInInches = widthInches;
            activeWindow.heightInInches = heightInches;
        }

        // --- Slide 5 & 6: Submit U-Value and Calculate Current Cost ---
        public void SubmitUValueAndCalculate()
        {
            if (uValueInput != null && !string.IsNullOrEmpty(uValueInput.text) && float.TryParse(uValueInput.text, out float inputVal))
            {
                activeWindow.uValue = inputVal;
            }
            else
            {
                activeWindow.uValue = 0.48f; // Standard IECC maximum U-value fallback
            }

            StartCoroutine(FetchEnvironmentalAndEnergyData());
            RecalculateCurrentAnalysis();

            ShowPanel(currentAnalysisPanel);
        }

        public void SetSeasonSummer()
        {
            currentSeason = "Summer";
            activeWindow.season = "Summer";
            UpdateSeasonUI();
            RecalculateCurrentAnalysis();
            RecalculateRetrofittedAnalysis();
            UpdateComparisonMatrixValues();
        }

        public void SetSeasonWinter()
        {
            currentSeason = "Winter";
            activeWindow.season = "Winter";
            UpdateSeasonUI();
            RecalculateCurrentAnalysis();
            RecalculateRetrofittedAnalysis();
            UpdateComparisonMatrixValues();
        }

        private void UpdateSeasonUI()
        {
            Color selectedColor = new Color(0.12f, 0.45f, 1.0f, 1.0f); // Blue indicator
            Color unselectedColor = Color.white;

            if (summerRadioIndicator != null)
            {
                summerRadioIndicator.color = (currentSeason == "Summer") ? selectedColor : unselectedColor;
            }
            if (winterRadioIndicator != null)
            {
                winterRadioIndicator.color = (currentSeason == "Winter") ? selectedColor : unselectedColor;
            }

            if (retroSummerRadioIndicator != null)
            {
                retroSummerRadioIndicator.color = (currentSeason == "Summer") ? selectedColor : unselectedColor;
            }
            if (retroWinterRadioIndicator != null)
            {
                retroWinterRadioIndicator.color = (currentSeason == "Winter") ? selectedColor : unselectedColor;
            }

            if (compSummerRadioIndicator != null)
            {
                compSummerRadioIndicator.color = (currentSeason == "Summer") ? selectedColor : unselectedColor;
            }
            if (compWinterRadioIndicator != null)
            {
                compWinterRadioIndicator.color = (currentSeason == "Winter") ? selectedColor : unselectedColor;
            }
        }

        public void RecalculateCurrentAnalysis()
        {
            currentReport = CalculateEnergyCost(activeWindow.uValue, activeWindow.widthInInches, activeWindow.heightInInches, currentSeason);

            if (currentPerHourText) currentPerHourText.text = $"Energy cost per hour: $ {currentReport.costPerHour:F2}";
            if (currentPerDayText) currentPerDayText.text = $"Energy cost per day: $ {currentReport.costPerDay:F2}";
            if (currentPerMonthText) currentPerMonthText.text = $"Energy cost per month: $ {currentReport.costPerMonth:F2}";
        }

        public void RecalculateRetrofittedAnalysis()
        {
            retrofittedReport = CalculateEnergyCost(selectedRetrofitUValue, activeWindow.widthInInches, activeWindow.heightInInches, currentSeason);

            if (retroPerHourText) retroPerHourText.text = $"Energy cost per hour: $ {retrofittedReport.costPerHour:F2}";
            if (retroPerDayText) retroPerDayText.text = $"Energy cost per day: $ {retrofittedReport.costPerDay:F2}";
            if (retroPerMonthText) retroPerMonthText.text = $"Energy cost per month: $ {retrofittedReport.costPerMonth:F2}";
        }

        // --- Utility Physics Formula: Calculates Heat Loss & Monetary Impact ---
        private EnergyCostReport CalculateEnergyCost(float uVal, float widthInches, float heightInches, string season = "Summer")
        {
            float areaSqFt = (widthInches * heightInches) / 144.0f;
            if (areaSqFt <= 0) areaSqFt = 14.5f; // Standard default window size fallback

            float heatEnergyBtuPerHour = 0f;

            if (season == "Winter")
            {
                // Winter Formula: Q = U * Area * DeltaT
                // DeltaT = difference in temp between indoor room temp (Govee Thermo-Hygrometer sensor) and outdoor temp (weather.gov)
                float deltaT = Mathf.Max(indoorRoomTempF - outdoorTempF, 10.0f);
                heatEnergyBtuPerHour = uVal * areaSqFt * deltaT;
            }
            else
            {
                // Summer Formula: Q = GLF * Area
                // GLF = Glass Load Factor (ASHRAE standard GLF = 140.0 Btu/hr*ft^2)
                float glf = 140.0f;
                heatEnergyBtuPerHour = glf * areaSqFt;
            }

            // Convert Btu/hr heat loss/gain to electrical kW power (assuming HVAC AC COP = 3.5)
            float powerKW = heatEnergyBtuPerHour / (3412.14f * 3.5f);
            if (powerKW < 0.05f) powerKW = 0.05f;

            // Multiply heat power by US Energy Information Administration (EIA) electricity cost rate ($/kWh)
            float hourlyCost = powerKW * electricityRatePerkWh;
            float dailyCost = hourlyCost * 24.0f;
            float monthlyCost = dailyCost * 30.0f;

            return new EnergyCostReport
            {
                costPerHour = hourlyCost,
                costPerDay = dailyCost,
                costPerMonth = monthlyCost
            };
        }

        private System.Collections.IEnumerator FetchEnvironmentalAndEnergyData()
        {
            // 1. Fetch Outdoor Temperature from weather.gov (National Weather Service API)
            using (UnityEngine.Networking.UnityWebRequest weatherReq = UnityEngine.Networking.UnityWebRequest.Get("https://api.weather.gov/gridpoints/EWX/100,70/forecast"))
            {
                weatherReq.timeout = 5;
                yield return weatherReq.SendWebRequest();
                if (weatherReq.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                {
                    string json = weatherReq.downloadHandler.text;
                    if (json.Contains("\"temperature\":"))
                    {
                        string tempStr = ExtractJsonField(json, "temperature");
                        if (float.TryParse(tempStr, out float val))
                        {
                            outdoorTempF = val;
                        }
                    }
                }
            }

            // 2. Fetch Electricity Cost Rate from US Energy Information Administration (EIA) API
            using (UnityEngine.Networking.UnityWebRequest eiaReq = UnityEngine.Networking.UnityWebRequest.Get("https://api.eia.gov/v2/electricity/retail-sales/data/"))
            {
                eiaReq.timeout = 5;
                yield return eiaReq.SendWebRequest();
                if (eiaReq.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                {
                    string json = eiaReq.downloadHandler.text;
                    if (json.Contains("\"price\":"))
                    {
                        string priceStr = ExtractJsonField(json, "price");
                        if (float.TryParse(priceStr, out float priceCents))
                        {
                            electricityRatePerkWh = priceCents / 100.0f; // Cents/kWh -> $/kWh
                        }
                    }
                }
            }

            RecalculateCurrentAnalysis();
        }

        // --- Unified Retrofit Options Panel Tab Navigation ---
        public void SetRetrofitTabSize()
        {
            activeRetrofitTab = "Size";
            UpdateRetrofitTabState();
        }

        public void SetRetrofitTabUpgrade()
        {
            activeRetrofitTab = "Upgrade";
            UpdateRetrofitTabState();
        }

        public void SetRetrofitTabTreatment()
        {
            activeRetrofitTab = "Treatment";
            UpdateRetrofitTabState();
        }

        private void UpdateRetrofitTabState()
        {
            Color selectedColor = new Color(0.12f, 0.45f, 1.0f, 1.0f);
            Color unselectedColor = Color.white;

            if (sizeRadioIndicator != null) sizeRadioIndicator.color = (activeRetrofitTab == "Size") ? selectedColor : unselectedColor;
            if (upgradeRadioIndicator != null) upgradeRadioIndicator.color = (activeRetrofitTab == "Upgrade") ? selectedColor : unselectedColor;
            if (treatmentRadioIndicator != null) treatmentRadioIndicator.color = (activeRetrofitTab == "Treatment") ? selectedColor : unselectedColor;

            if (sizeSubPanel != null) sizeSubPanel.SetActive(activeRetrofitTab == "Size");
            if (upgradeSubPanel != null) upgradeSubPanel.SetActive(activeRetrofitTab == "Upgrade");
            if (treatmentSubPanel != null) treatmentSubPanel.SetActive(activeRetrofitTab == "Treatment");

            UpdateRetrofitLeftCardInfo();
        }

        public void SubmitCustomSizeDimensions()
        {
            if (breadthInput != null && heightInput != null &&
                float.TryParse(breadthInput.text, out float bVal) &&
                float.TryParse(heightInput.text, out float hVal))
            {
                activeWindow.widthInInches = bVal;
                activeWindow.heightInInches = hVal;

                if (areaCalculator != null)
                {
                    areaCalculator.UpdateOverlayDimensions(bVal, hVal);
                }

                Debug.Log($"[ARAppFlowManager] Custom dimensions applied to 2D wall overlay: {bVal} in. x {hVal} in.");
            }
        }

        public void OnNextUpgradeOption()
        {
            if (windowUpgradeOptions == null || windowUpgradeOptions.Count == 0) return;
            currentUpgradeIndex = (currentUpgradeIndex + 1) % windowUpgradeOptions.Count;
            UpdateRetrofitLeftCardInfo();
        }

        public void OnPreviousUpgradeOption()
        {
            if (windowUpgradeOptions == null || windowUpgradeOptions.Count == 0) return;
            currentUpgradeIndex--;
            if (currentUpgradeIndex < 0) currentUpgradeIndex = windowUpgradeOptions.Count - 1;
            UpdateRetrofitLeftCardInfo();
        }

        public void OnNextTreatmentOption()
        {
            if (windowTreatmentOptions == null || windowTreatmentOptions.Count == 0) return;
            currentTreatmentIndex = (currentTreatmentIndex + 1) % windowTreatmentOptions.Count;
            UpdateRetrofitLeftCardInfo();
        }

        public void OnPreviousTreatmentOption()
        {
            if (windowTreatmentOptions == null || windowTreatmentOptions.Count == 0) return;
            currentTreatmentIndex--;
            if (currentTreatmentIndex < 0) currentTreatmentIndex = windowTreatmentOptions.Count - 1;
            UpdateRetrofitLeftCardInfo();
        }

        private void UpdateRetrofitLeftCardInfo()
        {
            if (retrofitNotesText == null) return;

            if (activeRetrofitTab == "Size")
            {
                retrofitNotesText.text =
                    "<b>Notes:</b>\n" +
                    "• Three types of window available for selection.\n" +
                    "• Curtain and blinder available for treatment selection.";
            }
            else if (activeRetrofitTab == "Upgrade" && windowUpgradeOptions != null && windowUpgradeOptions.Count > 0)
            {
                RetrofitOption opt = windowUpgradeOptions[currentUpgradeIndex];
                retrofitNotesText.text =
                    $"<b>{opt.title}</b>\n" +
                    $"• Width (in.) x Height (in.): {opt.dimensions}\n" +
                    $"• U-value: {opt.uValue}";
            }
            else if (activeRetrofitTab == "Treatment" && windowTreatmentOptions != null && windowTreatmentOptions.Count > 0)
            {
                RetrofitOption opt = windowTreatmentOptions[currentTreatmentIndex];
                retrofitNotesText.text =
                    $"<b>{opt.title}</b>\n" +
                    $"• Width (in.) x Height (in.): {opt.dimensions}\n" +
                    $"• U-value reduction: {opt.uValue}";
            }
        }

        public void OnClickRetrofitNext()
        {
            float selectedUValue = (activeWindow.uValue > 0) ? activeWindow.uValue : 0.28f;

            if (activeRetrofitTab == "Size")
            {
                SubmitCustomSizeDimensions();
                selectedUValue = (activeWindow.uValue > 0) ? activeWindow.uValue : 0.28f;
            }
            else if (activeRetrofitTab == "Upgrade" && windowUpgradeOptions != null && windowUpgradeOptions.Count > currentUpgradeIndex)
            {
                selectedUValue = windowUpgradeOptions[currentUpgradeIndex].uValue;
            }
            else if (activeRetrofitTab == "Treatment" && windowTreatmentOptions != null && windowTreatmentOptions.Count > currentTreatmentIndex)
            {
                selectedUValue = windowTreatmentOptions[currentTreatmentIndex].uValue;
            }

            retrofittedReport = CalculateEnergyCost(selectedUValue, activeWindow.widthInInches, activeWindow.heightInInches, currentSeason);

            if (retroPerHourText) retroPerHourText.text = $"Energy cost per hour: $ {retrofittedReport.costPerHour:F2}";
            if (retroPerDayText) retroPerDayText.text = $"Energy cost per day: $ {retrofittedReport.costPerDay:F2}";
            if (retroPerMonthText) retroPerMonthText.text = $"Energy cost per month: $ {retrofittedReport.costPerMonth:F2}";

            ShowPanel(retrofittedAnalysisPanel);
        }

        public void OnCategorySelected()
        {
            ShowPanel(retrofitCategoryPanel);
        }

        public void SelectRetrofitAndCalculate()
        {
            OnClickRetrofitNext();
        }

        // --- Slide 11: Comparison Matrix Rendering ---
        public void ShowComparisonMatrix()
        {
            UpdateComparisonMatrixValues();
            ShowPanel(comparisonPanel);
        }

        public void UpdateComparisonMatrixValues()
        {
            float currentU = (activeWindow.uValue > 0) ? activeWindow.uValue : 0.48f;
            currentReport = CalculateEnergyCost(currentU, activeWindow.widthInInches, activeWindow.heightInInches, currentSeason);
            retrofittedReport = CalculateEnergyCost(selectedRetrofitUValue, activeWindow.widthInInches, activeWindow.heightInInches, currentSeason);

            if (compCurrentHour) compCurrentHour.text = $"$ {currentReport.costPerHour:F2}";
            if (compRetroHour) compRetroHour.text = $"$ {retrofittedReport.costPerHour:F2}";

            if (compCurrentDay) compCurrentDay.text = $"$ {currentReport.costPerDay:F2}";
            if (compRetroDay) compRetroDay.text = $"$ {retrofittedReport.costPerDay:F2}";

            if (compCurrentMonth) compCurrentMonth.text = $"$ {currentReport.costPerMonth:F2}";
            if (compRetroMonth) compRetroMonth.text = $"$ {retrofittedReport.costPerMonth:F2}";
        }

        private void PopulateDefaultRetrofitOptions()
        {
            // 3 Home Depot Window Upgrades
            windowUpgradeOptions = new List<RetrofitOption>
            {
                new RetrofitOption
                {
                    title = "Thermally Broken Aluminum Single Hung Window with HP2+SC Glass",
                    dimensions = "35.25 x 59.25",
                    uValue = 0.40f
                },
                new RetrofitOption
                {
                    title = "Vinyl Double-Hung Low-E Argon Gas Window",
                    dimensions = "36.00 x 60.00",
                    uValue = 0.28f
                },
                new RetrofitOption
                {
                    title = "Triple-Pane Insulated Composite Sliding Window",
                    dimensions = "35.50 x 59.50",
                    uValue = 0.20f
                }
            };

            // 2 Window Treatments
            windowTreatmentOptions = new List<RetrofitOption>
            {
                new RetrofitOption
                {
                    title = "White Cordless Room Darkening Vinyl Blinds with 2 in. Slats",
                    dimensions = "35 x 64",
                    uValue = 0.25f
                },
                new RetrofitOption
                {
                    title = "Thermal Insulating Blackout Curtain Drapery",
                    dimensions = "36 x 64",
                    uValue = 0.22f
                }
            };
        }

        // --- Global Action Menu Handlers ---
        public void ToggleGlobalMenuPopup()
        {
            if (globalMenuPopupBar != null)
            {
                globalMenuPopupBar.SetActive(!globalMenuPopupBar.activeSelf);
            }
        }

        public void TogglePlayPauseActivity()
        {
            isActivityPaused = !isActivityPaused;
            Time.timeScale = isActivityPaused ? 0f : 1f;
            Debug.Log($"[GlobalMenu] Activity Paused: {isActivityPaused}");
            if (activityStatusText != null)
            {
                activityStatusText.text = isActivityPaused ? "Activity Paused" : "Activity Running";
            }
        }

        public void StopRecordActivity()
        {
            isActivityRecording = !isActivityRecording;
            Debug.Log($"[GlobalMenu] Recording status: {isActivityRecording}");
            if (activityStatusText != null)
            {
                activityStatusText.text = isActivityRecording ? "Recording Session..." : "Session Stopped";
            }
        }

        public void SaveRecordedActivity()
        {
            string sessionData = JsonUtility.ToJson(activeWindow);
            PlayerPrefs.SetString("SavedARSessionData", sessionData);
            PlayerPrefs.Save();
            Debug.Log("[GlobalMenu] Saved recorded session activity to storage.");
            if (activityStatusText != null)
            {
                activityStatusText.text = "Session Activity Saved!";
            }
        }

        public void OpenRecordedFolder()
        {
            CloseAllModals();
            if (folderModalPanel != null) folderModalPanel.SetActive(true);
        }

        public void OpenAppSettings()
        {
            CloseAllModals();
            if (settingsModalPanel != null) settingsModalPanel.SetActive(true);
        }

        public void OpenAppInfo()
        {
            CloseAllModals();
            if (infoModalPanel != null) infoModalPanel.SetActive(true);
        }

        public void CloseAllModals()
        {
            if (settingsModalPanel != null) settingsModalPanel.SetActive(false);
            if (infoModalPanel != null) infoModalPanel.SetActive(false);
            if (folderModalPanel != null) folderModalPanel.SetActive(false);
        }
    }
}
