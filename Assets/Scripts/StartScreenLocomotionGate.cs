using Oculus.Interaction.Locomotion;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StartScreenLocomotionGate : MonoBehaviour
{
    private const string UiInterfacePath = "UIInterface";
    private const string CanvasPath = "UIInterface/Canvas";
    private const string StartButtonPath = "UIInterface/Canvas/StartPanel/StartButton";
    private const string HomeSceneName = "homescene";
    private const string DrivingSceneName = "DrivingScene";
    private const float MoveSpeed = 2.5f;
    private const float GravityScale = 1f;
    private const float TerminalVelocity = -20f;

    private OVRCameraRig cameraRig;
    private FirstPersonLocomotor firstPersonLocomotor;
    private Oculus.Interaction.Locomotion.CharacterController locomotorCharacterController;
    private OVRPlayerController ovrPlayerController;
    private Transform capsuleTransform;
    private Transform playerRoot;
    private Transform uiInterface;
    private Canvas startCanvas;
    private Button startButton;
    [SerializeField] private float turnAngle = 45f;
    [SerializeField] private float turnDeadzone = 0.8f;

    private float verticalVelocity;
    private bool canMove;
    private bool turnReady = true;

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
        EnsureGate(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureGate(scene);
    }

    private static void EnsureGate(Scene scene)
    {
        if (!scene.IsValid()
            || !string.Equals(scene.name, HomeSceneName, System.StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (UnityEngine.Object.FindAnyObjectByType<StartScreenLocomotionGate>(
                FindObjectsInactive.Include) != null)
        {
            return;
        }

        OVRCameraRig rig = UnityEngine.Object.FindAnyObjectByType<OVRCameraRig>(
            FindObjectsInactive.Include);
        GameObject gateObject = rig != null ? rig.gameObject : new GameObject("StartScreenLocomotionGate");
        gateObject.AddComponent<StartScreenLocomotionGate>();
    }

    private void Awake()
    {
        if (string.Equals(SceneManager.GetActiveScene().name, DrivingSceneName, System.StringComparison.OrdinalIgnoreCase))
        {
            DisableExternalLocomotion();
            enabled = false;
            return;
        }

        cameraRig = UnityEngine.Object.FindAnyObjectByType<OVRCameraRig>(FindObjectsInactive.Include);
        uiInterface = FindComponentByPath<Transform>(UiInterfacePath);
        startCanvas = FindComponentByPath<Canvas>(CanvasPath);
        startButton = FindComponentByPath<Button>(StartButtonPath);

        if (startButton != null)
        {
            startButton.onClick.AddListener(UnlockLocomotion);
        }

        firstPersonLocomotor = UnityEngine.Object.FindAnyObjectByType<FirstPersonLocomotor>(FindObjectsInactive.Include);
        ovrPlayerController = UnityEngine.Object.FindAnyObjectByType<OVRPlayerController>(FindObjectsInactive.Include);

        if (cameraRig != null)
        {
            Rigidbody cameraRigBody = cameraRig.GetComponent<Rigidbody>();
            if (cameraRigBody != null)
            {
                cameraRigBody.useGravity = false;
                cameraRigBody.isKinematic = true;
            }
        }

        DisableExternalLocomotion();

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

        playerRoot = FindPlayerRoot();
        RefreshMovementState(true);
    }

    private void Update()
    {
        if (string.Equals(SceneManager.GetActiveScene().name, DrivingSceneName, System.StringComparison.OrdinalIgnoreCase))
        {
            canMove = false;
            return;
        }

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
        Vector2 turnInput = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.RTouch);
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

        if (playerRoot == null)
        {
            return;
        }

        if (Mathf.Abs(turnInput.x) <= turnDeadzone)
        {
            turnReady = true;
        }
        else if (turnReady)
        {
            playerRoot.Rotate(Vector3.up, Mathf.Sign(turnInput.x) * turnAngle, Space.World);
            turnReady = false;
        }

        Vector3 horizontalDelta = direction * (MoveSpeed * Time.deltaTime);

        if (locomotorCharacterController != null && capsuleTransform != null)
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

            Vector3 desiredDelta = horizontalDelta + Vector3.up * (verticalVelocity * Time.deltaTime);
            MoveWithCharacterController(desiredDelta);
            return;
        }

        bool hasGround = TryGetGroundDistance(out float groundDistance);
        bool grounded = hasGround && groundDistance <= 0.05f;

        if (grounded)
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

        if (!grounded
            && hasGround
            && verticalVelocity < 0f
            && groundDistance <= -verticalDelta.y + 0.02f)
        {
            verticalDelta.y = -groundDistance;
            verticalVelocity = 0f;
        }

        MovePlayer(horizontalDelta + verticalDelta);
    }

    private static void DisableExternalLocomotion()
    {
        foreach (FirstPersonLocomotor locomotor in UnityEngine.Object.FindObjectsByType<FirstPersonLocomotor>(
                     FindObjectsInactive.Include))
        {
            locomotor.enabled = false;
        }

        foreach (FlyingLocomotor locomotor in UnityEngine.Object.FindObjectsByType<FlyingLocomotor>(
                     FindObjectsInactive.Include))
        {
            locomotor.enabled = false;
        }

        foreach (PlayerLocomotor locomotor in UnityEngine.Object.FindObjectsByType<PlayerLocomotor>(
                     FindObjectsInactive.Include))
        {
            locomotor.enabled = false;
        }

        foreach (OVRPlayerController controller in UnityEngine.Object.FindObjectsByType<OVRPlayerController>(
                     FindObjectsInactive.Include))
        {
            controller.EnableLinearMovement = false;
            controller.EnableRotation = false;
            controller.enabled = false;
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
        GameAudio.PlayStartButton();

        if (uiInterface != null && !transform.IsChildOf(uiInterface))
        {
            uiInterface.gameObject.SetActive(false);
        }
        else if (startCanvas != null)
        {
            startCanvas.gameObject.SetActive(false);
        }

        RefreshMovementState(true);

        PhoneStory story = UnityEngine.Object.FindAnyObjectByType<PhoneStory>(FindObjectsInactive.Include);
        if (story != null)
        {
            story.BeginStory();
        }
    }

    private void RefreshMovementState(bool force)
    {
        bool canvasActive = startCanvas != null && startCanvas.isActiveAndEnabled;
        bool buttonsActive = HasActiveButtons(uiInterface);
        bool blockedByScreen = canvasActive || buttonsActive;
        bool shouldMove = !blockedByScreen;

        if (!force && shouldMove == canMove)
        {
            return;
        }

        canMove = shouldMove;

        if (!canMove)
        {
            verticalVelocity = 0f;
            turnReady = true;
        }

        if (firstPersonLocomotor != null)
        {
            firstPersonLocomotor.enabled = false;
        }

        if (ovrPlayerController != null)
        {
            ovrPlayerController.EnableLinearMovement = canMove;
            ovrPlayerController.EnableRotation = canMove;
            ovrPlayerController.enabled = canMove;
        }
    }

    private static bool HasActiveButtons(Transform root)
    {
        if (root == null)
        {
            return false;
        }

        foreach (Button button in root.GetComponentsInChildren<Button>(true))
        {
            if (button.isActiveAndEnabled)
            {
                return true;
            }
        }

        return false;
    }

    private void MoveWithCharacterController(Vector3 desiredDelta)
    {
        Vector3 capsuleBefore = capsuleTransform.position;
        Vector3 capsuleLocalPosition = capsuleTransform.localPosition;
        Quaternion capsuleLocalRotation = capsuleTransform.localRotation;

        locomotorCharacterController.Move(desiredDelta);

        Vector3 actualDelta = capsuleTransform.position - capsuleBefore;

        if (playerRoot == null || playerRoot == capsuleTransform || playerRoot.IsChildOf(capsuleTransform))
        {
            return;
        }

        playerRoot.position += actualDelta;

        if (capsuleTransform.IsChildOf(playerRoot))
        {
            capsuleTransform.localPosition = capsuleLocalPosition;
            capsuleTransform.localRotation = capsuleLocalRotation;
        }
    }

    private Transform FindPlayerRoot()
    {
        if (cameraRig == null)
        {
            return null;
        }

        if (capsuleTransform == null || capsuleTransform == cameraRig.transform)
        {
            return cameraRig.transform;
        }

        if (cameraRig.transform.IsChildOf(capsuleTransform))
        {
            return capsuleTransform;
        }

        if (capsuleTransform.IsChildOf(cameraRig.transform))
        {
            return cameraRig.transform;
        }

        Transform candidate = cameraRig.transform.parent;
        while (candidate != null)
        {
            if (capsuleTransform.IsChildOf(candidate))
            {
                return candidate;
            }

            candidate = candidate.parent;
        }

        return cameraRig.transform;
    }

    private bool TryGetGroundDistance(out float distance)
    {
        distance = 0f;

        Vector3 origin;
        if (capsuleTransform != null && locomotorCharacterController != null)
        {
            Pose pose = locomotorCharacterController.Pose;
            origin = pose.position
                - Vector3.up * (locomotorCharacterController.Height * 0.5f + locomotorCharacterController.SkinWidth);
        }
        else if (capsuleTransform != null)
        {
            origin = capsuleTransform.position;
        }
        else
        {
            origin = playerRoot.position;
        }

        origin += Vector3.up * 0.05f;

        RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 100f, ~0, QueryTriggerInteraction.Ignore);
        float closest = float.PositiveInfinity;

        foreach (RaycastHit hit in hits)
        {
            Transform hitTransform = hit.collider.transform;

            if (hitTransform == playerRoot || hitTransform.IsChildOf(playerRoot))
            {
                continue;
            }

            if (capsuleTransform != null
                && (hitTransform == capsuleTransform || hitTransform.IsChildOf(capsuleTransform)))
            {
                continue;
            }

            if (hit.distance < closest)
            {
                closest = hit.distance;
            }
        }

        if (float.IsPositiveInfinity(closest))
        {
            return false;
        }

        distance = Mathf.Max(0f, closest - 0.05f);
        return true;
    }

    private void MovePlayer(Vector3 delta)
    {
        Vector3 horizontal = new Vector3(delta.x, 0f, delta.z);
        float horizontalDistance = horizontal.magnitude;

        if (horizontalDistance > 0.0001f)
        {
            Vector3 direction = horizontal / horizontalDistance;
            Vector3 origin = playerRoot.position + Vector3.up * 0.9f;

            if (Physics.SphereCast(
                    origin,
                    0.3f,
                    direction,
                    out RaycastHit hit,
                    horizontalDistance + 0.05f,
                    ~0,
                    QueryTriggerInteraction.Ignore)
                && IsPlayerCollider(hit.collider) == false
                && HasTagInParents(hit.collider.transform, "Furniture"))
            {
                horizontal = direction * Mathf.Max(0f, hit.distance - 0.05f);
            }
        }

        Vector3 adjustedDelta = horizontal + Vector3.up * delta.y;
        playerRoot.position += adjustedDelta;

        if (capsuleTransform == null
            || capsuleTransform == playerRoot
            || capsuleTransform.IsChildOf(playerRoot)
            || playerRoot.IsChildOf(capsuleTransform))
        {
            return;
        }

        capsuleTransform.position += adjustedDelta;
    }

    private bool IsPlayerCollider(Collider collider)
    {
        Transform hitTransform = collider.transform;

        if (hitTransform == playerRoot || hitTransform.IsChildOf(playerRoot))
        {
            return true;
        }

        return capsuleTransform != null
            && (hitTransform == capsuleTransform || hitTransform.IsChildOf(capsuleTransform));
    }

    private static bool HasTagInParents(Transform target, string tag)
    {
        Transform current = target;

        while (current != null)
        {
            if (current.CompareTag(tag))
            {
                return true;
            }

            current = current.parent;
        }

        return false;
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
