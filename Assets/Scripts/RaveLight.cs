using UnityEngine;

[RequireComponent(typeof(Light))]
public class RaveLight : MonoBehaviour
{
    [SerializeField] private float colorCyclesPerSecond = 4f;
    [SerializeField, Range(0f, 1f)] private float saturation = 1f;
    [SerializeField, Range(0f, 1f)] private float brightness = 1f;
    [SerializeField] private bool randomizePhase = true;
    [SerializeField] private bool useUnscaledTime = false;

    [Header("Intensity Pulse")]
    [SerializeField] private bool pulseIntensity = false;
    [SerializeField] private float pulseSpeed = 8f;
    [SerializeField] private float minIntensity = 1f;
    [SerializeField] private float maxIntensity = 4f;

    private Light targetLight;
    private float phaseOffset;
    private float baseIntensity;

    private void Awake()
    {
        targetLight = GetComponent<Light>();
        baseIntensity = targetLight.intensity;
        phaseOffset = randomizePhase ? Random.value : 0f;
    }

    private void Update()
    {
        if (targetLight == null)
        {
            return;
        }

        float time = useUnscaledTime ? Time.unscaledTime : Time.time;
        float hue = Mathf.Repeat(time * colorCyclesPerSecond + phaseOffset, 1f);
        targetLight.color = Color.HSVToRGB(hue, saturation, brightness);

        if (pulseIntensity)
        {
            float pulse = (Mathf.Sin(time * pulseSpeed + phaseOffset * Mathf.PI * 2f) + 1f) * 0.5f;
            targetLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, pulse);
        }
        else
        {
            targetLight.intensity = baseIntensity;
        }
    }
}
