using System.Collections.Generic;
using UnityEngine;

public class StickPool : MonoBehaviour
{
    public GameObject stickPrefab;
    public int poolSize = 8;
    public StickController.GameMode defaultMode = StickController.GameMode.Therapy;

    readonly Queue<StickController> available = new Queue<StickController>();
    Transform poolRoot;

    public void Initialize(GameObject prefab, int size, StickController.GameMode mode)
    {
        stickPrefab = prefab;
        poolSize = size;
        defaultMode = mode;
        WarmPool();
    }

    void WarmPool()
    {
        if (stickPrefab == null)
            return;

        if (poolRoot == null)
        {
            poolRoot = new GameObject("StickPool").transform;
            poolRoot.SetParent(transform, false);
        }

        while (available.Count < poolSize)
        {
            StickController stick = CreateStickInstance();
            Return(stick);
        }
    }

    StickController CreateStickInstance()
    {
        GameObject stickObj = Instantiate(stickPrefab, poolRoot);
        StickController stick = stickObj.GetComponent<StickController>();
        if (stick == null)
            stick = stickObj.AddComponent<StickController>();
        stick.ConfigurePool(this);
        return stick;
    }

    public StickController Get(Vector3 position, Quaternion rotation, Vector3 scale)
    {
        StickController stick = available.Count > 0 ? available.Dequeue() : CreateStickInstance();

        stick.transform.SetParent(null, false);
        stick.transform.position = position;
        stick.transform.rotation = rotation;
        stick.transform.localScale = scale;
        stick.gameObject.SetActive(true);
        stick.ResetState(defaultMode);
        return stick;
    }

    public void Return(StickController stick)
    {
        if (stick == null)
            return;

        stick.CancelPendingRelease();
        stick.gameObject.SetActive(false);
        stick.transform.SetParent(poolRoot, false);
        available.Enqueue(stick);
    }
}
