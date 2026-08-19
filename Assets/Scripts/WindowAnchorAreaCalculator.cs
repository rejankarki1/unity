using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

#if META_MRUK_AVAILABLE
using Meta.XR.MRUtilityKit;
#endif

#pragma warning disable CS0414, CS0618 // Suppress assigned serialized field & API deprecation warnings

namespace MetaAdvancedFeatures.SceneUnderstanding
{
    /// <summary>
    /// Combined Senior Unity XR Component for Meta Horizon OS (Quest) Mixed Reality.
    /// Handles anchoring diagonal points on Wall/Window surfaces, calculating surface dimensions, 
    /// generating 2D green planar overlays flat on the physical wall mesh (eliminating Z-fighting),
    /// and rendering floating dimension UI text panel at the side.
    /// Supports Touch Controllers, Dual Pointers, and Bare-Hand Index Pinch Gestures.
    /// </summary>
    public class WindowAnchorAreaCalculator : MonoBehaviour
    {
        [Header("UI & Visual Feedback")]
        [SerializeField] private TextMeshProUGUI displayText = null;
        [SerializeField] private GameObject anchorMarkerPrefab = null;
        [SerializeField] private GameObject overlayPrefab = null;

        [Header("Z-Fighting & Offset Settings")]
        [SerializeField] private float zFightingOffset = 0.005f; // 5mm offset along wall normal

        [Header("Controller Actions")]
        [SerializeField] private OVRInput.RawButton setAnchorPointAction = OVRInput.RawButton.RIndexTrigger;
        [SerializeField] private OVRInput.RawButton clearAnchorsAction = OVRInput.RawButton.B;

        [Header("Overlay Lifecycle Events")]
        public UnityEngine.Events.UnityEvent<WindowAreaResult> onOverlayCreatedEvent;
        public UnityEngine.Events.UnityEvent onOverlayClearedEvent;

        public event System.Action<WindowAreaResult> OnOverlayCreated;
        public event System.Action OnOverlayCleared;

        [Header("Hand Tracking Action Support")]
        [SerializeField] private OVRHand rightHand = null;

        [Header("Anchor Point Markers")]
        private GameObject markerPoint1 = null;
        private GameObject markerPoint2 = null;
        private Vector3 point1Pos;
        private Vector3 point2Pos;
        private Vector3 savedNormal = Vector3.forward;
        private bool hasPoint1 = false;
        private bool hasPoint2 = false;

        [Header("Multi-Overlay Support")]
        private List<GameObject> createdOverlaysList = new List<GameObject>();
        public int CreatedOverlayCount => createdOverlaysList.Count;
        public IReadOnlyList<GameObject> CreatedOverlays => createdOverlaysList.AsReadOnly();

        private LineRenderer diagonalLineRenderer;
        private LineRenderer rectOutlineRenderer;
        private GameObject windowMeshOverlayObj = null;
        private GameObject worldAreaTextObj = null;
        private bool wasPinching = false;
        private bool justLockedThisFrame = false;

        // Custom GREEN materials cached for reuse
        private Material greenOverlayMaterial;
        private Material greenOutlineMaterial;

        public struct WindowAreaResult
        {
            public Vector3 point1;
            public Vector3 point2;
            public float width;
            public float height;
            public float breadth => width;
            public float diagonalLength;
            public float areaSqMeters;
            public float areaSqFeet;
        }

        private void Awake()
        {
            // Initialize BROWN materials with 3D MeshRenderer compatible shaders for Quest builds
            Shader shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Mobile/Unlit (Supports Lightmap)");

            greenOverlayMaterial = new Material(shader);
            greenOverlayMaterial.color = new Color(0.55f, 0.27f, 0.07f, 0.55f); // Semi-transparent warm Brown 2D Plane
            greenOverlayMaterial.renderQueue = 3000; // Transparent queue over room geometry

            if (greenOverlayMaterial.HasProperty("_Cull"))
            {
                greenOverlayMaterial.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off); // Double-sided
            }
            if (greenOverlayMaterial.HasProperty("_ZWrite"))
            {
                greenOverlayMaterial.SetInt("_ZWrite", 0); // Prevent depth clipping
            }

            greenOutlineMaterial = new Material(shader);
            greenOutlineMaterial.color = new Color(0.85f, 0.45f, 0.15f, 1.0f); // Solid Warm Brown border frame outline
            greenOutlineMaterial.renderQueue = 3100;
            if (greenOutlineMaterial.HasProperty("_Cull"))
            {
                greenOutlineMaterial.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            }

