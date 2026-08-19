using System.Collections.Generic;
using TMPro;
using UnityEngine;
#if META_MRUK_AVAILABLE
using Meta.XR.MRUtilityKit;
#endif

#pragma warning disable CS0618, CS0414 // Suppress obsolete API & assigned inspector field warnings

public class CustomLaserPointer : MonoBehaviour
{
    [Header("Dual Pointer Anchors")]
    [SerializeField]
    private Transform rightControllerAnchor;

    [SerializeField]
    private Transform leftControllerAnchor;

    [SerializeField]
    private TextMeshProUGUI displayText = null;

    [Header("Controller Button Actions")]
    [SerializeField]
    private OVRInput.RawButton meshRenderToggleAction = OVRInput.RawButton.RIndexTrigger;

    [SerializeField]
    private OVRInput.RawButton objectsToggleAction = OVRInput.RawButton.RHandTrigger;

    [SerializeField]
    private OVRInput.RawButton restoreObjectsAction = OVRInput.RawButton.B;

    [Header("Line Render Settings")]
    [SerializeField]
    private float lineWidth = 0.015f;

    [SerializeField]
    private float lineMaxLength = 50f;

    private RaycastHit rightHit;
    private RaycastHit leftHit;
    private LineRenderer rightLineRenderer;
    private LineRenderer leftLineRenderer;

    private List<GameObject> processedObjects = new List<GameObject>();

    [SerializeField]
    private MetaAdvancedFeatures.SceneUnderstanding.WindowAnchorAreaCalculator windowAreaCalculator = null;

    [Header("Hand Tracking Support (Optional)")]
    [SerializeField]
    private OVRHand rightHand = null;

    [SerializeField]
    private OVRHand leftHand = null;

    private void Awake()
    {
        // Right Laser Line Renderer
        Transform rightLineObj = transform.Find("RightLaserPointer");
        if (rightLineObj == null)
        {
            GameObject child = new GameObject("RightLaserPointer");
            child.transform.SetParent(transform, false);
            rightLineObj = child.transform;
        }

        rightLineRenderer = rightLineObj.GetComponent<LineRenderer>();
        if (rightLineRenderer == null) rightLineRenderer = rightLineObj.gameObject.AddComponent<LineRenderer>();
        rightLineRenderer.widthMultiplier = lineWidth;
        rightLineRenderer.positionCount = 2;
        rightLineRenderer.useWorldSpace = true;
        rightLineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        rightLineRenderer.startColor = Color.red;
        rightLineRenderer.endColor = Color.red;

        // Left Laser Line Renderer
        Transform leftLineObj = transform.Find("LeftLaserPointer");
        if (leftLineObj == null)
        {
            GameObject child = new GameObject("LeftLaserPointer");
            child.transform.SetParent(transform, false);
            leftLineObj = child.transform;
        }

        leftLineRenderer = leftLineObj.GetComponent<LineRenderer>();
        if (leftLineRenderer == null) leftLineRenderer = leftLineObj.gameObject.AddComponent<LineRenderer>();
        leftLineRenderer.widthMultiplier = lineWidth;
        leftLineRenderer.positionCount = 2;
        leftLineRenderer.useWorldSpace = true;
        leftLineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        leftLineRenderer.startColor = Color.red;
        leftLineRenderer.endColor = Color.red;

        if (windowAreaCalculator == null)
        {
            windowAreaCalculator = GetComponent<MetaAdvancedFeatures.SceneUnderstanding.WindowAnchorAreaCalculator>();
            if (windowAreaCalculator == null)
            {
                windowAreaCalculator = FindObjectOfType<MetaAdvancedFeatures.SceneUnderstanding.WindowAnchorAreaCalculator>();
                if (windowAreaCalculator == null)
                {
                    windowAreaCalculator = gameObject.AddComponent<MetaAdvancedFeatures.SceneUnderstanding.WindowAnchorAreaCalculator>();
                }
            }
        }

        if (GetComponent<MetaAdvancedFeatures.SceneUnderstanding.InvisibleRoomColliders>() == null)
        {
            gameObject.AddComponent<MetaAdvancedFeatures.SceneUnderstanding.InvisibleRoomColliders>();
        }

#if META_MRUK_AVAILABLE
        // Ensure MRUK singleton exists in scene to prevent MRUKGlobalContext NullReferenceException
        if (MRUK.Instance == null && FindObjectOfType<MRUK>() == null)
        {
            GameObject mrukObj = new GameObject("MRUK");
            mrukObj.AddComponent<MRUK>();
        }
#endif
    }

