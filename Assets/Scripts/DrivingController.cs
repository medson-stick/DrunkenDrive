using Oculus.Interaction;
using Oculus.Interaction.Grab;
using Oculus.Interaction.GrabAPI;
using Oculus.Interaction.HandGrab;
using Oculus.Interaction.Locomotion;
using Oculus.Interaction.Surfaces;
using UnityEngine;

public class DrivingController : MonoBehaviour
{
    [SerializeField] private float forwardSpeed = 5f;
    [SerializeField] private float maxSteerAngle = 90f;
    [SerializeField] private float turnSpeed = 60f;
    [SerializeField] private float steerSign = 1f;
    [SerializeField] private bool lockPlayerLocomotion = true;

    private SteeringWheelTransformer steeringWheel;

    private void Awake()
    {
        LockPlayerLocomotion();

        Transform wheel = FindSteeringWheel();
        if (wheel != null)
        {
            SetUpSteeringWheel(wheel);
        }
    }

    private void Update()
    {
        float steer = 0f;

        if (steeringWheel != null)
        {
            float angle = Mathf.Clamp(steeringWheel.Angle, -maxSteerAngle, maxSteerAngle);
            steer = angle / Mathf.Max(maxSteerAngle, 1f);
        }

        transform.Rotate(Vector3.up, steer * steerSign * turnSpeed * Time.deltaTime, Space.Self);
        transform.position += transform.forward * (forwardSpeed * Time.deltaTime);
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
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "SteeringWheel")
            {
                return child;
            }
        }

        return null;
    }

    private void SetUpSteeringWheel(Transform wheel)
    {
        if (wheel.GetComponentInChildren<Collider>() == null)
        {
            AddWheelColliders(wheel);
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
    }

    private static void AddWheelColliders(Transform wheel)
    {
        MeshFilter[] meshFilters = wheel.GetComponentsInChildren<MeshFilter>(true);

        foreach (MeshFilter meshFilter in meshFilters)
        {
            if (meshFilter.sharedMesh == null || meshFilter.GetComponent<Collider>() != null)
            {
                continue;
            }

            MeshCollider meshCollider = meshFilter.gameObject.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = meshFilter.sharedMesh;
        }

        if (wheel.GetComponentInChildren<Collider>() != null)
        {
            return;
        }

        Renderer wheelRenderer = wheel.GetComponentInChildren<Renderer>();
        if (wheelRenderer == null)
        {
            return;
        }

        Bounds bounds = wheelRenderer.bounds;
        BoxCollider box = wheel.gameObject.AddComponent<BoxCollider>();
        box.center = wheel.InverseTransformPoint(bounds.center);

        Vector3 localSize = wheel.InverseTransformVector(bounds.size);
        box.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
    }
}