            // Set up LineRenderer for drawing the diagonal line (disabled)
            Transform lineObj = transform.Find("DiagonalLineRenderer");
            if (lineObj == null)
            {
                GameObject child = new GameObject("DiagonalLineRenderer");
                child.transform.SetParent(transform, false);
                lineObj = child.transform;
            }

            diagonalLineRenderer = lineObj.GetComponent<LineRenderer>();
            if (diagonalLineRenderer == null)
            {
                diagonalLineRenderer = lineObj.gameObject.AddComponent<LineRenderer>();
            }

            diagonalLineRenderer.widthMultiplier = 0.015f;
            diagonalLineRenderer.positionCount = 0;
            diagonalLineRenderer.useWorldSpace = true;
            diagonalLineRenderer.material = greenOutlineMaterial;
            diagonalLineRenderer.startColor = Color.green;
            diagonalLineRenderer.endColor = Color.green;

            // Set up LineRenderer for the 4-corner rectangular border outline
            Transform rectLineObj = transform.Find("RectOutlineRenderer");
            if (rectLineObj == null)
            {
                GameObject child = new GameObject("RectOutlineRenderer");
                child.transform.SetParent(transform, false);
                rectLineObj = child.transform;
            }

            rectOutlineRenderer = rectLineObj.GetComponent<LineRenderer>();
            if (rectOutlineRenderer == null)
            {
                rectOutlineRenderer = rectLineObj.gameObject.AddComponent<LineRenderer>();
            }

            rectOutlineRenderer.widthMultiplier = 0.02f;
            rectOutlineRenderer.positionCount = 0;
            rectOutlineRenderer.useWorldSpace = true;
            rectOutlineRenderer.material = greenOutlineMaterial;
            rectOutlineRenderer.startColor = Color.green;
            rectOutlineRenderer.endColor = Color.green;
        }

        private void Start()
        {
            // Ensure mesh renderers in scene have colliders for raycasting
            MeshRenderer[] renderers = FindObjectsOfType<MeshRenderer>();
            foreach (var rend in renderers)
            {
                if (rend != null && rend.GetComponent<Collider>() == null)
                {
                    rend.gameObject.AddComponent<MeshCollider>();
                }
            }
        }

        /// <summary>
        /// Specification Method Signature:
        /// Creates a flat rectangular overlay on a physical wall using two diagonal points.
        /// </summary>
        /// <param name="pointA">First corner point clicked on the wall mesh</param>
        /// <param name="pointB">Opposite diagonal corner point clicked on the wall mesh</param>
        /// <param name="wallNormal">Surface normal vector of the wall mesh</param>
        /// <param name="overlayPrefab">Optional prefab to instantiate as overlay</param>
        /// <returns>The instantiated or updated overlay GameObject</returns>
        public GameObject CreateWallOverlay(Vector3 pointA, Vector3 pointB, Vector3 wallNormal, GameObject overlayPrefab = null)
        {
            GameObject prefabToUse = overlayPrefab != null ? overlayPrefab : this.overlayPrefab;

            // Calculate 3D midpoint
            Vector3 midPoint = (pointA + pointB) * 0.5f;

            // Calculate rotation aligned with wall normal & world UP
            Vector3 upVector = Vector3.up;
            if (Mathf.Abs(Vector3.Dot(wallNormal, upVector)) > 0.95f)
            {
                upVector = Vector3.forward;
            }

            Quaternion overlayRotation = Quaternion.LookRotation(wallNormal, upVector);

            Vector3 localRight = overlayRotation * Vector3.right;
            Vector3 localUp = overlayRotation * Vector3.up;

            Vector3 diagonalVector = pointB - pointA;
            float width = Mathf.Abs(Vector3.Dot(diagonalVector, localRight));
            float height = Mathf.Abs(Vector3.Dot(diagonalVector, localUp));

            width = Mathf.Max(width, 0.01f);
            height = Mathf.Max(height, 0.01f);

            Vector3 finalPosition = midPoint + (wallNormal * zFightingOffset);

            GameObject spawnedOverlay;
            if (prefabToUse != null)
            {
                spawnedOverlay = Instantiate(prefabToUse, finalPosition, overlayRotation);
                spawnedOverlay.transform.localScale = new Vector3(width, height, 1f);
                spawnedOverlay.SetActive(true);
            }
            else
            {
                CreateOrUpdateWindowMeshOverlay(pointA, pointB, wallNormal);
                spawnedOverlay = windowMeshOverlayObj;
            }

            float areaSqMeters = width * height;
            float areaSqFeet = areaSqMeters * 10.7639f;

            string widthFtIn = ConvertMetersToFeetInches(width);
            string heightFtIn = ConvertMetersToFeetInches(height);

            Debug.Log($"[WindowAnchorAreaCalculator] Wall Overlay Created:\n" +
                      $" - Position: {finalPosition}\n" +
                      $" - Width:  {widthFtIn} ({width:F2} m)\n" +
                      $" - Height: {heightFtIn} ({height:F2} m)\n" +
                      $" - Area:   {areaSqFeet:F2} sq ft ({areaSqMeters:F2} m²)");

            return spawnedOverlay;
        }

