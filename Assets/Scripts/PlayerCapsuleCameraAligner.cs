using Oculus.Interaction.Locomotion;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(10001)]
public class PlayerCapsuleCameraAligner : MonoBehaviour
{
    private OVRCameraRig cameraRig;
    private CapsuleCollider playerCapsule;
    private Transform interactionRig;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        EnsureForActiveScene();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureForActiveScene();
    }

    private static void EnsureForActiveScene()
    {
        if (UnityEngine.Object.FindAnyObjectByType<DrivingController>(FindObjectsInactive.Include) != null)
        {
            return;
        }

        OVRCameraRig rig = UnityEngine.Object.FindAnyObjectByType<OVRCameraRig>(FindObjectsInactive.Include);
        if (rig == null || rig.GetComponent<PlayerCapsuleCameraAligner>() != null)
        {
            return;
        }

        rig.gameObject.AddComponent<PlayerCapsuleCameraAligner>();
    }

    private void Awake()
    {
        cameraRig = GetComponent<OVRCameraRig>();
        if (cameraRig == null)
        {
            cameraRig = UnityEngine.Object.FindAnyObjectByType<OVRCameraRig>(FindObjectsInactive.Include);
        }

        Oculus.Interaction.Locomotion.CharacterController locomotor =
            UnityEngine.Object.FindAnyObjectByType<Oculus.Interaction.Locomotion.CharacterController>(
                FindObjectsInactive.Include);

        if (locomotor != null)
        {
            playerCapsule = locomotor.GetComponent<CapsuleCollider>();
            if (playerCapsule == null)
            {
                playerCapsule = locomotor.GetComponentInChildren<CapsuleCollider>();
            }
        }

        if (playerCapsule == null)
        {
            CapsuleCollider[] capsules =
                UnityEngine.Object.FindObjectsByType<CapsuleCollider>(FindObjectsInactive.Include);

            foreach (CapsuleCollider capsule in capsules)
            {
                if (capsule.gameObject.name.Contains("PlayerController")
                    || HasPlayerTag(capsule.transform))
                {
                    playerCapsule = capsule;
                    break;
                }
            }
        }

        if (playerCapsule == null || cameraRig == null)
        {
            return;
        }

        Transform candidate = playerCapsule.transform;
        while (candidate.parent != null && candidate.parent != cameraRig.transform)
        {
            candidate = candidate.parent;
        }

        interactionRig = candidate.parent == cameraRig.transform ? candidate : null;
    }

    private static bool HasPlayerTag(Transform target)
    {
        Transform current = target;

        while (current != null)
        {
            if (current.CompareTag("Player"))
            {
                return true;
            }

            current = current.parent;
        }

        return false;
    }

    private void LateUpdate()
    {
        if (cameraRig == null || cameraRig.centerEyeAnchor == null || playerCapsule == null)
        {
            return;
        }

        float capsuleTop = playerCapsule.bounds.max.y;
        float cameraY = cameraRig.centerEyeAnchor.position.y;
        float delta = cameraY - capsuleTop;

        if (Mathf.Abs(delta) < 0.001f)
        {
            return;
        }

        Transform rigRoot = cameraRig.transform;
        rigRoot.position -= Vector3.up * delta;

        if (interactionRig != null && interactionRig != rigRoot)
        {
            interactionRig.position += Vector3.up * delta;
        }
        else
        {
            playerCapsule.transform.position += Vector3.up * delta;
        }
    }
}
