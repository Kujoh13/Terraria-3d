using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    [Header("References")]
    public Light sun;
    public Light moon;

    [Header("Settings")]
    public float dayLengthInSeconds = 120f; // full 24 hours (120 = 2 minutes)
    [Range(0f, 1f)] public float time01 = 0.25f; // 0 = midnight, 0.25 = 6AM, 0.5 = noon, 0.75 = sunset

    [Header("Sun / Moon Intensity")]
    public AnimationCurve sunIntensityCurve;
    public AnimationCurve moonIntensityCurve;

    private float timeSpeed => 1f / dayLengthInSeconds;

    void Update()
    {
        // Progress time
        time01 += Time.deltaTime * timeSpeed;
        if (time01 > 1f) time01 -= 1f;

        // Rotate Sun (0.25 = sunrise to 0.5 = noon to 0.75 sunset)
        float sunAngle = time01 * 360f;
        sun.transform.rotation = Quaternion.Euler(sunAngle - 90f, 170f, 0f);

        // Moon (opposite sun)
        if (moon != null)
        {
            moon.transform.rotation = Quaternion.Euler(sunAngle + 90f, 170f, 0f);
        }

        // Intensity
        sun.intensity = sunIntensityCurve.Evaluate(time01);
        if (moon != null)
            moon.intensity = moonIntensityCurve.Evaluate(time01);

        // Optional: skybox exposure (procedural)
        RenderSettings.skybox.SetFloat("_Exposure", Mathf.Lerp(0.3f, 1.3f, sun.intensity));
    }
}