        /// <summary>
        /// Handles dual raycast input from both Left and Right pointers simultaneously.
        /// </summary>
        public void HandleDualRaycastInput(RaycastHit leftHit, RaycastHit rightHit, bool hasLeftHit, bool hasRightHit)
        {
            Color brownDotColor = new Color(0.85f, 0.45f, 0.15f, 1f);

            bool leftTrigger = OVRInput.GetDown(OVRInput.RawButton.LIndexTrigger) || OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger);
            bool rightTrigger = OVRInput.GetDown(OVRInput.RawButton.RIndexTrigger) || OVRInput.GetDown(OVRInput.Button.SecondaryIndexTrigger) || OVRInput.GetDown(OVRInput.Button.One) || OVRInput.GetDown(OVRInput.Button.Three);
            bool anyTriggerOrClick = leftTrigger || rightTrigger || IsMouseOrKeyboardTriggerPressed() || IsIndexPinching();
            bool clearPressed = OVRInput.GetDown(clearAnchorsAction) || OVRInput.GetDown(OVRInput.RawButton.B) || OVRInput.GetDown(OVRInput.Button.Two);

            if (clearPressed)
            {
                ClearAnchors();
                return;
            }

            // 1. If boundary is locked, display overlay until a SUBSEQUENT trigger click resets & clears
            if (hasPoint1 && hasPoint2)
            {
                CreateOrMoveMarker(ref markerPoint1, point1Pos, brownDotColor);
                CreateOrMoveMarker(ref markerPoint2, point2Pos, brownDotColor);
                CreateOrUpdateWindowMeshOverlay(point1Pos, point2Pos, savedNormal);

                if (justLockedThisFrame)
                {
                    justLockedThisFrame = false;
                    return; // Protect same-frame trigger click from resetting immediately!
                }

                if (anyTriggerOrClick)
                {
                    ClearAnchors();
                    RaycastHit activeHit = hasRightHit ? rightHit : (hasLeftHit ? leftHit : rightHit);
                    point1Pos = activeHit.point;
                    savedNormal = activeHit.normal;
                    hasPoint1 = true;
                    CreateOrMoveMarker(ref markerPoint1, point1Pos, brownDotColor);

                    if (displayText != null)
                    {
                        displayText.text = "<b>NEW OVERLAY - POINT 1 ANCHORED</b>\nAim at opposite diagonal corner & pull trigger/pinch for Point 2.";
                    }
                }
                else if (OVRInput.GetDown(clearAnchorsAction) || OVRInput.GetDown(OVRInput.RawButton.B) || OVRInput.GetDown(OVRInput.Button.Two))
                {
                    ClearAnchors();
                }
                return;
            }

            // 2. Dual pointer live preview mode before locking Point 1 & 2 together
            if (hasLeftHit && hasRightHit && !hasPoint1 && !hasPoint2)
            {
                CreateOrMoveMarker(ref markerPoint1, leftHit.point, brownDotColor);
                CreateOrMoveMarker(ref markerPoint2, rightHit.point, brownDotColor);
                CreateOrUpdateWindowMeshOverlay(leftHit.point, rightHit.point, leftHit.normal);

                if (anyTriggerOrClick)
                {
                    point1Pos = leftHit.point;
                    point2Pos = rightHit.point;
                    savedNormal = leftHit.normal;
                    hasPoint1 = true;
                    hasPoint2 = true;

                    CalculateAndDisplayArea(savedNormal);
                }
                return;
            }

