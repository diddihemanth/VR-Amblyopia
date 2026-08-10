using UnityEngine;
using UnityEngine.UI;

public class SessionManager : MonoBehaviour
{
    public static SessionManager Instance;

    [Header("Patient Info")]
    public string patientID   = "PT001";
    public string patientName = "Test Child";
    public int    patientAge  = 8;
    public string eyeAffected = "both";
    public bool   isBaseline  = false;
    public float  dominantEyeContrast = 1.0f;

    [Header("Clinical")]
    public bool requireBaseline = true;
    public string baselineSceneName = "BaselineScene";

    [Header("Session Settings")]
    public float sessionDuration = 180f;

    [Header("Audio Settings")]
    public AudioClip backgroundMusic;
    public AudioClip catchSFX;
    AudioSource audioSource;

    public int catches { get; private set; }
    public int misses  { get; private set; }
    public int points  { get; private set; }

    float totalRT       = 0f;
    float totalDepthErr = 0f;
    float sessionStart;
    public bool isSessionStarted { get; private set; }
    bool active = true;

    PatientSignInUI signInUI;
    GameObject uiCanvas;
    Text scoreText;
    Text timerText;
    GameObject endScreenPanel;
    Text endText;

    void Awake()
    {
        Instance = this;
        isSessionStarted = false;
        Debug.Log("Session Initialized. Waiting for Sign-in...");

        if (Camera.main != null)
        {
            Camera.main.transform.localScale = Vector3.one;
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
    }

    void Start()
    {
        if (ProceduralAudio.Instance == null)
            new GameObject("ProceduralAudio").AddComponent<ProceduralAudio>();

        if (VRControllerManager.Instance == null)
            new GameObject("VRControllerManager").AddComponent<VRControllerManager>();
            
        if (VoiceoverManager.Instance == null)
            new GameObject("VoiceoverManager").AddComponent<VoiceoverManager>();

        DoctorSetupUI.Launch(patientID, patientName, patientAge, OnSignInComplete);
    }

    void OnSignInComplete(PatientSignInResult result)
    {
        patientID = result.patientID;
        patientName = result.patientName;
        patientAge = result.patientAge;

        if (requireBaseline)
        {
            if (!PatientDataService.TryLoadBaseline(patientID, out BaselineResult baseline))
            {
                Debug.LogWarning("Baseline test required! Use GO TO BASELINE TEST first for Patient ID: " + patientID);
                return;
            }

            if (!PatientDataService.HasValidBaseline(patientID, out baseline))
            {
                Debug.LogWarning("Baseline found but no weaker eye was detected. Please re-run the baseline test.");
                return;
            }

            eyeAffected = baseline.weakerEye;
            Debug.Log($"[Therapy] Baseline required — weaker eye: {eyeAffected}, confidence: {baseline.confidence}");
        }
        else if (PatientDataService.HasValidBaseline(patientID, out BaselineResult optionalBaseline))
        {
            eyeAffected = optionalBaseline.weakerEye;
            Debug.Log("[Therapy] Auto-aligned weaker eye from baseline: " + eyeAffected);
        }
        else
        {
            eyeAffected = result.selectedEye;
        }

        dominantEyeContrast = 1.0f;
        int sessionCount = PatientDataService.CountTherapySessions(patientID);

        if (eyeAffected == "left" || eyeAffected == "right")
        {
            dominantEyeContrast = Mathf.Clamp(0.3f + (sessionCount * 0.1f), 0.3f, 1.0f);
            Debug.Log($"[Therapy] Adaptive contrast active — dominant eye at {dominantEyeContrast * 100f:F0}% (session #{sessionCount + 1})");
        }
        else
        {
            dominantEyeContrast = 1.0f;
            Debug.Log("[Therapy] Both eyes mode — contrast at 100%.");
        }

        CreateUI(eyeAffected);

        // Step 2: Patient Clap to Start
        var gestureStart = gameObject.AddComponent<GestureStartUI>();
        gestureStart.Show("CLAP YOUR HANDS TO START", () => 
        {
            StartCoroutine(StartSessionRoutine());
        });
    }

    System.Collections.IEnumerator StartSessionRoutine()
    {
        // 1. Play Voiceover
        if (VoiceoverManager.Instance != null)
        {
            VoiceoverManager.Instance.Play("phase1"); 
            float len = VoiceoverManager.Instance.GetClipLength("phase1");
            yield return new WaitForSeconds(Mathf.Max(1f, len + 0.2f));
        }

        // 2. Countdown Animation
        Canvas canvas = uiCanvas.GetComponent<Canvas>();
        GameObject giantTextObj = new GameObject("GiantCountdown");
        giantTextObj.transform.SetParent(canvas.transform, false);
        var rect = giantTextObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0, 50f);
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
            gText.color = (i == 3) ? Color.green : Color.yellow;
            
            if (VoiceoverManager.Instance != null)
                VoiceoverManager.Instance.Play(voiceSequence[i]);

            float t = 0;
            float duration = (i == 3) ? 1.5f : 1.0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float normalizedTime = t / duration;
                float scale = Mathf.Lerp(250f, 120f, Mathf.Pow(normalizedTime, 0.5f));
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

        // 3. Start Actual Session
        sessionStart = Time.time;
        isSessionStarted = true;

        if (backgroundMusic != null && audioSource != null)
        {
            audioSource.clip = backgroundMusic;
            audioSource.loop = true;
            audioSource.Play();
        }
    }

