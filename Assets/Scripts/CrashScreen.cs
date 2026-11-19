using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CrashScreen : MonoBehaviour
{
    public static CrashScreen Instance { get; private set; }

    [SerializeField] private Image overlayImage;
    [SerializeField] private TMP_Text crashText;
    [SerializeField] private float textFadeDelay = 0.35f;
    [SerializeField] private float textFadeDuration = 1.5f;
    [SerializeField] private float screenDistance = 0.5f;
    [SerializeField] private float canvasScale = 0.0015f;

    private OVRCameraRig cameraRig;
    private Coroutine fadeRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        Instance = this;
        Hide();
        FollowCamera();
    }

    private void LateUpdate()
    {
        FollowCamera();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void Show()
    {
        if (overlayImage != null)
        {
            overlayImage.color = new Color(0f, 0f, 0f, 1f);
        }

        if (crashText != null)
        {
            crashText.alpha = 0f;
        }

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
        }

        fadeRoutine = StartCoroutine(FadeTextIn());
    }

    private IEnumerator FadeTextIn()
    {
        if (textFadeDelay > 0f)
        {
            yield return new WaitForSeconds(textFadeDelay);
        }

        if (textFadeDuration <= 0.001f)
        {
            if (crashText != null)
            {
                crashText.alpha = 1f;
            }

            yield break;
        }

        float elapsed = 0f;
        while (elapsed < textFadeDuration && crashText != null)
        {
            elapsed += Time.deltaTime;
            crashText.alpha = Mathf.Clamp01(elapsed / textFadeDuration);
            yield return null;
        }

        if (crashText != null)
        {
            crashText.alpha = 1f;
        }
    }

    private void Hide()
    {
        if (overlayImage != null)
        {
            overlayImage.color = new Color(0f, 0f, 0f, 0f);
        }

        if (crashText != null)
        {
            crashText.alpha = 0f;
        }
    }

    private void FollowCamera()
    {
        if (cameraRig == null)
        {
            cameraRig = FindAnyObjectByType<OVRCameraRig>(FindObjectsInactive.Include);
            if (cameraRig == null)
            {
                return;
            }
        }

        Transform eye = cameraRig.centerEyeAnchor;
        if (eye == null)
        {
            return;
        }

        if (transform.parent != eye)
        {
            transform.SetParent(eye, false);
        }

        transform.localRotation = Quaternion.identity;
        transform.localPosition = new Vector3(0f, 0f, screenDistance);
        transform.localScale = Vector3.one * canvasScale;
    }
}