            // 3. Single pointer sequential click mode (Point 1 then Point 2)
            if (hasRightHit) HandleRaycastInput(rightHit);
            else if (hasLeftHit) HandleRaycastInput(leftHit);
        }

        /// <summary>
        /// Raycast input handler for anchoring Point 1 and Point 2 on wall surfaces.
        /// </summary>
        public void HandleRaycastInput(RaycastHit hit)
        {
            bool triggerPressed = OVRInput.GetDown(setAnchorPointAction) || 
                                  OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger) || 
                                  OVRInput.GetDown(OVRInput.Button.SecondaryIndexTrigger) || 
                                  OVRInput.GetDown(OVRInput.RawButton.RIndexTrigger) || 
                                  OVRInput.GetDown(OVRInput.RawButton.LIndexTrigger) || 
                                  OVRInput.GetDown(OVRInput.Button.One) ||
                                  OVRInput.GetDown(OVRInput.Button.Three) ||
                                  OVRInput.GetDown(OVRInput.Button.PrimaryHandTrigger) ||
                                  OVRInput.GetDown(OVRInput.Button.SecondaryHandTrigger) ||
                                  IsMouseOrKeyboardTriggerPressed();

            bool currentPinchState = IsIndexPinching();

            if (currentPinchState && !wasPinching)
            {
                triggerPressed = true;
            }
            wasPinching = currentPinchState;

            Color brownDotColor = new Color(0.85f, 0.45f, 0.15f, 1f);

            if (triggerPressed)
            {
                if (!hasPoint1)
                {
                    point1Pos = hit.point;
                    savedNormal = hit.normal;
                    hasPoint1 = true;
                    CreateOrMoveMarker(ref markerPoint1, point1Pos, brownDotColor);

                    if (displayText != null)
                    {
                        displayText.text = "<b>POINT 1 ANCHORED</b>\nAim at opposite diagonal corner & pull trigger/pinch for Point 2.";
                    }
                }
                else if (!hasPoint2)
                {
                    point2Pos = hit.point;
                    savedNormal = hit.normal;
                    hasPoint2 = true;
                    CreateOrMoveMarker(ref markerPoint2, point2Pos, brownDotColor);

                    CalculateAndDisplayArea(savedNormal);
                }
                else
                {
                    ClearAnchors();
                    point1Pos = hit.point;
                    savedNormal = hit.normal;
                    hasPoint1 = true;
                    CreateOrMoveMarker(ref markerPoint1, point1Pos, brownDotColor);

                    if (displayText != null)
                    {
                        displayText.text = "<b>NEW OVERLAY - POINT 1 ANCHORED</b>\nAim at opposite diagonal corner & pull trigger/pinch for Point 2.";
                    }
                }
            }

            // Live preview 2D planar brown rectangle while targeting second diagonal point
            if (hasPoint1 && !hasPoint2)
            {
                CreateOrMoveMarker(ref markerPoint2, hit.point, brownDotColor);

                if (diagonalLineRenderer != null) diagonalLineRenderer.positionCount = 0;

                CreateOrUpdateWindowMeshOverlay(point1Pos, hit.point, hit.normal);

                Vector3 currentDiag = hit.point - point1Pos;
                float currentDiagDist = currentDiag.magnitude;

                Vector3 upAxis = Vector3.up;
                if (Mathf.Abs(Vector3.Dot(hit.normal, upAxis)) > 0.9f) upAxis = Vector3.forward;
                Vector3 rightAxis = Vector3.Cross(upAxis, hit.normal).normalized;
                upAxis = Vector3.Cross(hit.normal, rightAxis).normalized;

                float liveB = Mathf.Abs(Vector3.Dot(currentDiag, rightAxis));
                float liveH = Mathf.Abs(Vector3.Dot(currentDiag, upAxis));
                float liveArea = liveB * liveH;
                float liveSqFt = liveArea * 10.7639f;

                if (displayText != null)
                {
                    displayText.text = $"<b>MEASURING WINDOW AREA...</b>\n" +
                                     $"<b>Breadth / Width:</b> {ConvertMetersToFeetInches(liveB)}\n" +
                                     $"<b>Height:</b> {ConvertMetersToFeetInches(liveH)}\n" +
                                     $"<b>Area:</b> {liveSqFt:F2} sq ft\n" +
                                     $"<i>(Pull trigger / Pinch to lock Point 2)</i>";
                }
            }

            if (OVRInput.GetDown(clearAnchorsAction) || OVRInput.GetDown(OVRInput.RawButton.B) || OVRInput.GetDown(OVRInput.Button.Two))
            {
                ClearAnchors();
            }

            if (hasPoint1 && hasPoint2)
            {
                if (diagonalLineRenderer != null) diagonalLineRenderer.positionCount = 0;
                CreateOrUpdateWindowMeshOverlay(point1Pos, point2Pos, savedNormal);
            }
            else if (!hasPoint1)
            {
                if (diagonalLineRenderer != null) diagonalLineRenderer.positionCount = 0;
            }
        }

        /// <summary>
        /// Calculates width, height, and area, rendering the 2D green planar overlay flat on the surface.
        /// </summary>
        public WindowAreaResult CalculateAndDisplayArea(Vector3 surfaceNormal)
        {
            justLockedThisFrame = true;
            if (!hasPoint1 || !hasPoint2) return default;

            Vector3 diagonalVec = point2Pos - point1Pos;
            float diagDist = diagonalVec.magnitude;

            Vector3 upAxis = Vector3.up;
            if (Mathf.Abs(Vector3.Dot(surfaceNormal, upAxis)) > 0.9f)
            {
                upAxis = Vector3.forward;
            }

            Vector3 rightAxis = Vector3.Cross(upAxis, surfaceNormal).normalized;
            upAxis = Vector3.Cross(surfaceNormal, rightAxis).normalized;

            float breadth = Mathf.Abs(Vector3.Dot(diagonalVec, rightAxis));
            float height = Mathf.Abs(Vector3.Dot(diagonalVec, upAxis));
            float areaM2 = breadth * height;
            float areaSqFt = areaM2 * 10.7639f;

            CreateOrUpdateWindowMeshOverlay(point1Pos, point2Pos, surfaceNormal);

            WindowAreaResult result = new WindowAreaResult
            {
                point1 = point1Pos,
                point2 = point2Pos,
                width = breadth,
                height = height,
                diagonalLength = diagDist,
                areaSqMeters = areaM2,
                areaSqFeet = areaSqFt
            };

            if (displayText != null)
            {
                displayText.text = $"<b>GREEN WINDOW RECTANGLE ANCHORED</b>\n" +
                                 $"<b>Height:</b> {ConvertMetersToFeetInches(height)}\n" +
                                 $"<b>Breadth / Width:</b> {ConvertMetersToFeetInches(breadth)}\n" +
                                 $"<b>Area:</b> {areaSqFt:F2} sq ft\n" +
                                 $"<i>(Press B / Y to clear & anchor new window)</i>";
            }

            OnOverlayCreated?.Invoke(result);
            if (onOverlayCreatedEvent != null) onOverlayCreatedEvent.Invoke(result);

            SaveCurrentOverlayAsPermanent();

            return result;
        }

        /// <summary>
        /// Converts meters to Feet and Inches string (e.g. "6 ft 11 in").
        /// </summary>
        public static string ConvertMetersToFeetInches(float meters)
        {
            float totalInches = meters * 39.3701f;
            int feet = Mathf.FloorToInt(totalInches / 12f);
            int inches = Mathf.RoundToInt(totalInches - (feet * 12));
            if (inches >= 12)
            {
                feet += 1;
                inches = 0;
            }
            return $"{feet} ft {inches} in";
        }

        public static string FormatMetersToFeetInches(float meters) => ConvertMetersToFeetInches(meters);

        /// <summary>
        /// Generates procedural 2D brown planar rectangular mesh overlay flat on the wall surface using two diagonal points.
        /// </summary>
        private void CreateOrUpdateWindowMeshOverlay(Vector3 p1, Vector3 p2, Vector3 wallNormal)
        {
            if (windowMeshOverlayObj == null)
            {
                windowMeshOverlayObj = new GameObject("GreenWindowPlaneOverlay");
                windowMeshOverlayObj.transform.SetParent(transform, false);
                windowMeshOverlayObj.AddComponent<MeshFilter>();
                MeshRenderer mr = windowMeshOverlayObj.AddComponent<MeshRenderer>();
                mr.material = greenOverlayMaterial;
            }
            windowMeshOverlayObj.SetActive(true);

            // Disable interior diagonal line renderer so only the 4-corner rectangular frame outline is visible
            if (diagonalLineRenderer != null)
            {
                diagonalLineRenderer.positionCount = 0;
            }

            // 1. Force wall normal to be horizontal (XZ plane) so rectangle & text stay perfectly upright on vertical walls
            Vector3 horizNormal = new Vector3(wallNormal.x, 0f, wallNormal.z).normalized;
            if (horizNormal.sqrMagnitude < 0.01f)
            {
                horizNormal = Vector3.forward;
            }

            Vector3 centerPoint = (p1 + p2) * 0.5f;
            Quaternion overlayRotation = Quaternion.LookRotation(horizNormal, Vector3.up);

            windowMeshOverlayObj.transform.position = centerPoint + (horizNormal * zFightingOffset);
            windowMeshOverlayObj.transform.rotation = overlayRotation;

            // 2. Project Diagonal Distance onto local right (width) and vertical Y (height)
            Vector3 diagonal = p2 - p1;
            float widthMeters = Mathf.Abs(Vector3.Dot(diagonal, windowMeshOverlayObj.transform.right));
            float heightMeters = Mathf.Abs(diagonal.y); // Exact vertical height along world Y!

            float halfW = widthMeters * 0.5f;
            float halfH = heightMeters * 0.5f;

            // 3. Build Quad Mesh in local space centered at origin (X, Y, 0)
            MeshFilter mf = windowMeshOverlayObj.GetComponent<MeshFilter>();
            Mesh mesh = mf.sharedMesh;
            if (mesh == null)
            {
                mesh = new Mesh();
                mesh.name = "ProceduralWallOverlayMesh";
                mf.sharedMesh = mesh;
            }

            Vector3[] vertices = new Vector3[]
            {
                new Vector3(-halfW, -halfH, 0f),
                new Vector3(halfW, -halfH, 0f),
                new Vector3(halfW, halfH, 0f),
                new Vector3(-halfW, halfH, 0f)
            };

            int[] triangles = new int[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 }; // Double-sided quad mesh
            Vector2[] uvs = new Vector2[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            Vector3[] normals = new Vector3[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uvs;
            mesh.normals = normals;
            mesh.RecalculateBounds();

            // 4. Render 4-corner border frame outline in world space
            if (rectOutlineRenderer != null)
            {
                rectOutlineRenderer.enabled = true;
                rectOutlineRenderer.useWorldSpace = true;
                rectOutlineRenderer.positionCount = 5;

                Vector3 w0 = windowMeshOverlayObj.transform.TransformPoint(vertices[0]);
                Vector3 w1 = windowMeshOverlayObj.transform.TransformPoint(vertices[1]);
                Vector3 w2 = windowMeshOverlayObj.transform.TransformPoint(vertices[2]);
                Vector3 w3 = windowMeshOverlayObj.transform.TransformPoint(vertices[3]);

                rectOutlineRenderer.SetPosition(0, w0);
                rectOutlineRenderer.SetPosition(1, w1);
                rectOutlineRenderer.SetPosition(2, w2);
                rectOutlineRenderer.SetPosition(3, w3);
                rectOutlineRenderer.SetPosition(4, w0);
            }

            // 5. Imperial Metric Conversions ("W: Xft Yin | H: Xft Yin | Area: X sq ft")
            string widthFtIn = ConvertMetersToFeetInches(widthMeters);
            string heightFtIn = ConvertMetersToFeetInches(heightMeters);
            float areaSqFt = (widthMeters * heightMeters) * 10.7639f;

            // 6. Display floating dimension panel (2" height = 0.0508m) positioned at the LEFT CORNER of the window rectangle overlay
            float badgeHeight = 0.0508f; // 2 inches = 0.0508m height
            float badgeHalfHeight = badgeHeight * 0.5f;
            Vector3 textPosLeftCorner = windowMeshOverlayObj.transform.TransformPoint(new Vector3(-halfW - 0.25f, halfH - badgeHalfHeight, -0.05f));

            if (hasPoint1 && hasPoint2)
            {
                if (worldAreaTextObj == null)
                {
                    worldAreaTextObj = new GameObject("WorldAreaTextOverlay");
                    worldAreaTextObj.transform.SetParent(transform, false);

                    // Compact background dark badge plate (2 inches = 0.0508m tall) behind text
                    GameObject bgPlate = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    bgPlate.name = "TextBackgroundPlate";
                    bgPlate.transform.SetParent(worldAreaTextObj.transform, false);
                    bgPlate.transform.localPosition = new Vector3(0f, 0f, 0.005f); // Slightly behind text
                    bgPlate.transform.localScale = new Vector3(1.4f, badgeHeight, 1.0f); // 2" tall badge plate
                    Destroy(bgPlate.GetComponent<Collider>());
                    
                    MeshRenderer bgRend = bgPlate.GetComponent<MeshRenderer>();
                    Material bgMat = new Material(Shader.Find("Sprites/Default"));
                    bgMat.color = new Color(0.06f, 0.06f, 0.10f, 0.90f); // Dark contrast badge
                    bgMat.renderQueue = 3100; // Render in front of rectangular overlay plane
                    if (bgMat.HasProperty("_Cull")) bgMat.SetInt("_Cull", 0);
                    bgRend.material = bgMat;

                    TextMeshPro tmp = worldAreaTextObj.AddComponent<TextMeshPro>();
                    if (TMP_Settings.defaultFontAsset != null)
                    {
                        tmp.font = TMP_Settings.defaultFontAsset;
                    }
                    else
                    {
                        tmp.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
                    }
                    tmp.fontSize = 0.55f; // Sleek 2" height font
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.color = Color.white;
                    tmp.rectTransform.sizeDelta = new Vector2(2.8f, badgeHeight);

                    if (tmp.fontMaterial != null && tmp.fontMaterial.HasProperty("_Cull"))
                    {
                        tmp.fontMaterial.SetInt("_Cull", 0); // Double-sided rendering
                    }
                }

                worldAreaTextObj.SetActive(true);
                worldAreaTextObj.transform.position = textPosLeftCorner;

                // Rotate text by 180 degrees so it is non-inverted and reads correctly facing out toward user
                worldAreaTextObj.transform.rotation = windowMeshOverlayObj.transform.rotation * Quaternion.Euler(0, 180f, 0);

                TextMeshPro worldText = worldAreaTextObj.GetComponent<TextMeshPro>();
                if (worldText != null)
                {
                    worldText.fontSize = 0.55f;
                    worldText.text = $"<color=#00FFFF><b>W:</b> {widthFtIn}</color> | <color=#00FFFF><b>H:</b> {heightFtIn}</color> | <color=#00FF7F><b>Area:</b> {areaSqFt:F1} sq ft</color>";

                    if (worldText.fontMaterial != null && worldText.fontMaterial.HasProperty("_Cull"))
                    {
                        worldText.fontMaterial.SetInt("_Cull", 0);
                    }
                }

                // Standard Unity TextMesh fallback for guaranteed 3D text rendering on Meta Quest
                TextMesh stdTextMesh = worldAreaTextObj.GetComponent<TextMesh>();
                if (stdTextMesh == null)
                {
                    stdTextMesh = worldAreaTextObj.AddComponent<TextMesh>();
                    stdTextMesh.characterSize = 0.016f;
                    stdTextMesh.fontSize = 28;
                    stdTextMesh.fontStyle = FontStyle.Bold;
                    stdTextMesh.color = new Color(1.0f, 0.85f, 0.1f, 1.0f);
                    stdTextMesh.alignment = TextAlignment.Center;
                    stdTextMesh.anchor = TextAnchor.UpperCenter; // Anchored at top so text extends 2' below the bottom boundary
                }
                else
                {
                    stdTextMesh.characterSize = 0.016f;
                    stdTextMesh.fontSize = 28;
                    stdTextMesh.anchor = TextAnchor.UpperCenter;
                }
                stdTextMesh.text = $"Breadth: {widthFtIn}  |  Height: {heightFtIn}  |  Area: {areaSqFt:F2} sq ft";
            }
            else
            {
                if (worldAreaTextObj != null) worldAreaTextObj.SetActive(false);
            }
        }

        /// <summary>
        /// Saves current window overlay & dimensions text badge as a permanent scene object, allowing multiple overlays in room.
        /// </summary>
        public GameObject SaveCurrentOverlayAsPermanent()
        {
            if (windowMeshOverlayObj == null) return null;

            GameObject container = new GameObject($"WindowOverlay_{createdOverlaysList.Count + 1}");
            container.transform.SetParent(transform, true);

            windowMeshOverlayObj.transform.SetParent(container.transform, true);
            windowMeshOverlayObj = null;

            if (worldAreaTextObj != null)
            {
                worldAreaTextObj.transform.SetParent(container.transform, true);
                worldAreaTextObj = null;
            }

            if (markerPoint1 != null) { Destroy(markerPoint1); markerPoint1 = null; }
            if (markerPoint2 != null) { Destroy(markerPoint2); markerPoint2 = null; }

            hasPoint1 = false;
            hasPoint2 = false;

            createdOverlaysList.Add(container);

            if (displayText != null)
            {
                displayText.text = $"<b>OVERLAY #{createdOverlaysList.Count} CREATED & SAVED</b>\nAim & pull trigger/pinch to set Point 1 for next overlay.";
            }

            return container;
        }

        public void ResetMeasurement()
        {
            ClearAnchors();
        }

        public void UpdateOverlayDimensions(float widthInches, float heightInches)
        {
            if (windowMeshOverlayObj == null || !hasPoint1) return;

            float widthMeters = widthInches * 0.0254f;
            float heightMeters = heightInches * 0.0254f;

            Vector3 centerPos = windowMeshOverlayObj.transform.position;
            Vector3 rightDir = windowMeshOverlayObj.transform.right;
            Vector3 upDir = Vector3.up;

            Vector3 newP1 = centerPos - (rightDir * (widthMeters * 0.5f)) + (upDir * (heightMeters * 0.5f));
            Vector3 newP2 = centerPos + (rightDir * (widthMeters * 0.5f)) - (upDir * (heightMeters * 0.5f));

            point1Pos = newP1;
            point2Pos = newP2;
            hasPoint2 = true;

            CreateOrUpdateWindowMeshOverlay(point1Pos, point2Pos, savedNormal);
        }

        public void ClearAnchors()
        {
            hasPoint1 = false;
            hasPoint2 = false;

            if (markerPoint1 != null) Destroy(markerPoint1);
            if (markerPoint2 != null) Destroy(markerPoint2);
            if (windowMeshOverlayObj != null) Destroy(windowMeshOverlayObj);
            if (worldAreaTextObj != null) Destroy(worldAreaTextObj);

            foreach (var ov in createdOverlaysList)
            {
                if (ov != null) Destroy(ov);
            }
            createdOverlaysList.Clear();

            if (diagonalLineRenderer != null) diagonalLineRenderer.positionCount = 0;
            if (rectOutlineRenderer != null) rectOutlineRenderer.positionCount = 0;
            if (displayText != null) displayText.text = string.Empty;

            OnOverlayCleared?.Invoke();
            if (onOverlayClearedEvent != null) onOverlayClearedEvent.Invoke();
        }

        private void CreateOrMoveMarker(ref GameObject marker, Vector3 position, Color color)
        {
            if (marker == null)
            {
                if (anchorMarkerPrefab != null)
                {
                    marker = Instantiate(anchorMarkerPrefab, position, Quaternion.identity);
                }
                else
                {
                    marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    marker.transform.localScale = Vector3.one * 0.04f; // 4cm planar dot marker
                    Destroy(marker.GetComponent<Collider>());
                    var mat = new Material(Shader.Find("Sprites/Default"));
                    mat.color = color;
                    marker.GetComponent<Renderer>().material = mat;
                }
            }
            marker.transform.position = position;
        }

        /// <summary>
        /// Safe input check for Mouse/Keyboard in Editor without throwing InvalidOperationException in Unity New Input System.
        /// </summary>
        private bool IsMouseOrKeyboardTriggerPressed()
        {
            try
            {
#if ENABLE_INPUT_SYSTEM
                if (UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
                {
                    return true;
                }
                if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    return true;
                }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
                if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))
                {
                    return true;
                }
#endif
            }
            catch (System.Exception)
            {
                // Fallback gracefully if Input System package is active
            }
            return false;
        }

        /// <summary>
        /// Helper to check if hand tracking index pinch gesture is active.
        /// </summary>
        private bool IsIndexPinching()
        {
            if (rightHand != null && rightHand.IsTracked && (rightHand.GetFingerIsPinching(OVRHand.HandFinger.Index) || rightHand.GetFingerPinchStrength(OVRHand.HandFinger.Index) > 0.5f))
            {
                return true;
            }

            OVRHand[] hands = FindObjectsOfType<OVRHand>();
            foreach (var h in hands)
            {
                if (h != null && h.IsTracked && (h.GetFingerIsPinching(OVRHand.HandFinger.Index) || h.GetFingerPinchStrength(OVRHand.HandFinger.Index) > 0.5f))
                {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>
    /// Component Alias for backwards compatibility with WallOverlayGenerator callers.
    /// </summary>
    public class WallOverlayGenerator : WindowAnchorAreaCalculator
    {
    }
}
