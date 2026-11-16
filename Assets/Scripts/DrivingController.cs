using Oculus.Interaction;
using Oculus.Interaction.Grab;
using Oculus.Interaction.GrabAPI;
using Oculus.Interaction.HandGrab;
using Oculus.Interaction.Locomotion;
using Oculus.Interaction.Surfaces;
using UnityEngine;

[DefaultExecutionOrder(10000)]
public class DrivingController : MonoBehaviour
{
    [SerializeField] private float forwardSpeed = 5f;
    [SerializeField] private float maxSteerAngle = 90f;
    [SerializeField] private float turnSpeed = 60f;
    [SerializeField] private float steerSign = 1f;
    [SerializeField] private bool lockPlayerLocomotion = true;

    private SteeringWheelTransformer steeringWheel;
    private OVRCameraRig cameraRig;
    private CapsuleCollider playerCapsule;
    private Transform interactionRig;
    private Vector3 manualLastDirection;
    private Quaternion manualStartRotation;
    private float manualAngle;
    private float manualStartAngle;
    private bool manualActive;
    private bool manualHasAngle;

    private void Awake()
    {
        LockPlayerLocomotion();
        SetUpCameraAlignment();

        Transform wheel = FindSteeringWheel();
        if (wheel != null)
        {
            SetUpSteeringWheel(wheel);
        }
        else
        {
            Debug.LogError("[DrivingController] No child named 'SteeringWheel' was found under Car.", this);
        }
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

    private void SetUpCameraAlignment()
    {
        cameraRig = UnityEngine.Object.FindAnyObjectByType<OVRCameraRig>(FindObjectsInactive.Include);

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
                if (capsule.gameObject.name.Contains("PlayerController"))
                {
                    playerCapsule = capsule;
                    break;
                }
            }

            if (playerCapsule == null && capsules.Length > 0)
            {
                playerCapsule = capsules[0];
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

    private void Update()
    {
        UpdateManualSteering();

        float steer = 0f;

        if (steeringWheel != null)
        {
            float angle = steeringWheel.IsGrabbed || !manualHasAngle
                ? steeringWheel.Angle
                : manualAngle;

            angle = Mathf.Clamp(angle, -maxSteerAngle, maxSteerAngle);
            steer = angle / Mathf.Max(maxSteerAngle, 1f);
        }

        transform.Rotate(Vector3.up, steer * steerSign * turnSpeed * Time.deltaTime, Space.Self);
        transform.position += transform.forward * (forwardSpeed * Time.deltaTime);
    }

    private void UpdateManualSteering()
    {
        if (steeringWheel == null || steeringWheel.IsGrabbed)
        {
            manualActive = false;
            return;
        }

        bool leftGrip = OVRInput.Get(OVRInput.Button.PrimaryHandTrigger, OVRInput.Controller.LTouch);
        bool rightGrip = OVRInput.Get(OVRInput.Button.SecondaryHandTrigger, OVRInput.Controller.RTouch);

        if (!leftGrip && !rightGrip)
        {
            manualActive = false;
            return;
        }

        OVRInput.Controller controller = leftGrip ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;
        Transform trackingSpace = cameraRig != null ? cameraRig.trackingSpace : transform;

        Vector3 controllerPosition = trackingSpace.TransformPoint(
            OVRInput.GetLocalControllerPosition(controller));

        Transform wheelTransform = steeringWheel.transform;
        Vector3 axis = wheelTransform.TransformDirection(Vector3.up).normalized;
        Vector3 offset = controllerPosition - wheelTransform.position;
        offset -= axis * Vector3.Dot(offset, axis);

        if (offset.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Vector3 direction = offset.normalized;

        if (!manualActive)
        {
            manualActive = true;
            manualHasAngle = true;
            manualStartRotation = wheelTransform.localRotation;
            manualStartAngle = manualAngle;
            manualLastDirection = direction;
            Debug.Log("[DrivingController] Controller grip steering engaged.", this);
            return;
        }

        float deltaAngle = Vector3.SignedAngle(manualLastDirection, direction, axis);
        manualAngle += deltaAngle;
        manualLastDirection = direction;

        wheelTransform.localRotation = manualStartRotation
            * Quaternion.AngleAxis(manualAngle - manualStartAngle, Vector3.up);
    }

    private void LockPlayerLocomotion()
    {
        if (!lockPlayerLocomotion)
        {
            return;
        }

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

        foreach (StartScreenLocomotionGate gate in UnityEngine.Object.FindObjectsByType<StartScreenLocomotionGate>(
                     FindObjectsInactive.Include))
        {
            gate.enabled = false;
        }
    }

    private Transform FindSteeringWheel()
    {
        Transform best = null;
        int bestDepth = int.MaxValue;

        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child.name != "SteeringWheel")
            {
                continue;
            }

            int depth = 0;
            Transform current = child;
            while (current != null && current != transform)
            {
                depth++;
                current = current.parent;
            }

            if (depth < bestDepth)
            {
                best = child;
                bestDepth = depth;
            }
        }

        return best;
    }

    private void SetUpSteeringWheel(Transform wheel)
    {
        Debug.Log($"[DrivingController] Setting up steering wheel '{wheel.name}'.", this);

        if (wheel.GetComponentInChildren<Collider>() == null)
        {
            AddWheelColliders(wheel);
        }

        foreach (MeshCollider meshCollider in wheel.GetComponentsInChildren<MeshCollider>(true))
        {
            meshCollider.convex = true;
        }

        Rigidbody body = wheel.GetComponent<Rigidbody>();
        if (body == null)
        {
            body = wheel.gameObject.AddComponent<Rigidbody>();
        }

        body.isKinematic = true;
        body.useGravity = false;

        steeringWheel = wheel.GetComponent<SteeringWheelTransformer>();
        if (steeringWheel == null)
        {
            steeringWheel = wheel.gameObject.AddComponent<SteeringWheelTransformer>();
        }

        foreach (MonoBehaviour behaviour in wheel.GetComponents<MonoBehaviour>())
        {
            if (behaviour != steeringWheel && behaviour is ITransformer)
            {
                Destroy(behaviour);
            }
        }

        Grabbable grabbable = wheel.GetComponent<Grabbable>();
        if (grabbable == null)
        {
            grabbable = wheel.gameObject.AddComponent<Grabbable>();
        }

        grabbable.InjectOptionalOneGrabTransformer(steeringWheel);
        grabbable.InjectOptionalTwoGrabTransformer(steeringWheel);

        GrabInteractable grabInteractable = wheel.GetComponent<GrabInteractable>();
        if (grabInteractable == null)
        {
            grabInteractable = wheel.gameObject.AddComponent<GrabInteractable>();
        }

        grabInteractable.InjectAllGrabInteractable(body);
        grabInteractable.InjectOptionalPointableElement(grabbable);

        HandGrabInteractable handGrabInteractable = wheel.GetComponent<HandGrabInteractable>();
        if (handGrabInteractable == null)
        {
            handGrabInteractable = wheel.gameObject.AddComponent<HandGrabInteractable>();
        }

        handGrabInteractable.InjectAllHandGrabInteractable(
            GrabTypeFlags.All,
            body,
            GrabbingRule.DefaultPinchRule,
            GrabbingRule.DefaultPalmRule);

        SteeringWheelHandGrabMovement handGrabMovement = wheel.GetComponent<SteeringWheelHandGrabMovement>();
        if (handGrabMovement == null)
        {
            handGrabMovement = wheel.gameObject.AddComponent<SteeringWheelHandGrabMovement>();
        }

        handGrabInteractable.InjectOptionalMovementProvider(handGrabMovement);

        Collider wheelCollider = wheel.GetComponentInChildren<Collider>();
        if (wheelCollider == null)
        {
            return;
        }

        ColliderSurface colliderSurface = wheel.GetComponent<ColliderSurface>();
        if (colliderSurface == null)
        {
            colliderSurface = wheel.gameObject.AddComponent<ColliderSurface>();
        }

        colliderSurface.InjectAllColliderSurface(wheelCollider);

        RayInteractable rayInteractable = wheel.GetComponent<RayInteractable>();
        if (rayInteractable == null)
        {
            rayInteractable = wheel.gameObject.AddComponent<RayInteractable>();
        }

        rayInteractable.InjectAllRayInteractable(colliderSurface);
        rayInteractable.InjectOptionalPointableElement(grabbable);

        Debug.Log(
            $"[DrivingController] Steering wheel setup complete. Collider={wheelCollider.GetType().Name}, " +
            $"GrabInteractable={grabInteractable != null}, HandGrabInteractable={handGrabInteractable != null}, " +
            $"RayInteractable={rayInteractable != null}.",
            this);
    }

    private static void AddWheelColliders(Transform wheel)
    {
        foreach (MeshCollider meshCollider in wheel.GetComponentsInChildren<MeshCollider>(true))
        {
            meshCollider.convex = true;
        }

        if (wheel.GetComponentInChildren<Collider>() != null)
        {
            return;
        }

        bool hasBounds = false;
        Bounds localBounds = new Bounds();

        foreach (MeshFilter meshFilter in wheel.GetComponentsInChildren<MeshFilter>(true))
        {
            if (meshFilter.sharedMesh == null)
            {
                continue;
            }

            Bounds meshBounds = meshFilter.sharedMesh.bounds;
            Vector3 min = meshBounds.min;
            Vector3 max = meshBounds.max;

            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3(
                    (i & 1) == 0 ? min.x : max.x,
                    (i & 2) == 0 ? min.y : max.y,
                    (i & 4) == 0 ? min.z : max.z);

                Vector3 worldCorner = meshFilter.transform.TransformPoint(corner);
                Vector3 localCorner = wheel.InverseTransformPoint(worldCorner);

                if (!hasBounds)
                {
                    localBounds = new Bounds(localCorner, Vector3.zero);
                    hasBounds = true;
                }
                else
                {
                    localBounds.Encapsulate(localCorner);
                }
            }
        }

        if (!hasBounds)
        {
            Renderer wheelRenderer = wheel.GetComponentInChildren<Renderer>();
            if (wheelRenderer == null)
            {
                return;
            }

            Bounds worldBounds = wheelRenderer.bounds;
            Vector3 localCenter = wheel.InverseTransformPoint(worldBounds.center);
            Vector3 localSize = wheel.InverseTransformVector(worldBounds.size);

            localBounds = new Bounds(
                localCenter,
                new Vector3(
                    Mathf.Abs(localSize.x),
                    Mathf.Abs(localSize.y),
                    Mathf.Abs(localSize.z)));
            hasBounds = true;
        }

        BoxCollider box = wheel.gameObject.AddComponent<BoxCollider>();
        box.center = localBounds.center;
        box.size = new Vector3(
            Mathf.Max(localBounds.size.x, 0.01f),
            Mathf.Max(localBounds.size.y, 0.01f),
            Mathf.Max(localBounds.size.z, 0.01f));
    }
}
