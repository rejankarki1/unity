using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace MetaAdvancedFeatures.Editor
{
    /// <summary>
    /// Editor Script that automatically resolves Meta XR Project Setup Tool recommended tasks
    /// and configures Player Settings for Quest Passthrough & XR rendering.
    /// </summary>
    [InitializeOnLoad]
    public static class MetaXRProjectSetupFixer
    {
        static MetaXRProjectSetupFixer()
        {
            EditorApplication.delayCall += ApplyRecommendedProjectSettings;
        }

        [MenuItem("Meta XR/Apply Recommended Project Fixes")]
        public static void ApplyRecommendedProjectSettings()
        {
            bool settingsChanged = false;

            // 1. Force Linear Color Space for optimal Quest Passthrough rendering
            if (PlayerSettings.colorSpace != ColorSpace.Linear)
            {
                PlayerSettings.colorSpace = ColorSpace.Linear;
                settingsChanged = true;
                Debug.Log("[MetaXRProjectSetupFixer] Color Space set to Linear.");
            }

            // 2. Set Android Minimum API Level to 29 (Android 10 - Quest requirement)
            if (PlayerSettings.Android.minSdkVersion < AndroidSdkVersions.AndroidApiLevel29)
            {
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
                settingsChanged = true;
                Debug.Log("[MetaXRProjectSetupFixer] Android Minimum SDK set to API Level 29.");
            }

            // 3. Programmatically execute Meta XR OVRProjectSetup FixTasks if available
            try
            {
                Type ovrSetupType = Type.GetType("OVRProjectSetup, Meta.XR.Sdk.Core.Editor") ?? 
                                   Type.GetType("OVRProjectSetup, Oculus.VR.Editor");

                if (ovrSetupType != null)
                {
                    MethodInfo fixTasksMethod = ovrSetupType.GetMethod("FixTasks", BindingFlags.Public | BindingFlags.Static);
                    if (fixTasksMethod != null)
                    {
                        fixTasksMethod.Invoke(null, new object[] { BuildTargetGroup.Android, null, false });
                        settingsChanged = true;
                        Debug.Log("[MetaXRProjectSetupFixer] OVRProjectSetup tasks executed successfully.");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[MetaXRProjectSetupFixer] OVRProjectSetup auto-fix notice: " + ex.Message);
            }

            if (settingsChanged)
            {
                AssetDatabase.SaveAssets();
                Debug.Log("[MetaXRProjectSetupFixer] All Meta XR recommended project settings applied successfully!");
            }
        }
    }
}
