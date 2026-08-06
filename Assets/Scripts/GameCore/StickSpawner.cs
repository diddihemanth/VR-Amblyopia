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
    public float barHeight      = 3.5f;
    public float barDepth       = 4f;

    [Header("Drop Settings")]
    public float minDropInterval = 2f;
    public float maxDropInterval = 3.5f;

    [Header("Eye Bias")]
    [Range(0f, 1f)] public float weakEyeWeight = 0.60f;
    [Range(0f, 1f)] public float bothEyesWeight = 0.25f;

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
        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bar.name = "StickBar";
        bar.transform.position   = new Vector3(0, barHeight + 0.025f, barDepth);
        bar.transform.localScale = new Vector3(barWidth + 0.3f, 0.05f, 0.05f);
        bar.GetComponent<Renderer>().material.color = new Color(0.15f, 0.1f, 0.05f);
        Destroy(bar.GetComponent<Collider>());
    }

    void CreateRing()
    {
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "CatchRing";
        ring.transform.position   = new Vector3(0, 0.8f, barDepth);
        ring.transform.localScale = new Vector3(2f, 0.02f, 2f);
        ring.GetComponent<Renderer>().material.color = new Color(0.9f, 0.6f, 0.1f);
        Destroy(ring.GetComponent<Collider>());
        StickController.ringY = 0.8f;
    }

    StickController.EyeTarget PickBiasedEyeTarget()
    {
        string weakEye = "both";
        if (SessionManager.Instance != null)
            weakEye = (SessionManager.Instance.eyeAffected ?? "both").ToLower();

        float roll = Random.value;

        if (weakEye == "left")
        {
            if (roll < weakEyeWeight) return StickController.EyeTarget.LeftEye;
            if (roll < weakEyeWeight + bothEyesWeight) return StickController.EyeTarget.Both;
            return StickController.EyeTarget.RightEye;
        }

        if (weakEye == "right")
        {
            if (roll < weakEyeWeight) return StickController.EyeTarget.RightEye;
            if (roll < weakEyeWeight + bothEyesWeight) return StickController.EyeTarget.Both;
            return StickController.EyeTarget.LeftEye;
        }

        // Fallback only when baseline is not required (should not happen in normal therapy flow)
        if (!sessionReady)
            return StickController.EyeTarget.Both;

        int rand = Random.Range(0, 3);
        return (StickController.EyeTarget)rand;
    }

    void SpawnAllSticks()
    {
        ReturnAllSticks();
        hangingSticks.Clear();

        float spacing = barWidth / (numberOfSticks - 1);
        Vector3 scale = new Vector3(0.06f, 0.35f, 0.06f);

        for (int i = 0; i < numberOfSticks; i++)
        {
            float x = -barWidth / 2f + i * spacing;
            float z = barDepth;
            Vector3 pos = new Vector3(x, barHeight - 0.34f, z);

            StickController sc = stickPool.Get(pos, Quaternion.identity, scale);
            sc.gameObject.name = "HangingStick_" + i;
            sc.depthValue = z;
            sc.isHanging = true;
            sc.hangDuration = 999f;
            sc.fallSpeed = 4f;
            sc.targetEye = PickBiasedEyeTarget();
            sc.RefreshColor();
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
                int idx = Random.Range(0, stillHanging.Count);
                stillHanging[idx].hangDuration = 0f;

                float wait = Random.Range(minDropInterval, maxDropInterval);
                yield return new WaitForSeconds(wait);
            }
        }
    }
}
