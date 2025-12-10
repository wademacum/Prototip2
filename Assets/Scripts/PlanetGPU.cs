using UnityEngine;

[ExecuteInEditMode]
public class PlanetGPU : MonoBehaviour
{
    [Header("Compute Shader")]
    public ComputeShader planetCompute;

    [Range(0, 7)]
    public int subdivisions = 3;

    [Header("Shape / Noise Settings")]
    public float planetRadius = 1f;
    public float noiseStrength = 0.3f;
    public float baseRoughness = 1f;
    public float roughness = 2f;
    public float persistence = 0.5f;
    public float minValue = 0.0f;
    public int numLayers = 4;
    public Vector3 noiseOffset;

    [Header("Biome Settings")]
    public ColourSettingsGPU colourSettings;

    [Header("Planet Material (uses Custom/PlanetWaterLand)")]
    public Material planetMaterial;

    MeshFilter meshFilter;
    MeshRenderer meshRenderer;
    Mesh mesh;

    Vector3[] vertices;
    Color[] colors;

    Camera mainCam;
    OceanEffect oceanEffect;

    void OnEnable()
    {
        CacheCamera();
        Init();
        GeneratePlanet();
        UpdateOceanParams();

        if (colourSettings != null)
            colourSettings.OnSettingsUpdated += OnColourSettingsUpdated;
    }

    void OnDisable()
    {
        if (colourSettings != null)
            colourSettings.OnSettingsUpdated -= OnColourSettingsUpdated;
    }

    void OnColourSettingsUpdated()
    {
        GeneratePlanet();
    }

    void OnValidate()
    {
        CacheCamera();
        Init();
        GeneratePlanet();
        UpdateOceanParams();
        
        // Re-subscribe if settings object changed
        if (colourSettings != null)
        {
            colourSettings.OnSettingsUpdated -= OnColourSettingsUpdated;
            colourSettings.OnSettingsUpdated += OnColourSettingsUpdated;
        }
    }

    void Update()
    {
        // Gezegen hareket/dönüş yaptıkça okyanus parametrelerini güncelle
        UpdateOceanParams();
    }

    // -------------------------------------------------
    // Kamera & OceanEffect cache
    // -------------------------------------------------
    void CacheCamera()
    {
        if (mainCam == null)
            mainCam = Camera.main;

        if (mainCam != null && oceanEffect == null)
            oceanEffect = mainCam.GetComponent<OceanEffect>();
    }

    // -------------------------------------------------
    // Ocean shader parametreleri
    // -------------------------------------------------
    void UpdateOceanParams()
{
    CacheCamera();
    if (oceanEffect == null || oceanEffect.oceanMaterial == null)
        return;

    Material mat = oceanEffect.oceanMaterial;

    // Gezegen merkezi (world)
    mat.SetVector("_OceanCenter", transform.position);

    // Eğer gezegeni scale ediyorsan radius’a yansıt
    float radiusWorld = planetRadius * transform.lossyScale.x;
    mat.SetFloat("_OceanRadius", radiusWorld);

    // 🔹 SEA LEVEL → Ocean shader’a gönder
    if (colourSettings != null)
    {
        mat.SetFloat("_SeaLevel", colourSettings.seaLevel);
    }

    // Dalgaların gezegenle birlikte dönmesi için world->planet local matrisi
    mat.SetMatrix("_WorldToPlanet", transform.worldToLocalMatrix);

    // Güneş yönü
    Light sun = RenderSettings.sun;
    Vector3 sunDir = sun != null ? sun.transform.forward : new Vector3(0.4f, 0.8f, 0.3f);
    mat.SetVector("_SunDirection", sunDir.normalized);
}


    // -------------------------------------------------
    // Mesh & materyal setup
    // -------------------------------------------------
    void Init()
    {
        if (meshFilter == null)
        {
            meshFilter = GetComponentInChildren<MeshFilter>();
            meshRenderer = GetComponentInChildren<MeshRenderer>();

            if (meshFilter == null)
            {
                GameObject obj = new GameObject("Planet Mesh");
                obj.transform.SetParent(transform);
                obj.transform.localPosition = Vector3.zero;
                obj.transform.localRotation = Quaternion.identity;
                obj.transform.localScale = Vector3.one;

                meshFilter = obj.AddComponent<MeshFilter>();
                meshRenderer = obj.AddComponent<MeshRenderer>();
            }
        }

        if (meshRenderer.sharedMaterial == null)
        {
            if (planetMaterial != null)
            {
                meshRenderer.sharedMaterial = planetMaterial;
            }
            else
            {
                Shader s = Shader.Find("Custom/PlanetWaterLand");
                if (s == null)
                {
                    Debug.LogError("Shader 'Custom/PlanetWaterLand' not found. Assign a material manually.", this);
                    return;
                }

                planetMaterial = new Material(s);
                meshRenderer.sharedMaterial = planetMaterial;
            }
        }
    }

