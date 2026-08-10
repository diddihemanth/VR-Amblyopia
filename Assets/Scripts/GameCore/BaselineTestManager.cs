using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;

public class BaselineTestManager : MonoBehaviour
{
    public static BaselineTestManager Instance;

    [Header("Patient Info")]
    public string patientID   = "PT001";
    public string patientName = "Test Child";
    public int    patientAge  = 8;

    [Header("Prefab")]
    public GameObject stickPrefab;

    [Header("Test Settings")]
    public float phaseDuration  = 25f;
    public float spawnInterval  = 2.5f;
    public int   numberOfSticks = 6;
    public float barWidth       = 2.4f;
    public float barHeight      = 1.6f; // Lowered to shoulder height
    public float barDepth       = 0f; // Unused in arc math

    EyeData leftEye  = new EyeData();
    EyeData rightEye = new EyeData();
    EyeData bothEyes = new EyeData();

    PatientSignInUI signInUI;
    StickPool stickPool;

    GameObject uiCanvas;
    Text phaseText;
    Text timerText;
    GameObject endScreenPanel;
    Text endText;

    void Awake()
    {
        Instance = this;
        phaseDuration = 25f;

        if (Camera.main != null)
        {
            Camera.main.transform.localScale = Vector3.one;
        }

        stickPool = GetComponent<StickPool>();
        if (stickPool == null)
            stickPool = gameObject.AddComponent<StickPool>();
    }

    void Start()
    {
        if (VRControllerManager.Instance == null)
            new GameObject("VRControllerManager").AddComponent<VRControllerManager>();

        CreateEnvironment();
        
        // Step 1: Doctor Setup (PC or VR)
        DoctorSetupUI.Launch(patientID, patientName, patientAge, (result) => 
        {
            // Update local values with what the doctor typed
            patientID = result.patientID;
            patientName = result.patientName;
            patientAge = result.patientAge;

            // Step 2: Patient Clap to Start
            var gestureStart = gameObject.AddComponent<GestureStartUI>();
            gestureStart.Show("CLAP YOUR HANDS TO START", () => 
            {
                OnSignInComplete(result);
            });
        });
    }

    void CreateEnvironment()
    {
        Camera.main.backgroundColor = new Color(0.4f, 0.75f, 1.0f);
        Camera.main.clearFlags      = CameraClearFlags.Skybox;

        GameObject ground = GameObject.Find("Ground");
        if (ground != null)
        {
            Renderer r = ground.GetComponent<Renderer>();
            if (r != null)
            {
                Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = new Color(0.22f, 0.65f, 0.18f);
                r.material = mat;
            }
        }

        float radius = 0.7f;
        float angleSpread = 140f;
        float startAngle = -angleSpread / 2f;
        float angleStep = angleSpread / (numberOfSticks - 1);
        
        GameObject holdersRoot = new GameObject("ArcHolders");
        for (int i = 0; i < numberOfSticks; i++)
        {
            float angle = startAngle + (i * angleStep);
            float rad = angle * Mathf.Deg2Rad;
            float x = Mathf.Sin(rad) * radius;
            float z = Mathf.Cos(rad) * radius;
            
            GameObject holder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            holder.transform.SetParent(holdersRoot.transform);
            holder.transform.position = new Vector3(x, barHeight, z);
            holder.transform.localScale = new Vector3(0.08f, 0.2f, 0.08f);
            holder.GetComponent<Renderer>().material.color = new Color(0.1f, 0.1f, 0.1f);
            Destroy(holder.GetComponent<Collider>());
        }

        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "CatchRing";
        ring.transform.position   = new Vector3(0, 0.01f, 0f);
        ring.transform.localScale = new Vector3(2.5f, 0.01f, 2.5f);
        ring.GetComponent<Renderer>().material.color = new Color(0.1f, 0.4f, 0.8f);
        Destroy(ring.GetComponent<Collider>());
        StickController.ringY = 0.01f;
    }

    void OnSignInComplete(PatientSignInResult result)
    {
        patientID = result.patientID;
        patientName = result.patientName;
        patientAge = result.patientAge;

        if (signInUI != null)
        {
            signInUI.Destroy();
            signInUI = null;
        }

        stickPool.Initialize(stickPrefab, numberOfSticks + 2, StickController.GameMode.Baseline);
        CreateUI();
        StartCoroutine(RunBaselineTest());
        
        // Disable hand rays during gameplay to force physical reaching
        SetRaysActive(false);
    }

