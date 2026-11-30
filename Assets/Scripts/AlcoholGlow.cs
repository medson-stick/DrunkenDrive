using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AlcoholGlow : MonoBehaviour
{
    private const string AlcoholTag = "Alcohol";
    private const string EmissionColorProperty = "_EmissionColor";
    private const string EmissionKeyword = "_EMISSION";

    [SerializeField] private Color glowColor = new Color(1f, 0.8f, 0.25f, 1f);
    [SerializeField] private float glowIntensity = 0.35f;
    [Tooltip("Radians per second for the glow pulse.")]
    [SerializeField] private float pulseSpeed = 2f;

    private readonly List<Material> materials = new List<Material>();
    private float pulsePhase;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Apply(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Apply(scene);
    }

    private static void Apply(Scene scene)
    {
        if (!scene.IsValid())
        {
            return;
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
            {
                if (!candidate.CompareTag(AlcoholTag)
                    || candidate.GetComponent<AlcoholGlow>() != null)
                {
                    continue;
                }

                candidate.gameObject.AddComponent<AlcoholGlow>();
            }
        }
    }

    private void Awake()
    {
        pulsePhase = Random.value * Mathf.PI * 2f;

        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
        {
            foreach (Material material in renderer.materials)
            {
                if (material == null || !material.HasProperty(EmissionColorProperty))
                {
                    continue;
                }

                material.EnableKeyword(EmissionKeyword);
                materials.Add(material);
            }
        }

        SetEmission(0f);
    }

    private void Update()
    {
        if (materials.Count == 0)
        {
            return;
        }

        float pulse = Mathf.Sin(Time.time * pulseSpeed + pulsePhase) * 0.5f + 0.5f;
        SetEmission(glowIntensity * pulse);
    }

    private void SetEmission(float intensity)
    {
        Color emission = glowColor * intensity;

        foreach (Material material in materials)
        {
            if (material != null)
            {
                material.SetColor(EmissionColorProperty, emission);
            }
        }
    }

    private void OnDestroy()
    {
        foreach (Material material in materials)
        {
            if (material != null)
            {
                Destroy(material);
            }
        }

        materials.Clear();
    }
}
