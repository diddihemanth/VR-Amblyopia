using UnityEngine;

public class SceneBuilder : MonoBehaviour
{
    [Header("Performance")]
    [Tooltip("Disable after baking environment in Editor (right-click component → Bake Environment). Skipped automatically on device builds.")]
    public bool buildAtRuntime = true;

    const string BakedRootName = "BakedEnvironment";
    Transform buildRoot;

    void Start()
    {
#if !UNITY_EDITOR
        if (buildAtRuntime)
            buildAtRuntime = false;
#endif
        if (!buildAtRuntime || transform.Find(BakedRootName) != null)
            return;

        BuildEnvironment();
    }

    [ContextMenu("Bake Environment")]
    void BakeEnvironment()
    {
        Transform existing = transform.Find(BakedRootName);
        if (existing != null)
            DestroyImmediate(existing.gameObject);

        GameObject root = new GameObject(BakedRootName);
        root.transform.SetParent(transform, false);
        BuildEnvironment(root.transform);
        buildAtRuntime = false;
        Debug.Log("[SceneBuilder] Environment baked under " + BakedRootName + ". buildAtRuntime is now false.");
    }

    void BuildEnvironment(Transform parent = null)
    {
        buildRoot = parent != null ? parent : transform;
        SetupSky();
        DisableDefaultTerrain();
        CreateWater();
        CreateHills();
        CreateGround();
        CreatePath();
        CreateFences();
        CreateForegroundBushes();
        CreateMountains();
        CreateRainbow();
        CreateBushes();
        CreateRocks();
        CreateMushrooms();
        CreateTrees();
        CreateFlowers();
        CreateButterflies();
        CreateClouds();
        CreateSun();
        CreateBirds();
        buildRoot = null;
    }

    void SetupSky()
    {
        Camera.main.clearFlags    = CameraClearFlags.Skybox;
        RenderSettings.ambientLight = new Color(0.6f, 0.8f, 1.0f);
    }

    void CreateGround()
    {
        GameObject ground = GameObject.Find("Ground");
        if (ground == null) return;
        Renderer r = ground.GetComponent<Renderer>();
        if (r == null) return;
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = new Color(0.22f, 0.65f, 0.18f); // Soft meadow green
        mat.SetFloat("_Smoothness", 0.05f);
        r.material = mat;
    }

    void DisableDefaultTerrain()
    {
        GameObject terrain = GameObject.Find("Terrain");
        if (terrain != null)
        {
            terrain.SetActive(false);
        }
    }

    void CreateWater()
    {
        GameObject water = GameObject.CreatePrimitive(PrimitiveType.Cube);
        water.name = "SeaWater";
        // Place water slightly below the green ground plane (Y = -0.08f)
        water.transform.position = new Vector3(0f, -0.08f, 15f);
        water.transform.localScale = new Vector3(150f, 0.1f, 150f);
        water.transform.parent = buildRoot != null ? buildRoot : this.transform;
        
        Destroy(water.GetComponent<Collider>()); // Disable physics collision

        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = new Color(0.12f, 0.58f, 0.82f); // Vibrant tropical ocean blue
        mat.SetFloat("_Smoothness", 0.85f);         // Highly shiny for water reflections
        mat.SetFloat("_Metallic", 0.1f);
        
        water.GetComponent<Renderer>().material = mat;
    }

    float GetGroundHeight(float x, float z)
    {
        float maxY = 0f;
        
        Vector3[] hillPositions = new Vector3[]
        {
            new Vector3(-6f, -0.8f, 15f),
            new Vector3(6f, -0.8f, 15f),
            new Vector3(-9f, -1.0f, 10f),
            new Vector3(9f, -1.0f, 10f),
            new Vector3(-5f, -1.2f, 7f),
            new Vector3(5f, -1.2f, 7f),
            new Vector3(0f, -1.5f, 12f)
        };
        Vector3[] hillScales = new Vector3[]
        {
            new Vector3(14f, 2.5f, 14f),
            new Vector3(14f, 2.5f, 14f),
            new Vector3(12f, 2.2f, 12f),
            new Vector3(12f, 2.2f, 12f),
            new Vector3(10f, 2.0f, 10f),
            new Vector3(10f, 2.0f, 10f),
            new Vector3(16f, 2.8f, 16f)
        };

        for (int i = 0; i < hillPositions.Length; i++)
        {
            float dx = x - hillPositions[i].x;
            float dz = z - hillPositions[i].z;
            float rx = hillScales[i].x * 0.5f;
            float rz = hillScales[i].z * 0.5f;

            float val = 1f - (dx * dx) / (rx * rx) - (dz * dz) / (rz * rz);
            if (val > 0)
            {
                float ry = hillScales[i].y * 0.5f;
                float y = hillPositions[i].y + ry * Mathf.Sqrt(val);
                if (y > maxY) maxY = y;
            }
        }
        return maxY;
    }