    void Update()
    {
        // PC TESTING: Press Space to simulate catching the active falling stick!
        if (Input.GetKeyDown(KeyCode.Space))
        {
            var sticks = Object.FindObjectsByType<StickController>(FindObjectsSortMode.None);
            foreach (var s in sticks)
            {
                if (s.gameObject.activeInHierarchy && !s.isHanging && !s.caught)
                {
                    s.CatchStick(null);
                    break;
                }
            }
        }
    }

    void SetRaysActive(bool active)
    {
        var rays = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (var r in rays)
        {
            if (r.name.Contains("ISDK_RayInteraction") && r.scene.isLoaded)
            {
                r.SetActive(active);
            }
        }
    }
    private GameObject headerPanel;

    void CreateUI()
    {
        Canvas canvas = VRUIHelper.CreateWorldCanvas("BaselineCanvas", 0.6f, new Vector2(900f, 200f));
        uiCanvas = canvas.gameObject;

        headerPanel = new GameObject("HeaderPanel");
        headerPanel.transform.SetParent(canvas.transform, false);
        RectTransform headerRect = headerPanel.AddComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0.5f, 0.5f);
        headerRect.anchorMax = new Vector2(0.5f, 0.5f);
        headerRect.pivot = new Vector2(0.5f, 0.5f);
        headerRect.anchoredPosition = Vector2.zero;
        headerRect.sizeDelta = new Vector2(860f, 120f);

        phaseText = VRUIHelper.CreateText(headerPanel.transform, "PHASE: Both Eyes Open", 32,
            new Vector2(-200f, 0f), new Vector2(420f, 60f), TextAnchor.MiddleLeft, FontStyle.Bold);
        timerText = VRUIHelper.CreateText(headerPanel.transform, "TIME: 20s", 32,
            new Vector2(200f, 0f), new Vector2(300f, 60f), TextAnchor.MiddleRight, FontStyle.Bold);