    // -------------------------------------------------
    // Compute shader ile gezegen üretimi
    // -------------------------------------------------
    [ContextMenu("Generate Planet")]
    public void GeneratePlanet()
    {
        if (planetCompute == null)
        {
            Debug.LogWarning("PlanetGPU: planetCompute is not assigned.", this);
            return;
        }

        // ---- İkosphere mesh oluştur ----
        mesh = Icosphere.Create(subdivisions);
        vertices = mesh.vertices;

        int count = vertices.Length;
        colors = new Color[count];

        // ---- GPU buffer'ları ----
        ComputeBuffer vertexBuffer = new ComputeBuffer(count, sizeof(float) * 3);
        vertexBuffer.SetData(vertices);

        ComputeBuffer colorBuffer = new ComputeBuffer(count, sizeof(float) * 4);

        int kernel = planetCompute.FindKernel("CSMain");

        // Mesh verisini compute shader'a gönder
        planetCompute.SetBuffer(kernel, "_Vertices", vertexBuffer);
        planetCompute.SetBuffer(kernel, "_VertexColors", colorBuffer);
        planetCompute.SetInt("vertexCount", count);

        // ---- Shape parametreleri ----
        planetCompute.SetFloat("_PlanetRadius", planetRadius);
        planetCompute.SetFloat("_NoiseStrength", noiseStrength);
        planetCompute.SetFloat("_BaseRoughness", baseRoughness);
        planetCompute.SetFloat("_Roughness", roughness);
        planetCompute.SetFloat("_Persistence", persistence);
        planetCompute.SetFloat("_MinValue", minValue);
        planetCompute.SetInt("_NumLayers", numLayers);
        planetCompute.SetVector("_NoiseOffset", noiseOffset);

        // ---- Biome / colour parametreleri ----
        if (colourSettings != null)
        {
            planetCompute.SetFloat("seaLevel", colourSettings.seaLevel);
            planetCompute.SetFloat("beachHeight", colourSettings.beachHeight);
            planetCompute.SetFloat("grassHeight", colourSettings.grassHeight);
            planetCompute.SetFloat("rockHeight", colourSettings.rockHeight);
            planetCompute.SetFloat("snowHeight", colourSettings.snowHeight);

            planetCompute.SetFloat("polarTemperatureThreshold", colourSettings.polarTemperatureThreshold);
            planetCompute.SetFloat("moistureNoiseScale", colourSettings.moistureNoiseScale);
            planetCompute.SetFloat("moistureDryThreshold", colourSettings.moistureDryThreshold);
            planetCompute.SetFloat("moistureWetThreshold", colourSettings.moistureWetThreshold);

            planetCompute.SetVector("deepOceanColor", (Vector4)colourSettings.deepOceanColor);
            planetCompute.SetVector("shallowOceanColor", (Vector4)colourSettings.shallowOceanColor);
            planetCompute.SetVector("beachColor", (Vector4)colourSettings.beachColor);
            planetCompute.SetVector("grassColor", (Vector4)colourSettings.grassColor);
            planetCompute.SetVector("forestColor", (Vector4)colourSettings.forestColor);
            planetCompute.SetVector("rockColor", (Vector4)colourSettings.rockColor);
            planetCompute.SetVector("snowColor", (Vector4)colourSettings.snowColor);
        }

        // ---- Compute shader dispatch ----
        int groupCount = Mathf.CeilToInt(count / 64f);
        planetCompute.Dispatch(kernel, groupCount, 1, 1);

        // ---- Sonuçları geri al ----
        vertexBuffer.GetData(vertices);
        colorBuffer.GetData(colors);

        vertexBuffer.Release();
        colorBuffer.Release();

        // ---- Mesh'i güncelle ----
        mesh.vertices = vertices;
        mesh.colors = colors;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        meshFilter.sharedMesh = mesh;

        if (meshRenderer.sharedMaterial != planetMaterial && planetMaterial != null)
        {
            meshRenderer.sharedMaterial = planetMaterial;
        }

        // Yeni mesh -> okyanus parametrelerini güncelle
        UpdateOceanParams();
    }
}
