using Oculus.Interaction.Locomotion;
using UnityEngine;
using UnityEngine.UI;

public class StartScreenLocomotionGate : MonoBehaviour
{
    private const string CanvasPath = "UIInterface/Canvas";
    private const string StartButtonPath = "UIInterface/Canvas/StartPanel/StartButton";
    private const float MoveSpeed = 2.5f;
    private const float GravityScale = 1f;
    private const float TerminalVelocity = -20f;

    private OVRCameraRig cameraRig;
    private FirstPersonLocomotor firstPersonLocomotor;
    private Oculus.Interaction.Locomotion.CharacterController locomotorCharacterController;
    private OVRPlayerController ovrPlayerController;
    private Transform capsuleTransform;
    private Canvas startCanvas;
    private Button startButton;
    private Vector3 cameraOffset;
    private bool cameraOffsetInitialized;
    private float verticalVelocity;
    private bool locomotionUnlocked;
    private bool canMove;

    private void Awake()
    {
        cameraRig = UnityEngine.Object.FindAnyObjectByType<OVRCameraRig>(FindObjectsInactive.Include);
        startCanvas = FindComponentByPath<Canvas>(CanvasPath);
        startButton = FindComponentByPath<Button>(StartButtonPath);

        if (startButton != null)
        {
            startButton.onClick.AddListener(UnlockLocomotion);
        }

        firstPersonLocomotor = UnityEngine.Object.FindAnyObjectByType<FirstPersonLocomotor>(FindObjectsInactive.Include);
        ovrPlayerController = UnityEngine.Object.FindAnyObjectByType<OVRPlayerController>(FindObjectsInactive.Include);

        if (firstPersonLocomotor != null)
        {
            locomotorCharacterController =
                firstPersonLocomotor.GetComponentInParent<Oculus.Interaction.Locomotion.CharacterController>();
            if (locomotorCharacterController == null)
            {
                locomotorCharacterController =
                    firstPersonLocomotor.GetComponentInChildren<Oculus.Interaction.Locomotion.CharacterController>();
            }
        }

        if (locomotorCharacterController == null)
        {
            locomotorCharacterController =
                UnityEngine.Object.FindAnyObjectByType<Oculus.Interaction.Locomotion.CharacterController>(
                    FindObjectsInactive.Include);
        }

        if (locomotorCharacterController != null)
        {
            capsuleTransform = locomotorCharacterController.transform;
        }
        else if (firstPersonLocomotor != null)
        {
            capsuleTransform = firstPersonLocomotor.transform;
        }

        InitializeCameraOffset();
        EnsureGround();
        RefreshMovementState(true);
    }

    private void Update()
    {
        if (firstPersonLocomotor != null && firstPersonLocomotor.enabled)
        {
            firstPersonLocomotor.enabled = false;
        }

        RefreshMovementState(false);

        if (!canMove || ovrPlayerController != null || cameraRig == null)
        {
            return;
        }

        Vector2 input = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.LTouch);
        Vector3 direction = Vector3.zero;

        if (input.sqrMagnitude >= 0.02f)
        {
            Transform head = cameraRig.centerEyeAnchor != null
                ? cameraRig.centerEyeAnchor
                : cameraRig.transform;

            Vector3 forward = head.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
            {
                forward = cameraRig.transform.forward;
                forward.y = 0f;
            }

            Vector3 right = head.right;
            right.y = 0f;

            forward.Normalize();
            right.Normalize();

            direction = forward * input.y + right * input.x;
            if (direction.sqrMagnitude > 1f)
            {
                direction.Normalize();
            }
        }

        Vector3 horizontalDelta = direction * (MoveSpeed * Time.deltaTime);

        if (capsuleTransform != null && locomotorCharacterController != null)
        {
            if (locomotorCharacterController.IsGrounded)
            {
                if (verticalVelocity < 0f)
                {
                    verticalVelocity = 0f;
                }
            }
            else
            {
                verticalVelocity += Physics.gravity.y * GravityScale * Time.deltaTime;
                verticalVelocity = Mathf.Max(verticalVelocity, TerminalVelocity);
            }

            Vector3 verticalDelta = Vector3.up * (verticalVelocity * Time.deltaTime);
            locomotorCharacterController.Move(horizontalDelta + verticalDelta);
            SyncCameraToCapsule();
        }
        else
        {
            cameraRig.transform.position += horizontalDelta;
        }
    }

    private void OnDestroy()
    {
        if (startButton != null)
        {
            startButton.onClick.RemoveListener(UnlockLocomotion);
        }
    }

    private void UnlockLocomotion()
    {
        locomotionUnlocked = true;

        if (startCanvas != null)
        {
            startCanvas.gameObject.SetActive(false);
        }

        RefreshMovementState(true);
    }

    private void RefreshMovementState(bool force)
    {
        bool blockedByScreen = startCanvas != null && startCanvas.gameObject.activeInHierarchy;
        bool shouldMove = !blockedByScreen && (locomotionUnlocked || startCanvas == null);

        if (!force && shouldMove == canMove)
        {
            return;
        }

        canMove = shouldMove;

        if (!canMove)
        {
            verticalVelocity = 0f;
        }

        if (firstPersonLocomotor != null)
        {
            firstPersonLocomotor.enabled = false;
        }

        if (ovrPlayerController != null)
        {
            ovrPlayerController.EnableLinearMovement = canMove;
            ovrPlayerController.EnableRotation = canMove;
        }
    }

    private void InitializeCameraOffset()
    {
        cameraOffsetInitialized = false;

        if (cameraRig == null || capsuleTransform == null || capsuleTransform == cameraRig.transform)
        {
            return;
        }

        if (cameraRig.transform.IsChildOf(capsuleTransform) || capsuleTransform.IsChildOf(cameraRig.transform))
        {
            return;
        }

        cameraOffset = cameraRig.transform.position - capsuleTransform.position;
        cameraOffsetInitialized = true;
    }

    private void SyncCameraToCapsule()
    {
        if (!cameraOffsetInitialized || cameraRig == null || capsuleTransform == null)
        {
            return;
        }

        cameraRig.transform.position = capsuleTransform.position + cameraOffset;
    }

    private static void EnsureGround()
    {
        GameObject floor = GameObject.Find("Floor");
        if (floor == null)
        {
            return;
        }

        foreach (Collider collider in floor.GetComponentsInChildren<Collider>())
        {
            if (!collider.isTrigger)
            {
                return;
            }
        }

        Renderer[] renderers = floor.GetComponentsInChildren<Renderer>();
        foreach (Renderer floorRenderer in renderers)
        {
            Bounds bounds = floorRenderer.bounds;
            Vector3 size = bounds.size;
            size.y = Mathf.Max(size.y, 0.2f);

            GameObject ground = new GameObject("Locomotion Ground");
            ground.transform.position = bounds.center;

            BoxCollider box = ground.AddComponent<BoxCollider>();
            box.size = size;
        }
    }

    private static T FindComponentByPath<T>(string path) where T : Component
    {
        GameObject target = GameObject.Find(path);
        if (target != null)
        {
            T component = target.GetComponent<T>();
            if (component != null)
            {
                return component;
            }
        }

        string targetName = path.Substring(path.LastIndexOf('/') + 1);
        T[] candidates = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include);
        foreach (T candidate in candidates)
        {
            if (candidate.gameObject.name == targetName)
            {
                return candidate;
            }
        }

        return null;
    }
}
