using System.Collections.Generic;
using Oculus.Interaction;
using UnityEngine;

public class SteeringWheelTransformer : MonoBehaviour, ITransformer
{
    [SerializeField]
    [Tooltip("Degrees per second the wheel recenters when it is not being held.")]
    private float returnSpeed = 240f;

    [SerializeField]
    [Tooltip("Maximum degrees per second the wheel can rotate while being steered.")]
    private float maxTurnSpeed = 240f;

    public float Angle { get; private set; }
    public bool IsGrabbed { get; private set; }
    public bool ManualHeld { get; set; }

    public float ReturnSpeed
    {
        get => returnSpeed;
        set => returnSpeed = Mathf.Max(0f, value);
    }

    private IGrabbable grabbable;
    private Transform referenceSpace;
    private Vector3 localAxis;
    private Quaternion restLocalRotation;
    private Vector3 lastGrabDirection;
    private Quaternion lastGrabRotation;
    private float targetAngle;
    private bool hasGrabDirection;
    private bool hasGrabRotation;
    private bool restCaptured;

    private void Awake()
    {
        CaptureRestRotation();
    }

    public void Initialize(IGrabbable grabbable)
    {
        this.grabbable = grabbable;
        referenceSpace = transform.parent != null ? transform.parent : transform;
        localAxis = Vector3.up;
        CaptureRestRotation();
    }

    private void Update()
    {
        if (!restCaptured)
        {
            return;
        }

        bool returning = !IsGrabbed && !ManualHeld;
        if (returning)
        {
            targetAngle = 0f;
        }

        float rate = returning ? returnSpeed : maxTurnSpeed;
        Angle = Mathf.MoveTowards(Angle, targetAngle, rate * Time.deltaTime);

        if (returning && Mathf.Abs(Angle) <= 0.01f)
        {
            Angle = 0f;
            targetAngle = 0f;
        }

        ApplyRotation();
    }

    private void CaptureRestRotation()
    {
        if (restCaptured)
        {
            return;
        }

        restLocalRotation = transform.localRotation;
        restCaptured = true;
    }

    private void ApplyRotation()
    {
        transform.localRotation = restLocalRotation * Quaternion.AngleAxis(Angle, localAxis);
    }

    public void SetAngle(float angle)
    {
        CaptureRestRotation();
        targetAngle = angle;
    }

    public void Center()
    {
        CaptureRestRotation();
        Angle = 0f;
        targetAngle = 0f;
        ApplyRotation();
    }

    public void BeginTransform()
    {
        IsGrabbed = true;
        targetAngle = Angle;
        hasGrabDirection = TryGetGrabDirection(out lastGrabDirection, out Vector3 _);
        hasGrabRotation = TryGetGrabRotation(out lastGrabRotation);
    }

    public void UpdateTransform()
    {
        Vector3 axis = GetAxisInReference();
        if (axis.sqrMagnitude < 0.000001f)
        {
            return;
        }

        bool hasDirection = TryGetGrabDirection(out Vector3 currentDirection, out Vector3 _);
        bool hasRotation = TryGetGrabRotation(out Quaternion currentRotation);

        if (!hasGrabDirection && !hasGrabRotation)
        {
            lastGrabDirection = currentDirection;
            lastGrabRotation = currentRotation;
            hasGrabDirection = hasDirection;
            hasGrabRotation = hasRotation;
            return;
        }

        float positionDelta = 0f;
        float rotationDelta = 0f;

        if (hasDirection && hasGrabDirection)
        {
            positionDelta = Vector3.SignedAngle(lastGrabDirection, currentDirection, axis);
        }

        if (hasRotation && hasGrabRotation)
        {
            Quaternion rotationChange = currentRotation * Quaternion.Inverse(lastGrabRotation);
            rotationChange.ToAngleAxis(out float angle, out Vector3 rotationAxis);
            angle = Mathf.DeltaAngle(0f, angle);
            rotationDelta = angle * Vector3.Dot(rotationAxis, axis);
        }

        float deltaAngle;

        if (hasDirection && hasGrabDirection && Mathf.Abs(positionDelta) > 0.25f)
        {
            deltaAngle = positionDelta;
        }
        else if (hasRotation && hasGrabRotation)
        {
            deltaAngle = rotationDelta;
        }
        else if (hasDirection && hasGrabDirection)
        {
            deltaAngle = positionDelta;
        }
        else
        {
            deltaAngle = 0f;
        }

        targetAngle += deltaAngle;

        if (hasDirection)
        {
            lastGrabDirection = currentDirection;
            hasGrabDirection = true;
        }

        if (hasRotation)
        {
            lastGrabRotation = currentRotation;
            hasGrabRotation = true;
        }
    }

    public void EndTransform()
    {
        IsGrabbed = false;
        hasGrabDirection = false;
        hasGrabRotation = false;
    }

    private Vector3 GetAxisInReference()
    {
        if (referenceSpace == null)
        {
            return Vector3.zero;
        }

        Vector3 axis = referenceSpace.InverseTransformDirection(transform.TransformDirection(localAxis));
        return axis.sqrMagnitude > 0.000001f ? axis.normalized : Vector3.zero;
    }

    private bool TryGetGrabRotation(out Quaternion rotation)
    {
        rotation = Quaternion.identity;

        if (grabbable == null)
        {
            return false;
        }

        List<Pose> grabPoints = grabbable.GrabPoints;
        if (grabPoints == null || grabPoints.Count == 0)
        {
            return false;
        }

        rotation = grabPoints[0].rotation;
        return true;
    }

    private bool TryGetGrabDirection(out Vector3 direction, out Vector3 axis)
    {
        direction = Vector3.zero;
        axis = Vector3.zero;

        if (grabbable == null || referenceSpace == null)
        {
            return false;
        }

        List<Pose> grabPoints = grabbable.GrabPoints;
        if (grabPoints == null || grabPoints.Count == 0)
        {
            return false;
        }

        axis = referenceSpace.InverseTransformDirection(transform.TransformDirection(localAxis));
        if (axis.sqrMagnitude < 0.000001f)
        {
            return false;
        }

        axis.Normalize();

        Vector3 wheelCenter = referenceSpace.InverseTransformPoint(transform.position);
        Vector3 combined = Vector3.zero;

        foreach (Pose grabPoint in grabPoints)
        {
            Vector3 point = referenceSpace.InverseTransformPoint(grabPoint.position);
            Vector3 offset = point - wheelCenter;
            offset -= axis * Vector3.Dot(offset, axis);

            if (offset.sqrMagnitude > 0.0001f)
            {
                combined += offset.normalized;
            }
        }

        if (combined.sqrMagnitude < 0.0001f)
        {
            return false;
        }

        direction = combined.normalized;
        return true;
    }

}
