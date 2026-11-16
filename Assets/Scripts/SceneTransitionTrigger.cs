using UnityEngine;

public class SceneTransitionTrigger : MonoBehaviour
{
    private const string TargetScene = "DrivingScene";

    private bool triggered;

    private void OnTriggerEnter(Collider other)
    {
        if (triggered || !IsPlayer(other))
        {
            return;
        }

        triggered = true;
        SceneFadeController.Instance.TransitionTo(TargetScene);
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
