using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class StickSpawner : MonoBehaviour
{
    [Header("Assign in Inspector")]
    public GameObject stickPrefab;

    [Header("Bar Settings")]
    public int   numberOfSticks = 6;
    public float barWidth       = 2.4f;
    public float barHeight      = 1.6f;
    public float barDepth       = 0f;

    [Header("Drop Settings")]
    public float minDropInterval = 2f;
    public float maxDropInterval = 3.5f;

    [Header("Eye Bias")]
    [Range(0f, 1f)] public float weakEyeWeight = 0.70f; // Increased to 70%
    [Range(0f, 1f)] public float bothEyesWeight = 0.20f;

    [Header("Distractor Settings")]
    [Range(0f, 1f)] public float distractorChance = 0.15f; // 15% chance for a distractor

    List<StickController> hangingSticks = new List<StickController>();
    bool isDropLoopRunning = false;
    bool sessionReady = false;
    StickPool stickPool;

    void Start()
    {
        stickPool = GetComponent<StickPool>();
        if (stickPool == null)
            stickPool = gameObject.AddComponent<StickPool>();
        stickPool.Initialize(stickPrefab, numberOfSticks + 2, StickController.GameMode.Therapy);

        CreateBar();
        CreateRing();
        StartCoroutine(WaitForSessionThenBegin());
    }

    IEnumerator WaitForSessionThenBegin()
    {
        while (SessionManager.Instance == null || !SessionManager.Instance.isSessionStarted)
            yield return null;

        sessionReady = true;
        SpawnAllSticks();
        StartDropLoop();
    }

    void CreateBar()
    {
        float radius = 0.7f; // Changed to 0.7f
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
    }

    void CreateRing()
    {
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "CatchRing";
        ring.transform.position   = new Vector3(0, 0.01f, 0f);
        ring.transform.localScale = new Vector3(2.5f, 0.01f, 2.5f);
        ring.GetComponent<Renderer>().material.color = new Color(0.1f, 0.4f, 0.8f);
        Destroy(ring.GetComponent<Collider>());
        StickController.ringY = 0.01f;
    }

    void SpawnAllSticks()
    {
        ReturnAllSticks();
        hangingSticks.Clear();

        float radius = 0.7f; // Changed to 0.7f
        float angleSpread = 140f;
        float startAngle = -angleSpread / 2f;
        float angleStep = angleSpread / (numberOfSticks - 1);

        // Adaptive thickness based on score
        float thickness = 0.06f;
        if (SessionManager.Instance != null && SessionManager.Instance.points > 30)
            thickness = 0.04f; // Thinner for higher acuity challenge
        if (SessionManager.Instance != null && SessionManager.Instance.points > 80)
            thickness = 0.03f;

        Vector3 scale = new Vector3(thickness, 0.35f, thickness);

        for (int i = 0; i < numberOfSticks; i++)
        {
            float angle = startAngle + (i * angleStep);
            float rad = angle * Mathf.Deg2Rad;
            float x = Mathf.Sin(rad) * radius;
            float z = Mathf.Cos(rad) * radius;
            Vector3 pos = new Vector3(x, barHeight - 0.2f, z);

            StickController sc = stickPool.Get(pos, Quaternion.identity, scale);
            sc.gameObject.name = "HangingStick_" + i;
            sc.depthValue = z;
            sc.isHanging = true;
            sc.hangDuration = 999f;
            
            // Adaptive speed
            float speed = 4f;
            if (SessionManager.Instance != null && SessionManager.Instance.points > 50) speed = 5f;
            if (SessionManager.Instance != null && SessionManager.Instance.points > 100) speed = 6f;
            sc.fallSpeed = speed;

            hangingSticks.Add(sc);
        }
    }

    void ReturnAllSticks()
    {
        foreach (var s in hangingSticks)
        {
            if (s != null)
                stickPool.Return(s);
        }
    }

    void StartDropLoop()
    {
        if (isDropLoopRunning) return;
        isDropLoopRunning = true;
        StartCoroutine(DropLoop());
    }

    StickController PickBiasedStick(List<StickController> availableSticks)
    {
        string weakEye = SessionManager.Instance != null ? (SessionManager.Instance.eyeAffected ?? "both").ToLower() : "both";
        float roll = Random.value;

        // Sort sticks from left (negative X) to right (positive X)
        availableSticks.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

        int count = availableSticks.Count;
        int half = count / 2;

        if (weakEye == "left" && roll < weakEyeWeight && count > 1)
        {
            // Pick from the left half
            return availableSticks[Random.Range(0, half == 0 ? 1 : half)];
        }
        else if (weakEye == "right" && roll < weakEyeWeight && count > 1)
        {
            // Pick from the right half
            return availableSticks[Random.Range(half, count)];
        }

        // Random pick
        return availableSticks[Random.Range(0, count)];
    }

    StickController.EyeTarget GetStrongEyeTarget()
    {
        string weakEye = SessionManager.Instance != null ? (SessionManager.Instance.eyeAffected ?? "both").ToLower() : "both";
        if (weakEye == "left") return StickController.EyeTarget.RightEye;
        if (weakEye == "right") return StickController.EyeTarget.LeftEye;
        return StickController.EyeTarget.Both; // No strong eye if both
    }

    StickController.EyeTarget GetWeakEyeTarget()
    {
        string weakEye = SessionManager.Instance != null ? (SessionManager.Instance.eyeAffected ?? "both").ToLower() : "both";
        if (weakEye == "left") return StickController.EyeTarget.LeftEye;
        if (weakEye == "right") return StickController.EyeTarget.RightEye;
        return StickController.EyeTarget.Both;
    }

    IEnumerator DropLoop()
    {
        yield return new WaitForSeconds(1.5f);

        while (true)
        {
            hangingSticks.RemoveAll(s => s == null || !s.gameObject.activeInHierarchy);
            List<StickController> stillHanging = hangingSticks.FindAll(s => s != null && s.isHanging);

            if (stillHanging.Count == 0)
            {
                yield return new WaitForSeconds(1f);
                isDropLoopRunning = false;
                SpawnAllSticks();
                yield return new WaitForSeconds(1f);
                isDropLoopRunning = true;
            }
            else
            {
                StickController chosenStick = PickBiasedStick(stillHanging);
                
                // Distractor logic
                bool isDistractor = Random.value < distractorChance;
                chosenStick.isDistractor = isDistractor;
                
                if (isDistractor)
                {
                    chosenStick.targetEye = GetStrongEyeTarget();
                }
                else
                {
                    // For normal sticks, either show to weak eye, or both
                    float eyeRoll = Random.value;
                    if (eyeRoll < weakEyeWeight)
                        chosenStick.targetEye = GetWeakEyeTarget();
                    else if (eyeRoll < weakEyeWeight + bothEyesWeight)
                        chosenStick.targetEye = StickController.EyeTarget.Both;
                    else
                        chosenStick.targetEye = GetStrongEyeTarget();
                }

                chosenStick.RefreshColor();
                chosenStick.hangDuration = 0f;

                float wait = Random.Range(minDropInterval, maxDropInterval);
                yield return new WaitForSeconds(wait);
            }
        }
    }
}
