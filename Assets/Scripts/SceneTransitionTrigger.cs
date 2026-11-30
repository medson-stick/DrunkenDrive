using UnityEngine;

public class SceneTransitionTrigger : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Name of the scene to load. The scene must be added to Build Settings.")]
    private string targetSceneName = "DrivingScene";

    [SerializeField]
    [Tooltip("Play the door/transition sound when this trigger fires.")]
    private bool playTransitionSound = true;

    private static float suppressedUntil;

    private bool triggered;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        suppressedUntil = 0f;
    }

    public static void SuppressTriggers(float duration)
    {
        suppressedUntil = Mathf.Max(suppressedUntil, Time.time + Mathf.Max(0f, duration));
    }

    private void OnTriggerEnter(Collider other)
    {
        if (triggered || Time.time < suppressedUntil || !IsPlayer(other))
        {
            return;
        }

        string sceneName = targetSceneName != null ? targetSceneName.Trim() : string.Empty;
        if (string.IsNullOrEmpty(sceneName))
        {
            return;
        }

        triggered = true;

        if (playTransitionSound)
        {
            GameAudio.PlaySceneTransition();
        }

        SceneFadeController.Instance.TransitionTo(sceneName);
    }

    private static bool IsPlayer(Collider other)
    {
        if (other == null)
        {
            return false;
        }

        if (other.CompareTag("Player"))
        {
            return true;
        }

        Rigidbody body = other.attachedRigidbody;
        if (body != null && body.CompareTag("Player"))
        {
            return true;
        }

        Transform current = other.transform;
        while (current != null)
        {
            if (current.CompareTag("Player"))
            {
                return true;
            }

            current = current.parent;
        }

        if (other.GetComponentInParent<OVRCameraRig>() != null)
        {
            return true;
        }

        return other.GetComponentInParent<Oculus.Interaction.Locomotion.CharacterController>() != null;
    }
}