    void CreateHills()
    {
        Color hillColor = new Color(0.24f, 0.68f, 0.20f);
        
        Vector3[] hillPositions = new Vector3[]
        {
            new Vector3(-6f, -0.8f, 15f),
            new Vector3(6f, -0.8f, 15f),
            new Vector3(-9f, -1.0f, 10f),
            new Vector3(9f, -1.0f, 10f),
            new Vector3(-5f, -1.2f, 7f),
            new Vector3(5f, -1.2f, 7f),
            new Vector3(0f, -1.5f, 12f)
        };
        Vector3[] hillScales = new Vector3[]
        {
            new Vector3(14f, 2.5f, 14f),
            new Vector3(14f, 2.5f, 14f),
            new Vector3(12f, 2.2f, 12f),
            new Vector3(12f, 2.2f, 12f),
            new Vector3(10f, 2.0f, 10f),
            new Vector3(10f, 2.0f, 10f),
            new Vector3(16f, 2.8f, 16f)
        };

        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = hillColor;
        mat.SetFloat("_Smoothness", 0.05f);

        for (int i = 0; i < hillPositions.Length; i++)
        {
            GameObject hill = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hill.name = "RollingHill_" + i;
            hill.transform.position = hillPositions[i];
            hill.transform.localScale = hillScales[i];
            hill.transform.parent = buildRoot != null ? buildRoot : this.transform;
            Destroy(hill.GetComponent<Collider>());
            hill.GetComponent<Renderer>().material = mat;
        }
    }

    void CreatePath()
    {
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = new Color(0.85f, 0.76f, 0.65f); // Soft sandy path
        mat.SetFloat("_Smoothness", 0.1f);

        float startZ = 2f;
        float endZ = 16f;
        float step = 0.5f;

        for (float z = startZ; z <= endZ; z += step)
        {
            float x = Mathf.Sin(z * 0.25f) * 1.5f;
            float groundY = GetGroundHeight(x, z);
            
            GameObject stone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stone.name = "PathStone_" + z;
            stone.transform.position = new Vector3(x, groundY + 0.005f, z);
            
            float randScale = Random.Range(0.6f, 0.9f);
            stone.transform.localScale = new Vector3(randScale, 0.008f, randScale * 0.8f);
            stone.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            stone.transform.parent = buildRoot != null ? buildRoot : this.transform;
            Destroy(stone.GetComponent<Collider>());
            stone.GetComponent<Renderer>().material = mat;
        }
    }

    void CreateFences()
    {
        // Spawning left and right side fences in the foreground (Z = 2.0f to 4.5f)
        // Positioned at X = -3.2f (left) and X = 3.2f (right)
        // Angled slightly inwards (e.g. 15 degrees)
        float groundYLeft = GetGroundHeight(-3.2f, 3f);
        CreatePicketFence("LeftFence", new Vector3(-3.2f, groundYLeft, 3f), 15f);

        float groundYRight = GetGroundHeight(3.2f, 3f);
        CreatePicketFence("RightFence", new Vector3(3.2f, groundYRight, 3f), -15f);
    }

    void CreatePicketFence(string name, Vector3 pos, float rotationY)
    {
        GameObject fence = new GameObject(name);
        fence.transform.position = pos;
        fence.transform.rotation = Quaternion.Euler(0f, rotationY, 0f);
        fence.transform.parent = buildRoot != null ? buildRoot : this.transform;

        Material woodMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        woodMat.color = new Color(0.95f, 0.95f, 0.95f); // Clean white paint
        woodMat.SetFloat("_Smoothness", 0.1f);

        // Horizontal rails (two rails of length 1.6m)
        GameObject railUpper = GameObject.CreatePrimitive(PrimitiveType.Cube);
        railUpper.transform.parent = fence.transform;
        railUpper.transform.localPosition = new Vector3(0f, 0.28f, 0f);
        railUpper.transform.localScale = new Vector3(0.04f, 0.04f, 1.6f);
        Destroy(railUpper.GetComponent<Collider>());
        railUpper.GetComponent<Renderer>().material = woodMat;

        GameObject railLower = GameObject.CreatePrimitive(PrimitiveType.Cube);
        railLower.transform.parent = fence.transform;
        railLower.transform.localPosition = new Vector3(0f, 0.12f, 0f);
        railLower.transform.localScale = new Vector3(0.04f, 0.04f, 1.6f);
        Destroy(railLower.GetComponent<Collider>());
        railLower.GetComponent<Renderer>().material = woodMat;

        // Vertical posts / pickets (7 pickets spaced along the rail)
        int pickets = 7;
        float spacing = 1.4f / (pickets - 1); // rails are 1.6m, space pickets from -0.7m to 0.7m

        for (int i = 0; i < pickets; i++)
        {
            float zOffset = -0.7f + i * spacing;
            GameObject picket = GameObject.CreatePrimitive(PrimitiveType.Cube);
            picket.transform.parent = fence.transform;
            picket.transform.localPosition = new Vector3(0.02f, 0.22f, zOffset);
            picket.transform.localScale = new Vector3(0.02f, 0.44f, 0.06f);
            Destroy(picket.GetComponent<Collider>());
            picket.GetComponent<Renderer>().material = woodMat;

            // Sphere cap on top
            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cap.transform.parent = picket.transform;
            cap.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            cap.transform.localScale = new Vector3(1.2f, 0.08f, 1.2f);
            Destroy(cap.GetComponent<Collider>());
            cap.GetComponent<Renderer>().material = woodMat;
        }
    }