    private GameObject headerPanel;

    void CreateUI(string trainingEye)
    {
        Canvas canvas = VRUIHelper.CreateWorldCanvas("GameplayCanvas", 2f, new Vector2(900f, 200f));
        uiCanvas = canvas.gameObject;

        headerPanel = new GameObject("HeaderPanel");
        headerPanel.transform.SetParent(canvas.transform, false);
        RectTransform headerRect = headerPanel.AddComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0.5f, 0.5f);
        headerRect.anchorMax = new Vector2(0.5f, 0.5f);
        headerRect.pivot = new Vector2(0.5f, 0.5f);
        headerRect.anchoredPosition = Vector2.zero;
        headerRect.sizeDelta = new Vector2(860f, 120f);

        scoreText = VRUIHelper.CreateText(headerPanel.transform, "SCORE: 0", 34,
            new Vector2(-200f, 0f), new Vector2(420f, 60f), TextAnchor.MiddleLeft, FontStyle.Bold);
        timerText = VRUIHelper.CreateText(headerPanel.transform, "TIME: 3:00", 34,
            new Vector2(200f, 0f), new Vector2(300f, 60f), TextAnchor.MiddleRight, FontStyle.Bold);

        VRUIHelper.CreateText(headerPanel.transform,
            "TRAINING: " + trainingEye.ToUpper() + " EYE (FROM BASELINE)",
            20, new Vector2(0f, -38f), new Vector2(520f, 28f), TextAnchor.MiddleCenter);

        if (trainingEye == "left" || trainingEye == "right")
        {
            VRUIHelper.CreateText(headerPanel.transform,
                $"Adaptive contrast — stronger eye at {dominantEyeContrast * 100f:F0}%",
                18, new Vector2(0f, -68f), new Vector2(520f, 24f), TextAnchor.MiddleCenter);
        }