    void Update()
    {
        // Locate Left and Right Controller Anchors under OVRCameraRig if unassigned
        if (rightControllerAnchor == null || leftControllerAnchor == null)
        {
            GameObject rObj = GameObject.Find("RightHandAnchor");
            if (rObj != null) rightControllerAnchor = rObj.transform;

            GameObject lObj = GameObject.Find("LeftHandAnchor");
            if (lObj != null) leftControllerAnchor = lObj.transform;
        }

        // Locate Left and Right Hands if unassigned
        if (rightHand == null || leftHand == null)
        {
            OVRHand[] hands = FindObjectsOfType<OVRHand>();
            foreach (var h in hands)
            {
                if (h != null)
                {
                    if ((int)h.GetHand() == (int)OVRHand.Hand.HandRight || h.gameObject.name.ToUpper().Contains("RIGHT"))
                    {
                        rightHand = h;
                    }
                    else if ((int)h.GetHand() == (int)OVRHand.Hand.HandLeft || h.gameObject.name.ToUpper().Contains("LEFT"))
                    {
                        leftHand = h;
                    }
                }
            }
        }

        // 1. Right Pointer Pose
        Vector3 rightPos = rightControllerAnchor != null ? rightControllerAnchor.position : transform.position;
        Quaternion rightRot = rightControllerAnchor != null ? rightControllerAnchor.rotation : transform.rotation;

        if (rightHand != null && rightHand.IsTracked)
        {
            if (rightHand.PointerPose != null)
            {
                rightPos = rightHand.PointerPose.position;
                rightRot = rightHand.PointerPose.rotation;
            }
            else
            {
                rightPos = rightHand.transform.position;
                rightRot = rightHand.transform.rotation;
            }
        }

        // 2. Left Pointer Pose
        Vector3 leftPos = leftControllerAnchor != null ? leftControllerAnchor.position : (rightPos + Vector3.left * 0.3f);
        Quaternion leftRot = leftControllerAnchor != null ? leftControllerAnchor.rotation : rightRot;

        if (leftHand != null && leftHand.IsTracked)
        {
            if (leftHand.PointerPose != null)
            {
                leftPos = leftHand.PointerPose.position;
                leftRot = leftHand.PointerPose.rotation;
            }
            else
            {
                leftPos = leftHand.transform.position;
                leftRot = leftHand.transform.rotation;
            }
        }

        // Perform Raycasts for both pointers
        bool hasRightHit = Physics.Raycast(new Ray(rightPos, rightRot * Vector3.forward), out rightHit, lineMaxLength);
        bool hasLeftHit = Physics.Raycast(new Ray(leftPos, leftRot * Vector3.forward), out leftHit, lineMaxLength);

        // Virtual Plane Raycast Fallback to guarantee 100% overlay visibility on Quest in any environment
        Camera mainCam = Camera.main != null ? Camera.main : FindObjectOfType<Camera>();
        Vector3 camForward = mainCam != null ? mainCam.transform.forward : Vector3.forward;
        Vector3 camPos = mainCam != null ? mainCam.transform.position : Vector3.zero;
        Plane fallbackPlane = new Plane(-camForward, camPos + camForward * 2.0f);

        // In Unity Editor Play Mode: Cast Ray directly from Mouse Cursor position for easy testing
        if (Application.isEditor && mainCam != null)
        {
            Ray mouseRay = mainCam.ScreenPointToRay(GetMousePosition());
            if (Physics.Raycast(mouseRay, out RaycastHit mHit, lineMaxLength))
            {
                rightHit = mHit;
                hasRightHit = true;
            }
            else if (fallbackPlane.Raycast(mouseRay, out float mEnter))
            {
                rightHit.point = mouseRay.GetPoint(mEnter);
                rightHit.normal = -camForward;
                hasRightHit = true;
            }
        }
        else
        {
            if (!hasRightHit)
            {
                Ray rRay = new Ray(rightPos, rightRot * Vector3.forward);
                if (fallbackPlane.Raycast(rRay, out float enterR))
                {
                    rightHit.point = rRay.GetPoint(enterR);
                    rightHit.normal = -camForward;
                    hasRightHit = true;
                }
            }

            if (!hasLeftHit)
            {
                Ray lRay = new Ray(leftPos, leftRot * Vector3.forward);
                if (fallbackPlane.Raycast(lRay, out float enterL))
                {
                    leftHit.point = lRay.GetPoint(enterL);
                    leftHit.normal = -camForward;
                    hasLeftHit = true;
                }
            }
        }

        // Render Right Laser Line
        if (rightLineRenderer != null)
        {
            rightLineRenderer.enabled = true;
            rightLineRenderer.SetPosition(0, rightPos);
            rightLineRenderer.SetPosition(1, rightHit.point);
        }

        // Render Left Laser Line
        if (leftLineRenderer != null)
        {
            leftLineRenderer.enabled = true;
            leftLineRenderer.SetPosition(0, leftPos);
            leftLineRenderer.SetPosition(1, leftHit.point);
        }

        // Pass dual hits to WindowAreaCalculator
        if (windowAreaCalculator != null)
        {
            windowAreaCalculator.HandleDualRaycastInput(leftHit, rightHit, hasLeftHit, hasRightHit);
        }

        bool hasHit = hasRightHit || hasLeftHit;
        if (hasHit)
        {
            RaycastHit hit = hasRightHit ? rightHit : leftHit;
            GameObject objectHit = hit.transform.gameObject;

            // Check MRUK Anchor (Meta MR Utility Kit v205+) or OVRSemanticClassification
            OVRSemanticClassification classification = objectHit?.GetComponentInParent<OVRSemanticClassification>();
            string detectedLabel = string.Empty;

#if META_MRUK_AVAILABLE
            MRUKAnchor mrukAnchor = objectHit?.GetComponentInParent<MRUKAnchor>();
            if (mrukAnchor != null && mrukAnchor.AnchorLabels != null && mrukAnchor.AnchorLabels.Count > 0)
            {
                detectedLabel = mrukAnchor.AnchorLabels[0];
            }
            else
#endif
            if (classification != null && classification.Labels != null && classification.Labels.Count > 0)
            {
                detectedLabel = classification.Labels[0];
            }

            // Target label detection (Floor/Ceiling text display removed as requested)

            // Toggle Wall Face Visibility
            bool isWall = (!string.IsNullOrEmpty(detectedLabel) && detectedLabel.ToUpper().Contains("WALL")) ||
                          (classification != null && classification.Contains(OVRSceneManager.Classification.WallFace));

            if (isWall)
            {
                if (OVRInput.GetDown(objectsToggleAction))
                {
                    objectHit.SetActive(false);
                    AddProcessedObject(objectHit);
                }
                else if (OVRInput.GetDown(meshRenderToggleAction))
                {
                    MeshRenderer mr = objectHit.GetComponent<MeshRenderer>();
                    if (mr != null) mr.enabled = false;
                    AddProcessedObject(objectHit);
                }
            }
        }

        // Restore all objects to original state
        if (OVRInput.GetDown(restoreObjectsAction) && processedObjects.Count > 0)
        { 
            foreach(var processObject in processedObjects)
            {
                if (processObject != null)
                {
                    MeshRenderer mr = processObject.GetComponent<MeshRenderer>();
                    if (mr != null) mr.enabled = true;
                    processObject.SetActive(true);
                }
            }
            processedObjects.Clear();
        }
    }

    private void AddProcessedObject(GameObject objectHit)
    {
        if (!processedObjects.Contains(objectHit))
        {
            processedObjects.Add(objectHit);
        }
    }

    private Vector3 GetMousePosition()
    {
        try
        {
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Mouse.current != null)
            {
                return UnityEngine.InputSystem.Mouse.current.position.ReadValue();
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.mousePosition;
#endif
        }
        catch (System.Exception) { }
        return new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);
    }
}

#pragma warning restore CS0618