    void CreateForegroundBushes()
    {
        Color bushColor = new Color(0.24f, 0.62f, 0.18f); // Bright green
        
        float gy1 = GetGroundHeight(-3.5f, 2.1f);
        CreateBushCluster("FrontLeftBush", new Vector3(-3.5f, gy1, 2.1f), bushColor);

        float gy2 = GetGroundHeight(3.5f, 2.1f);
        CreateBushCluster("FrontRightBush", new Vector3(3.5f, gy2, 2.1f), bushColor);
    }

    void CreateMountains()
    {
        Color mountainColor = new Color(0.48f, 0.52f, 0.58f); // Soft light slate gray
        Color snowColor = new Color(0.95f, 0.95f, 0.95f);     // Pure white
        Color foothillColor = new Color(0.26f, 0.44f, 0.22f); // Dark moss green

        // Staggered main mountains in the back (Z = 21 to 25)
        CreateMountain("Mountain_Center", new Vector3(0f, 0f, 23f), new Vector3(18f, 7.5f, 18f), mountainColor, snowColor);
        CreateMountain("Mountain_MidLeft", new Vector3(-7f, 0f, 21f), new Vector3(13f, 5.8f, 13f), mountainColor, snowColor);
        CreateMountain("Mountain_MidRight", new Vector3(7f, 0f, 21f), new Vector3(13f, 5.8f, 13f), mountainColor, snowColor);
        CreateMountain("Mountain_FarLeft", new Vector3(-15f, 0f, 25f), new Vector3(20f, 9f, 20f), mountainColor, snowColor);
        CreateMountain("Mountain_FarRight", new Vector3(15f, 0f, 25f), new Vector3(20f, 9f, 20f), mountainColor, snowColor);

        // Foothills in front of mountains (Z = 17 to 19)
        CreateFoothill("Foothill_Left", new Vector3(-10f, -0.2f, 18f), new Vector3(10f, 2.5f, 8f), foothillColor);
        CreateFoothill("Foothill_Right", new Vector3(10f, -0.2f, 18f), new Vector3(10f, 2.5f, 8f), foothillColor);
        CreateFoothill("Foothill_CenterLeft", new Vector3(-4f, -0.3f, 19f), new Vector3(8f, 1.8f, 6f), foothillColor);
        CreateFoothill("Foothill_CenterRight", new Vector3(4f, -0.3f, 19f), new Vector3(8f, 1.8f, 6f), foothillColor);
    }

    void CreateFoothill(string name, Vector3 pos, Vector3 scale, Color color)
    {
        GameObject hill = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hill.name = name;
        hill.transform.position = pos;
        hill.transform.localScale = scale;
        hill.transform.parent = buildRoot != null ? buildRoot : this.transform;
        Destroy(hill.GetComponent<Collider>());

        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = color;
        mat.SetFloat("_Smoothness", 0.05f);
        hill.GetComponent<Renderer>().material = mat;
    }

    void CreateMountain(string name, Vector3 pos, Vector3 scale, Color baseColor, Color capColor)
    {
        GameObject baseMount = CreatePyramid(name + "_Base", pos, scale, baseColor);
        baseMount.transform.parent = buildRoot != null ? buildRoot : this.transform;

        Vector3 capPos = pos + new Vector3(0f, scale.y * 0.7f, 0f);
        Vector3 capScale = new Vector3(scale.x * 0.3f, scale.y * 0.3f, scale.z * 0.3f);
        GameObject snowCap = CreatePyramid(name + "_SnowCap", capPos, capScale, capColor);
        snowCap.transform.parent = baseMount.transform;
    }