        endScreenPanel = VRUIHelper.CreatePanel(canvas.transform, new Vector2(620f, 420f));
        endScreenPanel.SetActive(false);
        endText = VRUIHelper.CreateText(endScreenPanel.transform,
            "", 26, Vector2.zero, new Vector2(580f, 380f), TextAnchor.MiddleCenter);
    }

    public void RecordCatch(float rt, float depthErr, float depth, Vector3 catchPosition, UnityEngine.XR.XRNode? handNode, bool isDistractor)
    {
        if (!active) return;
        catches++;
        totalRT       += rt;
        totalDepthErr += depthErr;

        int pts = 0;
        if (isDistractor)
        {
            pts = -1; // Penalty for catching distractor
        }
        else
        {
            pts = 2; // Normal base catch
            if (rt < 0.5f)        pts += 2;
            else if (rt < 1.0f)   pts += 1;
            if (depthErr < 0.5f)  pts += 2;
            else if (depthErr < 1.0f) pts += 1;
        }
        
        points += pts;
        if (points < 0) points = 0; // Don't let score go negative

        if (scoreText != null)
            scoreText.text = "SCORE: " + points;

        if (VRControllerManager.Instance != null)
        {
            if (handNode.HasValue)
                VRControllerManager.Instance.TriggerVibration(handNode.Value, 0.5f, 0.12f);
            
            Color floatColor = isDistractor ? Color.red : new Color(0.2f, 0.8f, 1f);
            VRControllerManager.Instance.SpawnScoreText(catchPosition, (pts > 0 ? "+" : "") + pts, floatColor);
        }

        ProceduralAudio.Instance?.PlayCatch();

        if (catchSFX != null && audioSource != null)
            audioSource.PlayOneShot(catchSFX);

        Debug.Log($"CATCH — RT:{rt:F3}s | DepthErr:{depthErr:F3}m | {(pts > 0 ? "+" : "")}{pts}pts");
    }

    public void RecordMiss()
    {
        if (!active) return;
        misses++;
        Debug.Log("MISS");
    }

    public void EndSession()
    {
        if (!active) return;
        active = false;

        if (headerPanel != null)
            headerPanel.SetActive(false);

        float avgRT    = catches > 0 ? totalRT / catches : 0f;
        float avgDepth = catches > 0 ? totalDepthErr / catches : 0f;
        float accuracy = (catches + misses) > 0
            ? (float)catches / (catches + misses) * 100f : 0f;

        SessionData data = new SessionData
        {
            patientID   = patientID,
            patientName = patientName,
            patientAge  = patientAge,
            eyeAffected = eyeAffected,
            isBaseline  = isBaseline,
            sessionID   = PatientDataService.BuildSessionId(patientID),
            date        = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            catches     = catches,
            misses      = misses,
            accuracy    = Mathf.Round(accuracy  * 10f)   / 10f,
            avgRT       = Mathf.Round(avgRT      * 1000f) / 1000f,
            avgDepthErr = Mathf.Round(avgDepth   * 1000f) / 1000f,
            totalPoints = points,
            duration    = Time.time - sessionStart,
            dominantEyeContrast = dominantEyeContrast
        };

        PatientDataService.SaveSession(data);

        if (BlockchainManager.Instance != null)
        {
            BlockchainManager.Instance.AddRewardBlock(
                patientID, data.sessionID,
                points, points, catches, misses);

            int    total = BlockchainManager.Instance.GetPatientTotalPoints(patientID);
            string tier  = BlockchainManager.Instance.GetRewardTier(patientID);
            Debug.Log($"Total Points: {total} | Tier: {tier}");
        }

        ProgressAnalyzer.SimpleProgressData progress = ProgressAnalyzer.AnalyzeProgress(patientID);

        if (endScreenPanel != null)
        {
            endScreenPanel.SetActive(true);
            string stars = "⭐";
            if (points >= 50) stars = "⭐⭐⭐ Excellent!";
            else if (points >= 20) stars = "⭐⭐ Great Job!";
            else stars = "⭐ Well Done!";

            string vsBaseline = "";
            if (progress != null)
                vsBaseline = $"\nVs baseline ({eyeAffected} eye): {progress.overallImprovement:F1}% ({progress.trend})\n";

            endText.text = "Session Finished!\n\n" +
                           stars + "\n\n" +
                           "Score: " + points + " pts\n" +
                           "Catches: " + catches + " | Misses: " + misses +
                           vsBaseline;
        }

        Debug.Log($"catches={catches} misses={misses} " +
                  $"accuracy={accuracy:F1}% avgRT={avgRT:F3}s " +
                  $"points={points}");
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space) && isSessionStarted && active)
        {
            // Simulate catch for PC testing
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

        if (active && isSessionStarted)
        {
            float elapsed = Time.time - sessionStart;
            float remaining = Mathf.Max(0f, sessionDuration - elapsed);

            if (timerText != null)
            {
                int minutes = Mathf.FloorToInt(remaining / 60f);
                int seconds = Mathf.FloorToInt(remaining % 60f);
                timerText.text = string.Format("TIME: {0}:{1:00}", minutes, seconds);
            }

            if (remaining <= 0f)
                EndSession();
        }
    }
}

[System.Serializable]
public class SessionData
{
    public string patientID, patientName, eyeAffected,
                  sessionID, date;
    public int    patientAge, catches, misses, totalPoints;
    public float  accuracy, avgRT, avgDepthErr, duration, dominantEyeContrast;
    public bool   isBaseline;
}