        endScreenPanel = VRUIHelper.CreatePanel(canvas.transform, new Vector2(450f, 280f));
        endScreenPanel.SetActive(false);
        endText = VRUIHelper.CreateText(endScreenPanel.transform,
            "", 24, Vector2.zero, new Vector2(420f, 250f), TextAnchor.MiddleCenter);
    }

    IEnumerator RunBaselineTest()
    {
        if (ProceduralAudio.Instance == null)
            new GameObject("ProceduralAudio").AddComponent<ProceduralAudio>();

        if (VoiceoverManager.Instance == null)
            new GameObject("VoiceoverManager").AddComponent<VoiceoverManager>();

        SetupEyeBlockers();

        Debug.Log("=== PHASE 1: Both Eyes Open ===");
        SetEyeMask(StickController.EyeTarget.Both);
        yield return StartCoroutine(PhaseTransitionCountdown("PHASE 1: Both Eyes Open", "phase1"));
        yield return StartCoroutine(RunPhase(StickController.EyeTarget.Both));

        Debug.Log("=== PHASE 2: Right Eye Test ===");
        SetEyeMask(StickController.EyeTarget.RightEye);
        yield return StartCoroutine(PhaseTransitionCountdown("PHASE 2: Right Eye Test (Red Filter)", "phase2"));
        yield return StartCoroutine(RunPhase(StickController.EyeTarget.RightEye));

        Debug.Log("=== PHASE 3: Left Eye Test ===");
        SetEyeMask(StickController.EyeTarget.LeftEye);
        yield return StartCoroutine(PhaseTransitionCountdown("PHASE 3: Left Eye Test (Cyan Filter)", "phase3"));
        yield return StartCoroutine(RunPhase(StickController.EyeTarget.LeftEye));

        AnalyseAndSave();
        SetEyeMask(StickController.EyeTarget.Both); // Clear masks at the end
        ShowEndScreen();
    }

    IEnumerator PhaseTransitionCountdown(string nextPhaseName, string voiceoverName)
    {
        if (phaseText != null) phaseText.text = "PREPARING NEXT PHASE...";

        // Play the instruction voiceover first
        if (VoiceoverManager.Instance != null)
        {
            VoiceoverManager.Instance.Play(voiceoverName);
            float len = VoiceoverManager.Instance.GetClipLength(voiceoverName);
            // Wait for the instruction to finish (with a minimum of 2 seconds)
            yield return new WaitForSeconds(Mathf.Max(2f, len + 0.5f));
        }

        // Create the massive Tekken-style countdown text
        Canvas canvas = uiCanvas.GetComponent<Canvas>();
        GameObject giantTextObj = new GameObject("GiantCountdown");
        giantTextObj.transform.SetParent(canvas.transform, false);
        var rect = giantTextObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0, 50f); // Moved up to center view
        rect.sizeDelta = new Vector2(800, 400);

        var gText = giantTextObj.AddComponent<Text>();
        gText.font = VRUIHelper.GetDefaultFont();
        gText.alignment = TextAnchor.MiddleCenter;
        gText.color = Color.yellow;
        
        string[] countdownSequence = { "3", "2", "1", "GO!" };
        string[] voiceSequence = { "3", "2", "1", "go" };

        for (int i = 0; i < countdownSequence.Length; i++)
        {
            gText.text = countdownSequence[i];
            
            // Go! is green, numbers are yellow
            gText.color = (i == 3) ? Color.green : Color.yellow;
            
            if (VoiceoverManager.Instance != null)
                VoiceoverManager.Instance.Play(voiceSequence[i]);

            // Animation Loop (Tekken style pop and shrink)
            float t = 0;
            float duration = (i == 3) ? 1.5f : 1.0f; // Go stays on screen a bit longer
            while (t < duration)
            {
                t += Time.deltaTime;
                float normalizedTime = t / duration;
                
                // Starts huge (fontSize 200) and aggressively shrinks down to 100, fading out at the very end
                float scale = Mathf.Lerp(250f, 120f, Mathf.Pow(normalizedTime, 0.5f)); // Fast shrink curve
                gText.fontSize = Mathf.RoundToInt(scale);
                
                if (normalizedTime > 0.8f)
                {
                    Color c = gText.color;
                    c.a = 1f - ((normalizedTime - 0.8f) * 5f);
                    gText.color = c;
                }
                else
                {
                    Color c = gText.color;
                    c.a = 1f;
                    gText.color = c;
                }

                yield return null;
            }
        }

        Destroy(giantTextObj);
        
        if (phaseText != null) phaseText.text = nextPhaseName;
    }

    IEnumerator RunPhase(StickController.EyeTarget eye)
    {
        List<StickController> phaseSticks = new List<StickController>();
        SpawnHangingSticks(eye, phaseSticks);
        yield return new WaitForSeconds(1.5f);

        float phaseEnd = Time.time + phaseDuration;

        while (Time.time < phaseEnd)
        {
            float remaining = Mathf.Max(0f, phaseEnd - Time.time);
            if (timerText != null)
                timerText.text = string.Format("TIME: {0:0}s", remaining);

            DropRandomStick(phaseSticks);
            yield return new WaitForSeconds(spawnInterval);

            phaseSticks.RemoveAll(s => s == null || !s.gameObject.activeInHierarchy);

            bool anyHanging = false;
            foreach (var s in phaseSticks)
            {
                if (s != null && s.isHanging)
                {
                    anyHanging = true;
                    break;
                }
            }

            if (!anyHanging && Time.time < phaseEnd)
            {
                ReturnSticks(phaseSticks);
                phaseSticks.Clear();
                yield return new WaitForSeconds(0.5f);
                SpawnHangingSticks(eye, phaseSticks);
                yield return new WaitForSeconds(1f);
            }
        }

        ReturnSticks(phaseSticks);
        yield return new WaitForSeconds(0.5f);
    }

    void SpawnHangingSticks(StickController.EyeTarget eye, List<StickController> list)
    {
        float radius = 0.7f; // Brought closer to the patient
        float angleSpread = 140f;
        float startAngle = -angleSpread / 2f;
        float angleStep = angleSpread / (numberOfSticks - 1);
        Vector3 scale = new Vector3(0.06f, 0.35f, 0.06f);

        for (int i = 0; i < numberOfSticks; i++)
        {
            float angle = startAngle + (i * angleStep);
            float rad = angle * Mathf.Deg2Rad;
            float x = Mathf.Sin(rad) * radius;
            float z = Mathf.Cos(rad) * radius;
            Vector3 pos = new Vector3(x, barHeight - 0.2f, z);

            StickController stick = stickPool.Get(pos, Quaternion.identity, scale);
            stick.targetEye = eye;
            stick.depthValue = z;
            stick.isHanging = true;
            stick.hangDuration = 999f;
            stick.fallSpeed = 2.0f;
            stick.RefreshColor();
            list.Add(stick);
        }
    }

    void DropRandomStick(List<StickController> sticks)
    {
        sticks.RemoveAll(s => s == null || !s.gameObject.activeInHierarchy);

        List<StickController> hanging = sticks.FindAll(s => s != null && s.isHanging);
        if (hanging.Count == 0) return;

        int idx = Random.Range(0, hanging.Count);
        hanging[idx].hangDuration = 0f;
    }

    void ReturnSticks(List<StickController> sticks)
    {
        foreach (var s in sticks)
        {
            if (s != null)
                stickPool.Return(s);
        }
    }

    public void RecordCatch(StickController.EyeTarget eye, float rt, float depthErr, float depth, Vector3 catchPosition, UnityEngine.XR.XRNode? handNode)
    {
        GetEyeData(eye).AddCatch(rt, depthErr);

        if (VRControllerManager.Instance != null)
        {
            if (handNode.HasValue)
                VRControllerManager.Instance.TriggerVibration(handNode.Value, 0.4f, 0.1f);
            VRControllerManager.Instance.SpawnScoreText(catchPosition, "CATCH!", Color.green);
        }

        ProceduralAudio.Instance?.PlayCatch();
        Debug.Log($"BASELINE CATCH | Eye:{eye} | RT:{rt:F3}s | DepthErr:{depthErr:F3}m");
    }

    public void RecordMiss(StickController.EyeTarget eye)
    {
        GetEyeData(eye).AddMiss();
    }

    // --- TRUE VR EYE ISOLATION ---
    GameObject vrEyeBlocker;
    Material eyeBlockerMat;

    void SetupEyeBlockers()
    {
        Camera main = Camera.main;
        if (main == null)
        {
            Debug.LogError("[EyeIsolation] Main Camera not found! Cannot create eye blockers.");
            return;
        }

        vrEyeBlocker = new GameObject("VREyeBlocker");
        vrEyeBlocker.transform.SetParent(main.transform, false);
        vrEyeBlocker.transform.localPosition = new Vector3(0, 0, 0.3f);
        vrEyeBlocker.transform.localRotation = Quaternion.identity;
        vrEyeBlocker.transform.localScale = new Vector3(2f, 2f, 1f);

        var meshFilter = vrEyeBlocker.AddComponent<MeshFilter>();
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        meshFilter.sharedMesh = quad.GetComponent<MeshFilter>().sharedMesh;
        Destroy(quad);

        var renderer = vrEyeBlocker.AddComponent<MeshRenderer>();
        Shader shader = Shader.Find("Custom/EyeBlocker");
        if (shader == null)
        {
            Debug.LogError("[EyeIsolation] Custom/EyeBlocker shader not found! Ensure it was compiled.");
            return;
        }

        eyeBlockerMat = new Material(shader);
        eyeBlockerMat.SetInt("_TargetEye", 2); // 2 = Both eyes normal
        renderer.material = eyeBlockerMat;
    }

    void SetEyeMask(StickController.EyeTarget phaseEye)
    {
        if (eyeBlockerMat == null) return;

        if (phaseEye == StickController.EyeTarget.RightEye)
        {
            // Testing Right Eye means we must black out the Left Eye (0)
            eyeBlockerMat.SetInt("_TargetEye", 0);
        }
        else if (phaseEye == StickController.EyeTarget.LeftEye)
        {
            // Testing Left Eye means we must black out the Right Eye (1)
            eyeBlockerMat.SetInt("_TargetEye", 1);
        }
        else 
        {
            // Both eyes normal
            eyeBlockerMat.SetInt("_TargetEye", 2);
        }
    }

    EyeData GetEyeData(StickController.EyeTarget eye)
    {
        switch (eye)
        {
            case StickController.EyeTarget.LeftEye:  return leftEye;
            case StickController.EyeTarget.RightEye: return rightEye;
            default:                                   return bothEyes;
        }
    }

    void AnalyseAndSave()
    {
        Debug.Log("=== BASELINE ANALYSIS ===");

        float leftScore  = CalculateScore(leftEye);
        float rightScore = CalculateScore(rightEye);
        float diff       = Mathf.Abs(leftScore - rightScore);

        string weakerEye, strongerEye, confidence;

        if (diff < 5f)
        {
            weakerEye   = "none_detected";
            strongerEye = "none_detected";
            confidence  = "low";
        }
        else if (leftScore < rightScore)
        {
            weakerEye   = "left";
            strongerEye = "right";
            confidence  = diff > 20f ? "high" : diff > 10f ? "medium" : "low";
        }
        else
        {
            weakerEye   = "right";
            strongerEye = "left";
            confidence  = diff > 20f ? "high" : diff > 10f ? "medium" : "low";
        }

        float lAcc = GetAccPct(leftEye);
        float rAcc = GetAccPct(rightEye);
        float lRT  = leftEye.catches > 0 ? leftEye.totalRT / leftEye.catches : 0f;
        float rRT  = rightEye.catches > 0 ? rightEye.totalRT / rightEye.catches : 0f;
        float lDE  = leftEye.catches > 0 ? leftEye.totalDepthErr / leftEye.catches : 0f;
        float rDE  = rightEye.catches > 0 ? rightEye.totalDepthErr / rightEye.catches : 0f;

        string report =
            $"BASELINE REPORT — {patientName} (Age {patientAge})\n" +
            $"Date: {System.DateTime.Now:yyyy-MM-dd}\n\n" +
            $"RESULT: {weakerEye.ToUpper()} EYE IS WEAKER\n" +
            $"Confidence: {confidence}\n\n" +
            $"Left Eye  — Acc:{lAcc:F1}% RT:{lRT:F3}s DE:{lDE:F2}m\n" +
            $"Right Eye — Acc:{rAcc:F1}% RT:{rRT:F3}s DE:{rDE:F2}m\n\n" +
            $"RECOMMENDATION: Begin therapy targeting {weakerEye} eye.";

        Debug.Log(report);

        BaselineResult result = new BaselineResult
        {
            patientID     = patientID,
            patientName   = patientName,
            patientAge    = patientAge,
            date          = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            isBaseline    = true,
            weakerEye     = weakerEye,
            strongerEye   = strongerEye,
            confidence    = confidence,
            leftEyeScore  = Mathf.Round(leftScore  * 10f) / 10f,
            rightEyeScore = Mathf.Round(rightScore * 10f) / 10f,
            leftAccuracy  = Mathf.Round(lAcc * 10f) / 10f,
            rightAccuracy = Mathf.Round(rAcc * 10f) / 10f,
            leftAvgRT     = Mathf.Round(lRT  * 1000f) / 1000f,
            rightAvgRT    = Mathf.Round(rRT  * 1000f) / 1000f,
            leftDepthErr  = Mathf.Round(lDE  * 100f) / 100f,
            rightDepthErr = Mathf.Round(rDE  * 100f) / 100f,
            aiReport      = report
        };

        PatientDataService.SaveBaseline(result);
    }

    float CalculateScore(EyeData eye)
    {
        if (eye.catches + eye.misses == 0) return 0f;
        float acc   = eye.catches / (float)(eye.catches + eye.misses) * 100f;
        float avgRT = eye.catches > 0 ? eye.totalRT / eye.catches : 2f;
        float avgDE = eye.catches > 0 ? eye.totalDepthErr / eye.catches : 5f;
        return Mathf.Max(0f, acc - (avgRT * 20f) - (avgDE * 5f));
    }

    float GetAccPct(EyeData e)
    {
        int t = e.catches + e.misses;
        return t > 0 ? (float)e.catches / t * 100f : 0f;
    }

    void ShowEndScreen()
    {
        if (headerPanel != null)
        {
            headerPanel.SetActive(false);
        }

        if (endScreenPanel != null)
        {
            endScreenPanel.SetActive(true);
            endText.text = "Baseline Test Complete!\n\n" +
                           "Weaker eye saved for therapy.\n" +
                           "Therapy will auto-target that eye (~60% stick bias,\n" +
                           "adaptive contrast, progress vs baseline).\n\n" +
                           "Report Saved Successfully.";
                           
            // Re-enable hand rays so they can click UI again
            SetRaysActive(true);
        }
    }
}

[System.Serializable]
public class EyeData
{
    public int   catches;
    public int   misses;
    public float totalRT;
    public float totalDepthErr;

    public void AddCatch(float rt, float de)
    {
        catches++;
        totalRT       += rt;
        totalDepthErr += de;
    }
    public void AddMiss() => misses++;
}

[System.Serializable]
public class BaselineResult
{
    public string patientID, patientName, date;
    public string weakerEye, strongerEye, confidence, aiReport;
    public int    patientAge;
    public bool   isBaseline;
    public float  leftEyeScore,  rightEyeScore;
    public float  leftAccuracy,  rightAccuracy;
    public float  leftAvgRT,     rightAvgRT;
    public float  leftDepthErr,  rightDepthErr;
}
