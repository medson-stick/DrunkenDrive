using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PhoneStory : MonoBehaviour
{
    private const string HomeSceneName = "homescene";
    private const string PrefabResourcePath = "PhoneStory";

    [SerializeField] private RectTransform phonePanel;
    [SerializeField] private float initialDelay = 15f;
    [SerializeField] private float visibleDuration = 10f;
    [SerializeField] private float slideDuration = 0.5f;
    [SerializeField] private float slideDistance = 900f;

    [Header("Triggering")]
    [SerializeField] private bool autoStart;
    [SerializeField] private bool manageLeaveTriggers = true;

    [Header("Hand Placement")]
    [Tooltip("Optional. Defaults to the OVRCameraRig right hand anchor.")]
    [SerializeField] private Transform handAnchor;
    [SerializeField] private float handHeight = 0.12f;
    [SerializeField] private float canvasScale = 0.0002f;

    private Vector2 shownPosition;
    private SceneTransitionTrigger[] leaveTriggers;
    private OVRCameraRig cameraRig;
    private bool started;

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
        Ensure(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Ensure(scene);
    }

    private static void Ensure(Scene scene)
    {
        if (!scene.IsValid()
            || !string.Equals(scene.name, HomeSceneName, System.StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (UnityEngine.Object.FindAnyObjectByType<PhoneStory>(FindObjectsInactive.Include) != null)
        {
            return;
        }

        GameObject prefab = Resources.Load<GameObject>(PrefabResourcePath);
        if (prefab == null)
        {
            Debug.LogWarning("[PhoneStory] PhoneStory prefab was not found in a Resources folder.");
            return;
        }

        Instantiate(prefab);
    }

    private void Awake()
    {
        cameraRig = FindAnyObjectByType<OVRCameraRig>(FindObjectsInactive.Include);

        if (phonePanel != null)
        {
            shownPosition = phonePanel.anchoredPosition;
            phonePanel.anchoredPosition = shownPosition + Vector2.left * slideDistance;
            phonePanel.gameObject.SetActive(false);
        }

        if (manageLeaveTriggers)
        {
            leaveTriggers = FindObjectsByType<SceneTransitionTrigger>(FindObjectsInactive.Include);
            SetLeaveTriggersActive(false);
        }

        FollowHand();
    }

    private void Start()
    {
        if (autoStart)
        {
            BeginStory();
        }
    }

    private void LateUpdate()
    {
        FollowHand();
    }

    public void BeginStory()
    {
        if (started)
        {
            return;
        }

        started = true;
        StartCoroutine(StoryRoutine());
    }

    private IEnumerator StoryRoutine()
    {
        yield return new WaitForSeconds(initialDelay);

        if (phonePanel == null)
        {
            yield break;
        }

        SetLeaveTriggersActive(true);

        phonePanel.anchoredPosition = shownPosition + Vector2.left * slideDistance;
        phonePanel.gameObject.SetActive(true);
        GameAudio.PlayPhoneBuzz();

        yield return SlideTo(shownPosition);
        yield return new WaitForSeconds(visibleDuration);
        yield return SlideTo(shownPosition + Vector2.left * slideDistance);

        phonePanel.gameObject.SetActive(false);
    }

    private IEnumerator SlideTo(Vector2 target)
    {
        if (slideDuration <= 0.001f)
        {
            phonePanel.anchoredPosition = target;
            yield break;
        }

        Vector2 start = phonePanel.anchoredPosition;
        float elapsed = 0f;

        while (elapsed < slideDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / slideDuration);
            phonePanel.anchoredPosition = Vector2.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        phonePanel.anchoredPosition = target;
    }

    private void FollowHand()
    {
        if (cameraRig == null)
        {
            cameraRig = FindAnyObjectByType<OVRCameraRig>(FindObjectsInactive.Include);
            if (cameraRig == null)
            {
                return;
            }
        }

        Transform hand = handAnchor != null ? handAnchor : cameraRig.rightHandAnchor;
        if (hand == null)
        {
            return;
        }

        transform.position = hand.position + Vector3.up * handHeight;
        transform.localScale = Vector3.one * canvasScale;

        Transform eye = cameraRig.centerEyeAnchor;
        if (eye == null)
        {
            return;
        }

        Vector3 awayFromEye = transform.position - eye.position;
        if (awayFromEye.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(awayFromEye, Vector3.up);
        }
    }

    private void SetLeaveTriggersActive(bool active)
    {
        if (leaveTriggers == null)
        {
            return;
        }

        foreach (SceneTransitionTrigger trigger in leaveTriggers)
        {
            if (trigger != null)
            {
                trigger.gameObject.SetActive(active);
            }
        }
    }
}
