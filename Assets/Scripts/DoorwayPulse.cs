using UnityEngine;

public class DoorwayPulse : MonoBehaviour
{
    public Color glowColor = new Color(0.2f, 0.8f, 1f); // Soft cyan
    public float pulseSpeed = 2.5f;
    public float minAlpha = 0.15f;
    public float maxAlpha = 0.65f;

    private Material mat;

    void Start()
    {
        mat = GetComponent<Renderer>().material;
    }

    void Update()
    {
        // Smoothly oscillate alpha between minAlpha and maxAlpha
        float wave = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
        float currentAlpha = Mathf.Lerp(minAlpha, maxAlpha, wave);

        Color c = glowColor;
        c.a = currentAlpha;
        mat.color = c;
    }
}
