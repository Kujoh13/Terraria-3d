using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    public static DayNightCycle Instance { get; private set; }

    [Header("Time Settings")]
    public float timeOfDay = 8f;

    public float dayLengthMinute = 20f;

    public bool advanceTime = true;

    [Header("Sun")]
    public Light sun;
    public Gradient sunColor;
    public AnimationCurve sunIntensity;

    [Header("Skybox")]
    public Material skyboxMaterial;
    public Gradient skyColor;
    public Gradient groundColor;
    public AnimationCurve skyExposure;

    [Header("Ambient Lighting")]
    public Gradient ambientColor;

    [Header("Voxel Lighting")]
    public AnimationCurve sunlightMultiplier;

    [Header("Fog")]
    public bool enableFog = true;

    [Min(0f)]
    public float fogStartDistance = 64f;

    [Min(1f)]
    public float fogEndDistance = 112f;

    public Gradient fogColor;

    private Material runtimeSkybox;

    private static readonly int WorldSunlightID = Shader.PropertyToID("_WorldSunlight");

    private static readonly int SkyTintID = Shader.PropertyToID("_SkyTint");

    private static readonly int GroundColorID = Shader.PropertyToID("_GroundColor");

    private static readonly int ExposureID = Shader.PropertyToID("_Exposure");

    public float NormalizedTime => timeOfDay / 24f;

    public bool IsNight => timeOfDay < 6f || timeOfDay > 18f;

    private void Awake()
    {
        Instance = this;

        if (skyboxMaterial != null)
        {
            runtimeSkybox = new Material(skyboxMaterial);
            RenderSettings.skybox = runtimeSkybox;
        }

        if (sun != null)
        {
            RenderSettings.sun = sun;
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;

        ApplyEnvironment();
    }

    private void Update()
    {
        if (advanceTime)
        {
            float dayDuration = dayLengthMinute * 60f;

            timeOfDay += 24f / dayDuration * Time.deltaTime;
            timeOfDay = Mathf.Repeat(timeOfDay, 24f);
        }

        ApplyEnvironment();
    }

    private void ApplyEnvironment()
    {
        float t = NormalizedTime;

        UpdateSun(t);
        UpdateSkybox(t);
        UpdateFog(t);
        UpdateLighting(t);
    }

    private void UpdateSun(float t)
    {
        if (sun == null)
        {
            return;
        }

        float angle = t * 360f - 90f;

        sun.transform.rotation = Quaternion.Euler(angle, 170f, 0f);

        sun.color = sunColor.Evaluate(t);
        sun.intensity = Mathf.Max(0f, sunIntensity.Evaluate(t));
    }

    private void UpdateSkybox(float t)
    {
        if (runtimeSkybox == null)
            return;

        runtimeSkybox.SetColor(
            SkyTintID,
            skyColor.Evaluate(t)
        );

        runtimeSkybox.SetColor(
            GroundColorID,
            groundColor.Evaluate(t)
        );

        runtimeSkybox.SetFloat(
            ExposureID,
            Mathf.Max(0f, skyExposure.Evaluate(t))
        );
    }

    private void UpdateFog(float t)
    {
        RenderSettings.fog = enableFog;
        RenderSettings.fogMode = FogMode.Linear;

        RenderSettings.fogStartDistance =
            fogStartDistance;

        RenderSettings.fogEndDistance =
            Mathf.Max(fogStartDistance + 1f, fogEndDistance);

        RenderSettings.fogColor = fogColor.Evaluate(t);
    }

    private void UpdateLighting(float t)
    {
        RenderSettings.ambientLight =
            ambientColor.Evaluate(t);

        float brightness = Mathf.Clamp01(
            sunlightMultiplier.Evaluate(t)
        );

        Shader.SetGlobalFloat(WorldSunlightID, brightness);
        //Shader.SetGlobalFloat(WorldSunlightID, 1f);
    }

    public void SetTime(float hour)
    {
        timeOfDay = Mathf.Repeat(hour, 24f);
        ApplyEnvironment();
    }

    public void SetFogDistance(float start, float end)
    {
        fogStartDistance = Mathf.Max(0f, start);

        fogEndDistance = Mathf.Max(
            fogStartDistance + 1f, end
        );

        UpdateFog(NormalizedTime);
    }

    public void SetRenderDistance(int chunkDistance)
    {
        float distance = chunkDistance * 16f;

        SetFogDistance(
            distance * 0.5f,
            distance - 16f
        );
    }

    private void OnDestroy()
    {
        if (runtimeSkybox != null)
        {
            if (RenderSettings.skybox == runtimeSkybox)
                RenderSettings.skybox = skyboxMaterial;

            Destroy(runtimeSkybox);
        }

        if (Instance == this)
            Instance = null;
    }
}