    GameObject CreatePyramid(string name, Vector3 position, Vector3 scale, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.position = position;
        go.transform.localScale = scale;

        MeshFilter mf = go.AddComponent<MeshFilter>();
        MeshRenderer mr = go.AddComponent<MeshRenderer>();

        Mesh mesh = new Mesh();
        mesh.name = "PyramidMesh";

        Vector3 peak = new Vector3(0f, 1f, 0f);
        Vector3 fl   = new Vector3(-0.5f, 0f, -0.5f);
        Vector3 fr   = new Vector3(0.5f, 0f, -0.5f);
        Vector3 br   = new Vector3(0.5f, 0f, 0.5f);
        Vector3 bl   = new Vector3(-0.5f, 0f, 0.5f);

        Vector3[] vertices = new Vector3[]
        {
            peak, fl, fr,
            peak, fr, br,
            peak, br, bl,
            peak, bl, fl,
            fl, br, fr,
            fl, bl, br
        };

        int[] triangles = new int[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            triangles[i] = i;
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mf.sharedMesh = mesh;

        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = color;
        mat.SetFloat("_Smoothness", 0.1f);
        mr.material = mat;

        return go;
    }

    void CreateRainbow()
    {
        Color[] colors = new Color[]
        {
            new Color(1.0f, 0.3f, 0.3f), // Red
            new Color(1.0f, 0.6f, 0.2f), // Orange
            new Color(1.0f, 0.9f, 0.2f), // Yellow
            new Color(0.3f, 0.8f, 0.3f), // Green
            new Color(0.2f, 0.6f, 1.0f), // Blue
            new Color(0.6f, 0.3f, 0.9f)  // Violet
        };

        GameObject rainbowGroup = new GameObject("Rainbow");
        // Place in front of mountains (Z = 19f) but high enough to frame the trees
        rainbowGroup.transform.position = new Vector3(0f, -2.5f, 19f);
        rainbowGroup.transform.parent = buildRoot != null ? buildRoot : this.transform;

        float baseRadius = 20f;
        float bandWidth = 0.5f;

        for (int i = 0; i < colors.Length; i++)
        {
            float inner = baseRadius + i * bandWidth;
            float outer = inner + bandWidth;
            GameObject arch = CreateRainbowArch("Arch_" + i, inner, outer, colors[i], Vector3.zero);
            arch.transform.parent = rainbowGroup.transform;
        }
    }

    GameObject CreateRainbowArch(string name, float innerRadius, float outerRadius, Color color, Vector3 position)
    {
        GameObject go = new GameObject(name);
        go.transform.position = position;
        MeshFilter mf = go.AddComponent<MeshFilter>();
        MeshRenderer mr = go.AddComponent<MeshRenderer>();

        Mesh mesh = new Mesh();
        mesh.name = "RainbowArchMesh";

        int segments = 36;
        int numVertices = (segments + 1) * 2;
        Vector3[] vertices = new Vector3[numVertices];
        int[] triangles = new int[segments * 6];

        for (int i = 0; i <= segments; i++)
        {
            float angle = Mathf.PI * (float)i / segments;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            vertices[i * 2]     = new Vector3(cos * innerRadius, sin * innerRadius, 0f);
            vertices[i * 2 + 1] = new Vector3(cos * outerRadius, sin * outerRadius, 0f);
        }

        for (int i = 0; i < segments; i++)
        {
            int v0 = i * 2;
            int v1 = i * 2 + 1;
            int v2 = (i + 1) * 2;
            int v3 = (i + 1) * 2 + 1;

            triangles[i * 6]     = v0;
            triangles[i * 6 + 1] = v1;
            triangles[i * 6 + 2] = v3;

            triangles[i * 6 + 3] = v0;
            triangles[i * 6 + 4] = v3;
            triangles[i * 6 + 5] = v2;
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mf.sharedMesh = mesh;

        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = color;
        mat.SetFloat("_Smoothness", 0.05f);
        mr.material = mat;

        return go;
    }

    void CreateBushes()
    {
        Color bushColor1 = new Color(0.22f, 0.58f, 0.20f);
        Color bushColor2 = new Color(0.35f, 0.65f, 0.15f);

        float[] bx = { -3.2f, 3.2f, -5.5f, 5.5f, -2.2f, 2.2f };
        float[] bz = { 6f,    6f,    8f,    8f,    10f,   10f };

        for (int i = 0; i < bx.Length; i++)
        {
            Color c = (i % 2 == 0) ? bushColor1 : bushColor2;
            float groundY = GetGroundHeight(bx[i], bz[i]);
            CreateBushCluster("Bush_" + i, new Vector3(bx[i], groundY, bz[i]), c);
        }
    }

    void CreateBushCluster(string name, Vector3 pos, Color color)
    {
        GameObject bush = new GameObject(name);
        bush.transform.position = pos;
        bush.transform.parent = buildRoot != null ? buildRoot : this.transform;

        GameObject s1 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        s1.transform.parent = bush.transform;
        s1.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        s1.transform.localScale = new Vector3(0.5f, 0.4f, 0.5f);
        Destroy(s1.GetComponent<Collider>());

        GameObject s2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        s2.transform.parent = bush.transform;
        s2.transform.localPosition = new Vector3(-0.22f, 0.12f, 0.05f);
        s2.transform.localScale = new Vector3(0.38f, 0.3f, 0.38f);
        Destroy(s2.GetComponent<Collider>());

        GameObject s3 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        s3.transform.parent = bush.transform;
        s3.transform.localPosition = new Vector3(0.22f, 0.12f, -0.05f);
        s3.transform.localScale = new Vector3(0.35f, 0.28f, 0.35f);
        Destroy(s3.GetComponent<Collider>());

        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = color;
        mat.SetFloat("_Smoothness", 0.05f);

        s1.GetComponent<Renderer>().material = mat;
        s2.GetComponent<Renderer>().material = mat;
        s3.GetComponent<Renderer>().material = mat;
    }

    void CreateRocks()
    {
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = new Color(0.55f, 0.58f, 0.62f); // Low-poly gray rock
        mat.SetFloat("_Smoothness", 0.05f);

        Vector3[] rockPositions = new Vector3[]
        {
            new Vector3(-2.2f, 0f, 5f),
            new Vector3(2.5f, 0f, 7f),
            new Vector3(-4.0f, 0f, 9f),
            new Vector3(3.8f, 0f, 11f),
            new Vector3(-1.8f, 0f, 13f),
            new Vector3(1.8f, 0f, 14f)
        };

        for (int i = 0; i < rockPositions.Length; i++)
        {
            Vector3 pos = rockPositions[i];
            float groundY = GetGroundHeight(pos.x, pos.z);
            
            GameObject rockBase = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rockBase.name = "RockGroup_" + i;
            float scaleBase = Random.Range(0.4f, 0.7f);
            rockBase.transform.position = new Vector3(pos.x, groundY + scaleBase * 0.1f, pos.z);
            rockBase.transform.localScale = new Vector3(scaleBase * 1.3f, scaleBase * 0.8f, scaleBase * 1.1f);
            rockBase.transform.rotation = Quaternion.Euler(Random.Range(-20f, 20f), Random.Range(0f, 360f), Random.Range(-20f, 20f));
            rockBase.transform.parent = buildRoot != null ? buildRoot : this.transform;
            Destroy(rockBase.GetComponent<Collider>());
            rockBase.GetComponent<Renderer>().material = mat;

            GameObject pebble = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            float scalePebble = scaleBase * 0.5f;
            pebble.transform.position = new Vector3(pos.x + scaleBase * 0.5f, groundY + scalePebble * 0.1f, pos.z + scaleBase * 0.3f);
            pebble.transform.localScale = new Vector3(scalePebble * 1.2f, scalePebble * 0.6f, scalePebble);
            pebble.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            pebble.transform.parent = rockBase.transform;
            Destroy(pebble.GetComponent<Collider>());
            pebble.GetComponent<Renderer>().material = mat;
        }
    }

    void CreateMushrooms()
    {
        float[] mx = { -4.5f, -3.8f, -6f,   4.5f, 3.8f, 6f };
        float[] mz = { 9f,    11f,   12f,   9f,   11f,  12f };

        for (int i = 0; i < mx.Length; i++)
        {
            float groundY = GetGroundHeight(mx[i], mz[i]);
            CreateMushroom("Mushroom_" + i, new Vector3(mx[i], groundY, mz[i]));
        }
    }

    void CreateMushroom(string name, Vector3 pos)
    {
        GameObject shroom = new GameObject(name);
        shroom.transform.position = pos;
        shroom.transform.parent = buildRoot != null ? buildRoot : this.transform;

        GameObject stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stem.transform.parent = shroom.transform;
        stem.transform.localPosition = new Vector3(0f, 0.1f, 0f);
        stem.transform.localScale = new Vector3(0.08f, 0.12f, 0.08f);
        Destroy(stem.GetComponent<Collider>());
        stem.GetComponent<Renderer>().material.color = Color.white;

        GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        cap.transform.parent = shroom.transform;
        cap.transform.localPosition = new Vector3(0f, 0.22f, 0f);
        cap.transform.localScale = new Vector3(0.28f, 0.14f, 0.28f);
        Destroy(cap.GetComponent<Collider>());
        
        Material capMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        capMat.color = new Color(0.9f, 0.2f, 0.2f);
        capMat.SetFloat("_Smoothness", 0.1f);
        cap.GetComponent<Renderer>().material = capMat;

        Vector3[] spotPositions = new Vector3[]
        {
            new Vector3(0f, 0.29f, 0.02f),
            new Vector3(0.08f, 0.27f, -0.05f),
            new Vector3(-0.08f, 0.27f, -0.05f)
        };
        Vector3[] spotScales = new Vector3[]
        {
            new Vector3(0.045f, 0.045f, 0.045f),
            new Vector3(0.035f, 0.035f, 0.035f),
            new Vector3(0.035f, 0.035f, 0.035f)
        };

        for (int j = 0; j < spotPositions.Length; j++)
        {
            GameObject spot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spot.transform.parent = shroom.transform;
            spot.transform.localPosition = spotPositions[j];
            spot.transform.localScale = spotScales[j];
            Destroy(spot.GetComponent<Collider>());
            spot.GetComponent<Renderer>().material.color = Color.white;
        }
    }

    void CreateTrees()
    {
        Color[] foliageColors = new Color[]
        {
            new Color(0.12f, 0.48f, 0.16f), // Forest Green
            new Color(0.25f, 0.58f, 0.20f), // Lime Green
            new Color(0.18f, 0.42f, 0.28f), // Teal/Blue Green
            new Color(0.32f, 0.50f, 0.15f)  // Olive Green
        };

        float[] lx = { -5f, -4f, -6f, -3.5f, -7f, -5.5f, -4.5f };
        float[] lz = { 8f,  10f, 9f,  12f,   11f, 13f,   15f };
        for (int i = 0; i < lx.Length; i++)
        {
            Color c = foliageColors[Random.Range(0, foliageColors.Length)];
            float scale = Random.Range(0.85f, 1.25f);
            float groundY = GetGroundHeight(lx[i], lz[i]);
            if (i % 2 == 0)
                CreatePineTree(new Vector3(lx[i], groundY, lz[i]), scale, c);
            else
                CreateRoundTree(new Vector3(lx[i], groundY, lz[i]), scale, c);
        }

        float[] rx = { 5f, 4f, 6f, 3.5f, 7f, 5.5f, 4.5f };
        float[] rz = { 8f, 10f, 9f,  12f,   11f, 13f,   15f };
        for (int i = 0; i < rx.Length; i++)
        {
            Color c = foliageColors[Random.Range(0, foliageColors.Length)];
            float scale = Random.Range(0.85f, 1.25f);
            float groundY = GetGroundHeight(rx[i], rz[i]);
            if (i % 2 == 0)
                CreatePineTree(new Vector3(rx[i], groundY, rz[i]), scale, c);
            else
                CreateRoundTree(new Vector3(rx[i], groundY, rz[i]), scale, c);
        }
    }

    void CreatePineTree(Vector3 pos, float scale, Color foliageColor)
    {
        GameObject tree = new GameObject("PineTree");
        tree.transform.position = pos;
        tree.transform.parent = buildRoot != null ? buildRoot : this.transform;

        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.transform.parent = tree.transform;
        trunk.transform.localPosition = new Vector3(0, 0.4f * scale, 0);
        trunk.transform.localScale = new Vector3(0.12f * scale, 0.4f * scale, 0.12f * scale);
        trunk.GetComponent<Renderer>().material.color = new Color(0.38f, 0.22f, 0.08f);
        Destroy(trunk.GetComponent<Collider>());

        float[] y     = { 0.75f, 1.15f, 1.5f,  1.8f  };
        float[] width = { 1.0f,  0.75f, 0.5f,  0.28f };
        float[] ht    = { 0.55f, 0.5f,  0.45f, 0.4f  };

        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = foliageColor;
        mat.SetFloat("_Smoothness", 0.05f);

        for (int i = 0; i < 4; i++)
        {
            GameObject layer = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            layer.transform.parent = tree.transform;
            layer.transform.localPosition = new Vector3(0, y[i] * scale, 0);
            layer.transform.localScale = new Vector3(width[i] * scale, ht[i] * scale, width[i] * scale);
            layer.GetComponent<Renderer>().material = mat;
            Destroy(layer.GetComponent<Collider>());
        }
    }

    void CreateRoundTree(Vector3 pos, float scale, Color foliageColor)
    {
        GameObject tree = new GameObject("RoundTree");
        tree.transform.position = pos;
        tree.transform.parent = buildRoot != null ? buildRoot : this.transform;

        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.transform.parent = tree.transform;
        trunk.transform.localPosition = new Vector3(0, 0.5f * scale, 0);
        trunk.transform.localScale = new Vector3(0.14f * scale, 0.5f * scale, 0.14f * scale);
        trunk.GetComponent<Renderer>().material.color = new Color(0.35f, 0.20f, 0.06f);
        Destroy(trunk.GetComponent<Collider>());

        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = foliageColor;
        mat.SetFloat("_Smoothness", 0.05f);

        Vector3[] leafPositions = new Vector3[]
        {
            new Vector3(0f, 1.1f, 0f),
            new Vector3(-0.25f, 0.95f, 0.15f),
            new Vector3(0.25f, 0.95f, -0.15f),
            new Vector3(0.15f, 1.0f, 0.22f),
            new Vector3(-0.15f, 1.0f, -0.22f)
        };
        float[] leafSizes = new float[] { 0.7f, 0.55f, 0.52f, 0.5f, 0.48f };

        for (int i = 0; i < leafPositions.Length; i++)
        {
            GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            leaf.transform.parent = tree.transform;
            leaf.transform.localPosition = leafPositions[i] * scale;
            leaf.transform.localScale = Vector3.one * leafSizes[i] * scale;
            leaf.GetComponent<Renderer>().material = mat;
            Destroy(leaf.GetComponent<Collider>());
        }
    }

    void CreateFlowers()
    {
        Color[] flowerColors = {
            Color.red, Color.yellow,
            new Color(1f, 0.5f, 0f),
            new Color(1f, 0.4f, 0.8f),
            new Color(0.6f, 0.2f, 1f)
        };

        Vector2[] clusterCenters = new Vector2[]
        {
            new Vector2(-3.5f, 6f),
            new Vector2(3.5f, 6f),
            new Vector2(-4.5f, 10f),
            new Vector2(4.5f, 10f),
            new Vector2(-2.5f, 12f),
            new Vector2(2.5f, 12f),
            new Vector2(-6f, 8f),
            new Vector2(6f, 8f)
        };

        for (int c = 0; c < clusterCenters.Length; c++)
        {
            Color col = flowerColors[c % flowerColors.Length];
            int flowerCount = Random.Range(4, 7);

            for (int i = 0; i < flowerCount; i++)
            {
                float dx = Random.Range(-0.6f, 0.6f);
                float dz = Random.Range(-0.6f, 0.6f);
                float x = clusterCenters[c].x + dx;
                float z = clusterCenters[c].y + dz;

                float groundY = GetGroundHeight(x, z);

                GameObject stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                stem.transform.position = new Vector3(x, groundY + 0.08f, z);
                stem.transform.localScale = new Vector3(0.03f, 0.1f, 0.03f);
                stem.GetComponent<Renderer>().material.color = new Color(0.2f, 0.6f, 0.1f);
                Destroy(stem.GetComponent<Collider>());
                stem.transform.parent = buildRoot != null ? buildRoot : this.transform;

                GameObject flower = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                flower.transform.position = new Vector3(x, groundY + 0.2f, z);
                flower.transform.localScale = Vector3.one * 0.16f;
                flower.GetComponent<Renderer>().material.color = col;
                Destroy(flower.GetComponent<Collider>());
                flower.transform.parent = buildRoot != null ? buildRoot : this.transform;
            }
        }
    }

    void CreateButterflies()
    {
        Color[] colors = {
            new Color(1f, 0.3f, 0.8f),  // Pink
            new Color(0.2f, 0.7f, 1f),  // Blue
            new Color(1f, 0.8f, 0.1f)   // Yellow
        };

        Vector3[] positions = new Vector3[]
        {
            new Vector3(-3f, 0.6f, 6.5f),
            new Vector3(3f, 0.7f, 6.5f),
            new Vector3(-4f, 0.8f, 10.5f),
            new Vector3(4f, 0.75f, 10.5f)
        };

        for (int i = 0; i < positions.Length; i++)
        {
            Vector3 pos = positions[i];
            float groundY = GetGroundHeight(pos.x, pos.z);
            pos.y += groundY;

            GameObject butterfly = new GameObject("Butterfly_" + i);
            butterfly.transform.position = pos;
            butterfly.transform.parent = buildRoot != null ? buildRoot : this.transform;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.transform.parent = butterfly.transform;
            body.transform.localPosition = Vector3.zero;
            body.transform.localScale = new Vector3(0.02f, 0.12f, 0.02f);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            body.GetComponent<Renderer>().material.color = Color.black;
            Destroy(body.GetComponent<Collider>());

            GameObject leftWingGroup = new GameObject("LeftWingGroup");
            leftWingGroup.transform.parent = butterfly.transform;
            leftWingGroup.transform.localPosition = new Vector3(-0.01f, 0f, 0f);

            GameObject leftWing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leftWing.transform.parent = leftWingGroup.transform;
            leftWing.transform.localPosition = new Vector3(-0.08f, 0f, 0f);
            leftWing.transform.localScale = new Vector3(0.16f, 0.005f, 0.12f);
            Destroy(leftWing.GetComponent<Collider>());

            GameObject rightWingGroup = new GameObject("RightWingGroup");
            rightWingGroup.transform.parent = butterfly.transform;
            rightWingGroup.transform.localPosition = new Vector3(0.01f, 0f, 0f);

            GameObject rightWing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rightWing.transform.parent = rightWingGroup.transform;
            rightWing.transform.localPosition = new Vector3(0.08f, 0f, 0f);
            rightWing.transform.localScale = new Vector3(0.16f, 0.005f, 0.12f);
            Destroy(rightWing.GetComponent<Collider>());

            Material wingMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            wingMat.color = colors[i % colors.Length];
            wingMat.SetFloat("_Smoothness", 0.2f);
            leftWing.GetComponent<Renderer>().material = wingMat;
            rightWing.GetComponent<Renderer>().material = wingMat;

            ButterflyController bc = butterfly.AddComponent<ButterflyController>();
            bc.leftWing = leftWingGroup.transform;
            bc.rightWing = rightWingGroup.transform;
            bc.flapSpeed = Random.Range(18f, 26f);
            bc.floatSpeed = Random.Range(1.5f, 2.5f);
            bc.floatRange = Random.Range(0.2f, 0.4f);
        }
    }

    void CreateClouds()
    {
        for (int i = 0; i < 6; i++)
            CreateCloud(new Vector3(
                Random.Range(-10f, 10f),
                Random.Range(6f, 10f),
                Random.Range(8f, 18f)));
    }

    void CreateCloud(Vector3 pos)
    {
        GameObject cloud = new GameObject("Cloud");
        cloud.transform.position = pos;

        float[] xOff  = {-0.8f,-0.3f, 0.3f, 0.8f};
        float[] yOff  = { 0f,   0.3f, 0.3f, 0f  };
        float[] sizes = { 0.7f, 0.9f, 0.9f, 0.7f};

        for (int i = 0; i < 4; i++)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            p.transform.parent        = cloud.transform;
            p.transform.localPosition = new Vector3(xOff[i], yOff[i], 0);
            p.transform.localScale    = Vector3.one * sizes[i];
            p.GetComponent<Renderer>().material.color = Color.white;
            Destroy(p.GetComponent<Collider>());
        }
        cloud.AddComponent<CloudDrift>();
    }

    void CreateSun()
    {
        GameObject sun = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sun.name = "Sun";
        sun.transform.position   = new Vector3(7f, 10f, 18f);
        sun.transform.localScale = Vector3.one * 2f;
        sun.GetComponent<Renderer>().material.color = new Color(1f, 0.95f, 0.2f);
        Destroy(sun.GetComponent<Collider>());

        CreateSunRays(sun);
    }

    void CreateSunRays(GameObject sunObj)
    {
        Color rayColor = new Color(1.0f, 0.85f, 0.1f);
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f;
            GameObject ray = CreateRayMesh("SunRay_" + i, rayColor);
            ray.transform.parent = sunObj.transform;
            ray.transform.localPosition = Vector3.zero;
            ray.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            ray.transform.Translate(Vector3.up * 0.7f, Space.Self);
            ray.transform.localScale = new Vector3(0.35f, 0.5f, 1f);
        }
    }

