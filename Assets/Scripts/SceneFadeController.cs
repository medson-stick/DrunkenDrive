using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(10000)]
public class SceneFadeController : MonoBehaviour
{
    private const float FadeDuration = 0.75f;

    private static SceneFadeController instance;

    private GameObject fadeOverlay;
    private OVRScreenFade screenFade;
    private bool transitioning;

    public static SceneFadeController Instance
    {
        get
        {
            if (instance != null)
            {
                return instance;
            }

            instance = UnityEngine.Object.FindAnyObjectByType<SceneFadeController>(FindObjectsInactive.Include);
            if (instance == null)
            {
                GameObject controller = new GameObject("Scene Fade Controller");
                instance = controller.AddComponent<SceneFadeController>();
            }

            return instance;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        fadeOverlay = new GameObject("Fade Overlay");
        fadeOverlay.transform.SetParent(transform, false);
        screenFade = fadeOverlay.AddComponent<OVRScreenFade>();

        screenFade.fadeTime = FadeDuration;
        screenFade.fadeColor = Color.black;
        screenFade.fadeOnStart = false;
        screenFade.SetExplicitFade(0f);
    }

    private void LateUpdate()
    {
        Transform target = FindActiveCamera();
        if (target != null)
        {
            transform.SetPositionAndRotation(target.position, target.rotation);
        }
    }

    public void TransitionTo(string sceneName)
    {
        if (transitioning)
        {
            return;
        }

        SceneTransitionContext.RecordCurrentScene();

        if (fadeOverlay != null && !fadeOverlay.activeSelf)
        {
            fadeOverlay.SetActive(true);
        }

        StartCoroutine(TransitionRoutine(sceneName));
    }

    private IEnumerator TransitionRoutine(string sceneName)
    {
        transitioning = true;

        yield return null;
        screenFade.FadeOut();
        yield return new WaitForSeconds(FadeDuration + 0.05f);

        SceneManager.LoadScene(sceneName);

        yield return null;
        yield return null;

        screenFade.FadeIn();
        yield return new WaitForSeconds(FadeDuration);

        if (fadeOverlay != null)
        {
            fadeOverlay.SetActive(false);
        }

        transitioning = false;
    }

    private static Transform FindActiveCamera()
    {
        OVRCameraRig cameraRig = UnityEngine.Object.FindAnyObjectByType<OVRCameraRig>(FindObjectsInactive.Exclude);
        if (cameraRig != null && cameraRig.centerEyeAnchor != null)
        {
            return cameraRig.centerEyeAnchor;
        }

        if (Camera.main != null)
        {
            return Camera.main.transform;
        }

        Camera[] cameras = Camera.allCameras;
        if (cameras.Length > 0)
        {
            return cameras[0].transform;
        }

        return null;
    }
}
