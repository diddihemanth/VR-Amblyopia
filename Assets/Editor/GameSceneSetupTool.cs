using UnityEngine;
using UnityEditor;

public class GameSceneSetupTool : MonoBehaviour
{
    [MenuItem("VR Therapy/Auto-Setup Game Scene")]
    public static void SetupScene()
    {
        // 1. Create Ground
        GameObject ground = GameObject.Find("Ground");
        if (ground == null)
        {
            ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(5, 1, 5);
        }

        // 2. Create Directional Light
        Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        bool hasDirLight = false;
        foreach (var l in lights)
        {
            if (l.type == LightType.Directional) hasDirLight = true;
        }
        if (!hasDirLight)
        {
            GameObject lightObj = new GameObject("Directional Light");
            Light lightComp = lightObj.AddComponent<Light>();
            lightComp.type = LightType.Directional;
            lightObj.transform.rotation = Quaternion.Euler(50, -30, 0);
        }

        // 3. Create Therapy Manager
        GameObject manager = GameObject.Find("TherapyManager");
        if (manager == null)
        {
            manager = new GameObject("TherapyManager");
        }

        // 4. Add Scripts
        SessionManager sessionManager = manager.GetComponent<SessionManager>();
        if (sessionManager == null)
            sessionManager = manager.AddComponent<SessionManager>();

        StickSpawner stickSpawner = manager.GetComponent<StickSpawner>();
        if (stickSpawner == null)
            stickSpawner = manager.AddComponent<StickSpawner>();

        // 5. Assign Prefab
        if (stickSpawner.stickPrefab == null)
        {
            // Try to find the StickPrefab in the project
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("StickPrefab"))
                {
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    stickSpawner.stickPrefab = prefab;
                    Debug.Log("Successfully found and assigned StickPrefab!");
                    break;
                }
            }
        }

        Debug.Log("Game Scene Auto-Setup Complete! You can now press Play.");
    }
}
