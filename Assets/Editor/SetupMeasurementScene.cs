using UnityEditor;
using UnityEngine;
using MetaAdvancedFeatures.SceneUnderstanding;

#pragma warning disable CS0618 // Suppress obsolete FindObjectOfType warning across Unity versions

namespace MetaAdvancedFeatures.Editor
{
    /// <summary>
    /// Editor Tool that automatically adds and configures MeasurementController, CustomLaserPointer,
    /// WindowAnchorAreaCalculator, and InvisibleRoomColliders in the active scene.
    /// </summary>
    [InitializeOnLoad]
    public static class SetupMeasurementScene
    {
        static SetupMeasurementScene()
        {
            EditorApplication.delayCall += AutoSetupSceneComponents;
        }

        [MenuItem("Meta XR/Setup Measurement Controller in Scene")]
        public static void AutoSetupSceneComponents()
        {
            // Find existing Measurement controller or create new one
            GameObject controllerObj = GameObject.Find("Measurement controller");
            if (controllerObj == null) controllerObj = GameObject.Find("MeasurementController");

            if (controllerObj == null)
            {
                controllerObj = new GameObject("MeasurementController");
            }

            // Ensure CustomLaserPointer exists
            CustomLaserPointer pointer = controllerObj.GetComponent<CustomLaserPointer>();
            if (pointer == null)
            {
                pointer = controllerObj.AddComponent<CustomLaserPointer>();
                Debug.Log("[SetupMeasurementScene] Attached CustomLaserPointer.");
            }

            // Ensure WindowAnchorAreaCalculator exists
            WindowAnchorAreaCalculator calc = controllerObj.GetComponent<WindowAnchorAreaCalculator>();
            if (calc == null)
            {
                calc = controllerObj.AddComponent<WindowAnchorAreaCalculator>();
                Debug.Log("[SetupMeasurementScene] Attached WindowAnchorAreaCalculator.");
            }

            // Ensure InvisibleRoomColliders exists
            InvisibleRoomColliders roomColliders = controllerObj.GetComponent<InvisibleRoomColliders>();
            if (roomColliders == null)
            {
                roomColliders = controllerObj.AddComponent<InvisibleRoomColliders>();
                Debug.Log("[SetupMeasurementScene] Attached InvisibleRoomColliders.");
            }

            // Connect references
            SerializedObject pointerSO = new SerializedObject(pointer);
            SerializedProperty calcProp = pointerSO.FindProperty("windowAreaCalculator");
            if (calcProp != null)
            {
                calcProp.objectReferenceValue = calc;
                pointerSO.ApplyModifiedProperties();
            }

            // Find Controller Anchors under Camera Rig if present
            GameObject rightHandAnchor = GameObject.Find("RightHandAnchor");
            if (rightHandAnchor == null) rightHandAnchor = GameObject.Find("RightControllerAnchor");

            GameObject leftHandAnchor = GameObject.Find("LeftHandAnchor");
            if (leftHandAnchor == null) leftHandAnchor = GameObject.Find("LeftControllerAnchor");

            if (rightHandAnchor != null)
            {
                SerializedProperty rAnchorProp = pointerSO.FindProperty("rightControllerAnchor");
                if (rAnchorProp != null && rAnchorProp.objectReferenceValue == null)
                {
                    rAnchorProp.objectReferenceValue = rightHandAnchor.transform;
                    pointerSO.ApplyModifiedProperties();
                }
            }

            if (leftHandAnchor != null)
            {
                SerializedProperty lAnchorProp = pointerSO.FindProperty("leftControllerAnchor");
                if (lAnchorProp != null && lAnchorProp.objectReferenceValue == null)
                {
                    lAnchorProp.objectReferenceValue = leftHandAnchor.transform;
                    pointerSO.ApplyModifiedProperties();
                }
            }

            // Ensure Canvas Text is assigned if present
            TMPro.TextMeshProUGUI canvasText = Object.FindFirstObjectByType<TMPro.TextMeshProUGUI>();
            if (canvasText == null) canvasText = Object.FindObjectOfType<TMPro.TextMeshProUGUI>();
            if (canvasText != null)
            {
                SerializedProperty textProp = pointerSO.FindProperty("displayText");
                if (textProp != null)
                {
                    textProp.objectReferenceValue = canvasText;
                    pointerSO.ApplyModifiedProperties();
                }
            }

            // Ensure ARAppFlowManager exists
            MetaQuestWindowRetrofit.ARAppFlowManager flowManager = Object.FindFirstObjectByType<MetaQuestWindowRetrofit.ARAppFlowManager>();
            if (flowManager == null) flowManager = Object.FindObjectOfType<MetaQuestWindowRetrofit.ARAppFlowManager>();
            if (flowManager == null)
            {
                flowManager = controllerObj.AddComponent<MetaQuestWindowRetrofit.ARAppFlowManager>();
                Debug.Log("[SetupMeasurementScene] Attached ARAppFlowManager.");
            }
            flowManager.areaCalculator = calc;

            // Generate Storyboard UI Panels under Canvas and wire references
            CreateStoryboardUI.GenerateUIComponents();

            // Highlight in Inspector so user sees all components
            Selection.activeGameObject = controllerObj;
            Undo.RegisterCreatedObjectUndo(controllerObj, "Setup Measurement Controller");
            Debug.Log("[SetupMeasurementScene] Scene setup complete! MeasurementController & ARAppFlowManager are selected in Inspector.");
        }
    }
}
