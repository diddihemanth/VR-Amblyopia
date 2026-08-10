using UnityEngine;
using System.Collections.Generic;
using UnityEngine.XR;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class VRControllerManager : MonoBehaviour
{
    public static VRControllerManager Instance;

    private Transform mainCameraTransform;
    private Transform leftHandAnchor;
    private Transform rightHandAnchor;

    private LineRenderer leftLaser;
    private LineRenderer rightLaser;

    private bool isXRActive = false;
    private bool prevLeftTrigger = false;
    private bool prevRightTrigger = false;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // VR Performance & Latency Optimization
            Application.targetFrameRate = 90;
            QualitySettings.vSyncCount = 0; // Disable VSync as VR compositor handles timing

            InitializeVRRig();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void InitializeVRRig()
    {
        // Check if HMD device is connected
        var xrDevices = new List<InputDevice>();
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.HeadMounted, xrDevices);
        if (xrDevices.Count > 0)
        {
            isXRActive = true;
            Debug.Log("[VR] Head Mounted Display detected. Initializing VR tracking node...");
        }
        else
        {
            Debug.Log("[VR] HMD not detected. Operating in standard Editor/PC mouse mode.");
        }

        // Bind main camera transform
        Camera cam = Camera.main;
        if (cam != null)
        {
            mainCameraTransform = cam.transform;
        }

        // Create Left Hand visual anchor
        GameObject leftHand = new GameObject("LeftHandAnchor");
        leftHand.transform.SetParent(transform, false);
        leftHandAnchor = leftHand.transform;

        GameObject leftSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        leftSphere.name = "LeftHandVisual";
        leftSphere.transform.SetParent(leftHandAnchor, false);
        leftSphere.transform.localScale = new Vector3(0.08f, 0.08f, 0.08f);
        leftSphere.GetComponent<Renderer>().material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        leftSphere.GetComponent<Renderer>().material.color = new Color(0.2f, 0.8f, 1f); // Cyan
        Destroy(leftSphere.GetComponent<Collider>()); // Avoid blocking raycasts

        leftLaser = leftSphere.AddComponent<LineRenderer>();
        ConfigureLaser(leftLaser, new Color(0.2f, 0.8f, 1f));

        // Create Right Hand visual anchor
        GameObject rightHand = new GameObject("RightHandAnchor");
        rightHand.transform.SetParent(transform, false);
        rightHandAnchor = rightHand.transform;

        GameObject rightSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        rightSphere.name = "RightHandVisual";
        rightSphere.transform.SetParent(rightHandAnchor, false);
        rightSphere.transform.localScale = new Vector3(0.08f, 0.08f, 0.08f);
        rightSphere.GetComponent<Renderer>().material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        rightSphere.GetComponent<Renderer>().material.color = new Color(1f, 0.2f, 0.2f); // Red
        Destroy(rightSphere.GetComponent<Collider>());

        rightLaser = rightSphere.AddComponent<LineRenderer>();
        ConfigureLaser(rightLaser, new Color(1f, 0.2f, 0.2f));
    }

    void ConfigureLaser(LineRenderer lr, Color col)
    {
        lr.startWidth = 0.015f;
        lr.endWidth = 0.005f;
        lr.useWorldSpace = true;
        
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        if (mat == null) mat = new Material(Shader.Find("Sprites/Default"));
        mat.color = col;
        lr.material = mat;
        
        // Setup glow emission
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", col * 1.5f);
    }

    void Update()
    {
        UpdateVRDevices();
    }

    void UpdateVRDevices()
    {
        // 1. Sync HMD Pose to Camera Local Position/Rotation
        if (isXRActive && mainCameraTransform != null)
        {
            var hmdDevices = new List<InputDevice>();
            InputDevices.GetDevicesAtXRNode(XRNode.CenterEye, hmdDevices);
            if (hmdDevices.Count > 0)
            {
                InputDevice hmd = hmdDevices[0];
                if (hmd.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 headPos))
                {
                    mainCameraTransform.localPosition = headPos;
                }
                if (hmd.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion headRot))
                {
                    mainCameraTransform.localRotation = headRot;
                }
            }
        }

        // 2. Sync Left Hand Node
        UpdateHand(XRNode.LeftHand, leftHandAnchor, leftLaser, ref prevLeftTrigger);

        // 3. Sync Right Hand Node
        UpdateHand(XRNode.RightHand, rightHandAnchor, rightLaser, ref prevRightTrigger);
    }

    void UpdateHand(XRNode node, Transform anchor, LineRenderer laser, ref bool prevTriggerState)
    {
        var devices = new List<InputDevice>();
        InputDevices.GetDevicesAtXRNode(node, devices);

        bool isActive = false;
        Vector3 pos = Vector3.zero;
        Quaternion rot = Quaternion.identity;
        bool triggerPressed = false;

        // Try Unity Native XR first (Controllers)
        if (devices.Count > 0)
        {
            var device = devices[0];
            isActive = true;
            if (device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 p)) pos = p;
            if (device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion r)) rot = r;
            if (device.TryGetFeatureValue(CommonUsages.triggerButton, out bool triggerDown)) triggerPressed = triggerDown;
        }
        
        // Try Meta OVRInput fallback (Bare Hands or Controllers)
        OVRInput.Controller ovrController = node == XRNode.LeftHand ? OVRInput.Controller.LHand : OVRInput.Controller.RHand;
        
        if (!isActive)
        {
            // IsControllerConnected often fails for bare hands. Just check if we are getting a valid tracked position.
            Vector3 ovrPos = OVRInput.GetLocalControllerPosition(ovrController);
            if (ovrPos != Vector3.zero)
            {
                isActive = true;
                pos = ovrPos;
                rot = OVRInput.GetLocalControllerRotation(ovrController);
            }
        }

        if (isActive)
        {
            // Meta Hand Pinch Check
            if (!triggerPressed)
            {
                // Check multiple possible Meta pinch mappings to guarantee detection
                bool pinchOne = OVRInput.Get(OVRInput.Button.One, ovrController);
                bool pinchTrigger = OVRInput.Get(OVRInput.Button.PrimaryIndexTrigger, ovrController);
                float triggerAxis = OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, ovrController);
                
                triggerPressed = pinchOne || pinchTrigger || (triggerAxis > 0.5f);
            }

            anchor.gameObject.SetActive(true);
            anchor.localPosition = pos;
            anchor.localRotation = rot;

            laser.enabled = false; // Lasers removed as requested (using Poke interaction now)

            if (triggerPressed && !prevTriggerState)
            {
                PerformLaserClick(anchor.position, anchor.forward, node);
            }

            prevTriggerState = triggerPressed;
        }
        else
        {
            // Hide if not actively connected
            anchor.gameObject.SetActive(false);
        }
    }

    void PerformLaserClick(Vector3 origin, Vector3 direction, XRNode handNode)
    {
        RaycastHit hit;
        if (Physics.Raycast(origin, direction, out hit, 20f))
        {
            StickController stick = hit.collider.GetComponent<StickController>();
            if (stick != null)
            {
                stick.CatchStick(handNode);
                Debug.Log("[VR] Catch registered via laser.");
                return;
            }
        }

        // Try UI raycast as fallback if we didn't hit a target stick
        RaycastUI(origin, direction);
    }

    void RaycastUI(Vector3 origin, Vector3 direction)
    {
        if (EventSystem.current == null) return;

        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (var canvas in canvases)
        {
            if (!canvas.gameObject.activeInHierarchy || canvas.renderMode != RenderMode.WorldSpace)
                continue;

            RectTransform rect = canvas.GetComponent<RectTransform>();
            Plane plane = new Plane(-rect.forward, rect.position);
            Ray ray = new Ray(origin, direction);

            if (plane.Raycast(ray, out float enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                Vector3 localHit = rect.InverseTransformPoint(hitPoint);

                if (rect.rect.Contains(localHit))
                {
                    if (Camera.main != null)
                    {
                        Vector2 screenPos = Camera.main.WorldToScreenPoint(hitPoint);
                        PointerEventData pointerData = new PointerEventData(EventSystem.current);
                        pointerData.position = screenPos;

                        List<RaycastResult> results = new List<RaycastResult>();
                        EventSystem.current.RaycastAll(pointerData, results);

                        foreach (var result in results)
                        {
                            GameObject hitObj = result.gameObject;

                            // Check for Buttons
                            Button btn = hitObj.GetComponentInParent<Button>();
                            if (btn != null)
                            {
                                btn.onClick.Invoke();
                                Debug.Log("[VR UI] Clicked button: " + btn.gameObject.name);
                                return;
                            }

                            // Check for InputFields
                            InputField input = hitObj.GetComponentInParent<InputField>();
                            if (input != null)
                            {
                                input.Select();
                                input.ActivateInputField();
                                Debug.Log("[VR UI] Focused input field: " + input.gameObject.name);
                                return;
                            }
                        }
                    }
                }
            }
        }
    }

    public void TriggerVibration(XRNode node, float amplitude, float duration)
    {
        var devices = new List<InputDevice>();
        InputDevices.GetDevicesAtXRNode(node, devices);
        if (devices.Count > 0)
        {
            InputDevice device = devices[0];
            HapticCapabilities capabilities;
            if (device.TryGetHapticCapabilities(out capabilities) && capabilities.supportsImpulse)
            {
                device.SendHapticImpulse(0, amplitude, duration);
            }
        }
    }

    public void SpawnScoreText(Vector3 position, string text, Color color)
    {
        GameObject textObj = new GameObject("VRFloatingText");
        textObj.transform.position = position;

        TextMesh textMesh = textObj.AddComponent<TextMesh>();
        textMesh.text = text;
        textMesh.fontSize = 24;
        textMesh.characterSize = 0.08f;
        textMesh.color = color;
        textMesh.alignment = TextAlignment.Center;
        textMesh.anchor = TextAnchor.MiddleCenter;

        // Attach dynamic float animation (faces camera, floats up and fades)
        textObj.AddComponent<FloatingTextAnimator>();
    }
}

// Inline Animation Helper Class
public class FloatingTextAnimator : MonoBehaviour
{
    private TextMesh textMesh;
    private Color startColor;
    private float age = 0f;
    private float lifetime = 1.2f;
    private Vector3 floatVelocity = new Vector3(0f, 1.2f, 0f);

    void Start()
    {
        textMesh = GetComponent<TextMesh>();
        if (textMesh != null)
        {
            startColor = textMesh.color;
        }
        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        // Face the Main Camera (Billboarding for VR)
        if (Camera.main != null)
        {
            transform.LookAt(transform.position + Camera.main.transform.rotation * Vector3.forward,
                             Camera.main.transform.rotation * Vector3.up);
        }

        // Float upwards
        transform.position += floatVelocity * Time.deltaTime;

        // Linear fade out
        age += Time.deltaTime;
        float alpha = Mathf.Clamp01(1f - (age / lifetime));
        if (textMesh != null)
        {
            textMesh.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
        }
    }
}
