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
    public float barHeight      = 2.5f;
    public float barDepth       = 3f;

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
        signInUI = PatientSignInUI.Create(
            "PATIENT SIGN-IN (BASELINE — RECOMMENDED CLINICALLY)",
            "START BASELINE",
            showEyeSelection: false,
            patientID, patientName, patientAge,
            defaultEye: "both",
            OnSignInComplete);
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

        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bar.name = "StickBar";
        bar.transform.position   = new Vector3(0, barHeight + 0.025f, barDepth);
        bar.transform.localScale = new Vector3(barWidth + 0.3f, 0.05f, 0.05f);
        bar.GetComponent<Renderer>().material.color = new Color(0.15f, 0.1f, 0.05f);
        Destroy(bar.GetComponent<Collider>());

        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "CatchRing";
        ring.transform.position   = new Vector3(0, 0.5f, barDepth);
        ring.transform.localScale = new Vector3(2f, 0.02f, 2f);
        ring.GetComponent<Renderer>().material.color = new Color(0.9f, 0.6f, 0.1f);
        Destroy(ring.GetComponent<Collider>());
        StickController.ringY = 0.5f;
    }

    void OnSignInComplete(PatientSignInResult result)
    {
        patientID = result.patientID;
        patientName = result.patientName;
        patientAge = result.patientAge;

        signInUI.Destroy();
        signInUI = null;

        stickPool.Initialize(stickPrefab, numberOfSticks + 2, StickController.GameMode.Baseline);
        CreateUI();
        StartCoroutine(RunBaselineTest());
    }

    void CreateUI()
    {
        Canvas canvas = VRUIHelper.CreateWorldCanvas("BaselineCanvas", 2f, new Vector2(900f, 200f));
        uiCanvas = canvas.gameObject;

        GameObject headerPanel = new GameObject("HeaderPanel");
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

        endScreenPanel = VRUIHelper.CreatePanel(canvas.transform, new Vector2(620f, 400f));
        endScreenPanel.SetActive(false);
        endText = VRUIHelper.CreateText(endScreenPanel.transform,
            "", 26, Vector2.zero, new Vector2(580f, 360f), TextAnchor.MiddleCenter);
    }

    IEnumerator RunBaselineTest()
    {
        if (ProceduralAudio.Instance == null)
            new GameObject("ProceduralAudio").AddComponent<ProceduralAudio>();

        Debug.Log("=== PHASE 1: Both Eyes Open ===");
        if (phaseText != null) phaseText.text = "PHASE 1: Both Eyes Open";
        yield return StartCoroutine(RunPhase(StickController.EyeTarget.Both));

        Debug.Log("=== PHASE 2: Right Eye Test ===");
        if (phaseText != null) phaseText.text = "PHASE 2: Right Eye Test (Red Filter)";
        yield return StartCoroutine(RunPhase(StickController.EyeTarget.RightEye));

        Debug.Log("=== PHASE 3: Left Eye Test ===");
        if (phaseText != null) phaseText.text = "PHASE 3: Left Eye Test (Cyan Filter)";
        yield return StartCoroutine(RunPhase(StickController.EyeTarget.LeftEye));

        AnalyseAndSave();
        ShowEndScreen();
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
        float spacing = barWidth / (numberOfSticks - 1);
        Vector3 scale = new Vector3(0.06f, 0.35f, 0.06f);

        for (int i = 0; i < numberOfSticks; i++)
        {
            float x = -barWidth / 2f + i * spacing;
            float z = barDepth;
            Vector3 pos = new Vector3(x, barHeight - 0.34f, z);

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
        if (endScreenPanel != null)
        {
            endScreenPanel.SetActive(true);
            endText.text = "Baseline Test Complete!\n\n" +
                           "Weaker eye saved for therapy.\n" +
                           "Therapy will auto-target that eye (~60% stick bias,\n" +
                           "adaptive contrast, progress vs baseline).\n\n" +
                           "Report Saved Successfully.";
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