    GameObject CreateRayMesh(string name, Color color)
    {
        GameObject go = new GameObject(name);
        MeshFilter mf = go.AddComponent<MeshFilter>();
        MeshRenderer mr = go.AddComponent<MeshRenderer>();

        Mesh mesh = new Mesh();
        mesh.name = "RayMesh";

        Vector3[] vertices = new Vector3[]
        {
            new Vector3(0f, 1f, 0f),
            new Vector3(-0.25f, 0f, 0f),
            new Vector3(0.25f, 0f, 0f)
        };

        int[] triangles = new int[] { 0, 1, 2, 0, 2, 1 };

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mf.sharedMesh = mesh;

        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = color;
        mr.material = mat;

        return go;
    }

    void CreateBirds()
    {
        for (int i = 0; i < 4; i++)
            CreateBird(new Vector3(
                Random.Range(-8f, 8f),
                Random.Range(7f, 11f),
                Random.Range(10f, 18f)));
    }

    void CreateBird(Vector3 pos)
    {
        Color dark = new Color(0.15f, 0.15f, 0.15f);
        GameObject lw = GameObject.CreatePrimitive(PrimitiveType.Cube);
        lw.transform.position   = pos + new Vector3(-0.2f,0.1f,0);
        lw.transform.localScale = new Vector3(0.3f,0.04f,0.08f);
        lw.transform.rotation   = Quaternion.Euler(0,0,30f);
        lw.GetComponent<Renderer>().material.color = dark;
        Destroy(lw.GetComponent<Collider>());

        GameObject rw = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rw.transform.position   = pos + new Vector3(0.2f,0.1f,0);
        rw.transform.localScale = new Vector3(0.3f,0.04f,0.08f);
        rw.transform.rotation   = Quaternion.Euler(0,0,-30f);
        rw.GetComponent<Renderer>().material.color = dark;
        Destroy(rw.GetComponent<Collider>());
    }
}

public class ButterflyController : MonoBehaviour
{
    public Transform leftWing;
    public Transform rightWing;
    public float flapSpeed = 20f;
    public float floatSpeed = 2f;
    public float floatRange = 0.3f;

    Vector3 startPos;
    float randomOffset;

    void Start()
    {
        startPos = transform.position;
        randomOffset = Random.Range(0f, 100f);
    }

    void Update()
    {
        float angle = Mathf.Sin(Time.time * flapSpeed) * 55f;
        if (leftWing != null) leftWing.localRotation = Quaternion.Euler(0f, 0f, angle);
        if (rightWing != null) rightWing.localRotation = Quaternion.Euler(0f, 0f, -angle);

        float time = Time.time * floatSpeed + randomOffset;
        float yOffset = Mathf.Sin(time) * floatRange;
        float xOffset = Mathf.Cos(time * 0.5f) * floatRange * 0.6f;
        
        transform.position = startPos + new Vector3(xOffset, yOffset, 0f);
    }
}