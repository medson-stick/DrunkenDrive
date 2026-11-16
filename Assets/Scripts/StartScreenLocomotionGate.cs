using Oculus.Interaction.Locomotion;
using UnityEngine;
using UnityEngine.UI;

public class StartScreenLocomotionGate : MonoBehaviour
{
    private const string CanvasPath = "UIInterface/Canvas";
    private const string StartButtonPath = "UIInterface/Canvas/StartPanel/StartButton";
    private const float MoveSpeed = 2.5f;

    private OVRCameraRig cameraRig;
    private FirstPersonLocomotor firstPersonLocomotor;
    private OVRPlayerController ovrPlayerController;
    private Transform playerRoot;
    private Canvas startCanvas;
    private Button startButton;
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

        EnsureGround();

        if (firstPersonLocomotor == null && ovrPlayerController == null && cameraRig != null)
        {
            CreateFallbackLocomotion();
        }

        ConfigureFirstPersonLocomotor();
        RefreshMovementState(true);
    }

    private void Start()
    {
        ConfigureFirstPersonLocomotor();
        RefreshMovementState(true);
    }

    private void Update()
    {
        RefreshMovementState(false);

        if (!canMove || firstPersonLocomotor != null || ovrPlayerController != null || playerRoot == null)
        {
            return;
        }

        Vector2 input = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.LTouch);
        if (input.sqrMagnitude < 0.02f)
        {
            return;
        }

        Transform head = cameraRig != null && cameraRig.centerEyeAnchor != null
            ? cameraRig.centerEyeAnchor
            : transform;

        Vector3 forward = head.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = transform.forward;
        }

        Vector3 right = head.right;
        right.y = 0f;

        forward.Normalize();
        right.Normalize();

        Vector3 direction = forward * input.y + right * input.x;
        if (direction.sqrMagnitude > 1f)
        {
            direction.Normalize();
        }

        playerRoot.position += direction * (MoveSpeed * Time.deltaTime);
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

        if (firstPersonLocomotor != null)
        {
            firstPersonLocomotor.enabled = canMove;
        }

        if (ovrPlayerController != null)
        {
            ovrPlayerController.EnableLinearMovement = canMove;
            ovrPlayerController.EnableRotation = canMove;
        }
    }

    private void ConfigureFirstPersonLocomotor()
    {
        if (firstPersonLocomotor == null || cameraRig == null)
        {
            return;
        }

        firstPersonLocomotor.InjectPlayerOrigin(cameraRig.transform);

        if (cameraRig.centerEyeAnchor != null)
        {
            firstPersonLocomotor.InjectPlayerEyes(cameraRig.centerEyeAnchor);
        }
    }

    private void CreateFallbackLocomotion()
    {
        playerRoot = new GameObject("Locomotion Player").transform;
        playerRoot.SetPositionAndRotation(cameraRig.transform.position, cameraRig.transform.rotation);
        cameraRig.transform.SetParent(playerRoot, true);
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
