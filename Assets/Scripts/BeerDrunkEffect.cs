using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[DefaultExecutionOrder(9000)]
public class BeerDrunkEffect : MonoBehaviour
{
    public const int MaxBottles = DrunkProgress.MaxBottles;

    public event System.Action<int> BottleCountChanged;

    public int BottleCount => bottleCount;

    private static BeerDrunkEffect instance;

    public static BeerDrunkEffect Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<BeerDrunkEffect>(FindObjectsInactive.Include);
                if (instance == null)
                {
                    GameObject host = new GameObject("Beer Drunk Effect");
                    instance = host.AddComponent<BeerDrunkEffect>();
                }
            }

            return instance;
        }
    }

    [SerializeField] private float maxSwayAngle = 5f;
    [SerializeField] private float maxSwayDistance = 0.02f;
    [SerializeField] private float intensityChangeSpeed = 1.25f;

    private int bottleCount;
    private float intensity;
    private float targetIntensity;
    private OVRCameraRig cameraRig;
    private Transform centerEye;
    private Volume volume;
    private bool postProcessingEnabled;
    private DepthOfField depthOfField;
    private ChromaticAberration chromaticAberration;
    private LensDistortion lensDistortion;
    private Vignette vignette;
    private ColorAdjustments colorAdjustments;

    public static void BottleCollected()
    {
        Instance.AddBottle();
    }

    public void AddBottle()
    {
        SetBottleCount(bottleCount + 1);
    }

    public void SetBottleCount(int count)
    {
        bottleCount = Mathf.Clamp(count, 0, MaxBottles);
        DrunkProgress.SetBottles(bottleCount);
        BottleCountChanged?.Invoke(bottleCount);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        BuildVolume();
        AcquireCamera();
    }

    private void LateUpdate()
    {
        if (cameraRig == null || centerEye == null)
        {
            AcquireCamera();
        }

        targetIntensity = Mathf.Clamp01(bottleCount / (float)MaxBottles);
        intensity = Mathf.MoveTowards(intensity, targetIntensity, intensityChangeSpeed * Time.deltaTime);

        ApplyVolume();
        ApplySway();
    }

    private void BuildVolume()
    {
        GameObject host = new GameObject("Drunk Volume");
        host.transform.SetParent(transform, false);

        volume = host.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 100f;
        volume.weight = 1f;

        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        volume.profile = profile;

        depthOfField = profile.Add<DepthOfField>(true);
        depthOfField.active = false;

        chromaticAberration = profile.Add<ChromaticAberration>(true);
        chromaticAberration.active = false;

        lensDistortion = profile.Add<LensDistortion>(true);
        lensDistortion.active = false;

        vignette = profile.Add<Vignette>(true);
        vignette.active = false;

        colorAdjustments = profile.Add<ColorAdjustments>(true);
        colorAdjustments.active = false;
    }

    private void AcquireCamera()
    {
        cameraRig = FindAnyObjectByType<OVRCameraRig>(FindObjectsInactive.Include);
        if (cameraRig == null)
        {
            return;
        }

        centerEye = cameraRig.centerEyeAnchor;
        postProcessingEnabled = false;
    }

    private void EnablePostProcessing()
    {
        if (cameraRig == null)
        {
            return;
        }

        foreach (Camera camera in cameraRig.GetComponentsInChildren<Camera>(true))
        {
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.volumeLayerMask = 1;
            data.volumeTrigger = camera.transform;
        }

        postProcessingEnabled = true;
    }

    private void ApplyVolume()
    {
        bool on = intensity > 0.001f;

        if (on && !postProcessingEnabled)
        {
            EnablePostProcessing();
        }

        if (depthOfField != null)
        {
            depthOfField.active = on;
            if (on)
            {
                depthOfField.mode.Override(DepthOfFieldMode.Gaussian);
                depthOfField.gaussianStart.Override(0.15f);
                depthOfField.gaussianEnd.Override(Mathf.Lerp(12f, 1.6f, intensity));
                depthOfField.gaussianMaxRadius.Override(Mathf.Lerp(0.5f, 1.5f, intensity));
                depthOfField.highQualitySampling.Override(intensity > 0.75f);
            }
        }

        if (chromaticAberration != null)
        {
            chromaticAberration.active = on;
            if (on)
            {
                chromaticAberration.intensity.Override(Mathf.Lerp(0f, 0.7f, intensity));
            }
        }

        if (lensDistortion != null)
        {
            lensDistortion.active = on;
            if (on)
            {
                lensDistortion.intensity.Override(Mathf.Lerp(0f, -0.4f, intensity));
                lensDistortion.scale.Override(Mathf.Lerp(1f, 0.92f, intensity));
            }
        }

        if (vignette != null)
        {
            vignette.active = on;
            if (on)
            {
                vignette.intensity.Override(Mathf.Lerp(0f, 0.55f, intensity));
                vignette.smoothness.Override(0.45f);
                vignette.color.Override(new Color(0.05f, 0f, 0.05f, 1f));
            }
        }

        if (colorAdjustments != null)
        {
            colorAdjustments.active = on;
            if (on)
            {
                colorAdjustments.saturation.Override(Mathf.Lerp(0f, -40f, intensity));
                colorAdjustments.postExposure.Override(Mathf.Lerp(0f, -0.2f, intensity));
            }
        }
    }

    private void ApplySway()
    {
        if (centerEye == null || intensity <= 0.001f || !OVRManager.OVRManagerinitialized)
        {
            return;
        }

        float time = Time.time;
        float angle = maxSwayAngle * intensity;

        float pitch = (Mathf.PerlinNoise(time * 0.33f, 4.1f) - 0.5f) * 2f * angle * 0.45f;
        float yaw = (Mathf.PerlinNoise(time * 0.27f, 8.7f) - 0.5f) * 2f * angle * 0.7f;
        float roll = (Mathf.PerlinNoise(time * 0.41f, 1.3f) - 0.5f) * 2f * angle;

        centerEye.localRotation *= Quaternion.Euler(pitch, yaw, roll);

        float distance = maxSwayDistance * intensity;
        Vector3 offset = new Vector3(
            (Mathf.PerlinNoise(time * 0.5f, 2.6f) - 0.5f) * 2f,
            (Mathf.PerlinNoise(time * 0.37f, 6.4f) - 0.5f) * 2f,
            0f) * distance;

        centerEye.localPosition += offset;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }

        if (volume != null && volume.profile != null)
        {
            Destroy(volume.profile);
        }
    }
}
