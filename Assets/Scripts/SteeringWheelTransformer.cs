using System.Collections.Generic;
using Oculus.Interaction;
using UnityEngine;

public class SteeringWheelTransformer : MonoBehaviour, ITransformer
{
    public float Angle { get; private set; }
    public bool IsGrabbed { get; private set; }

    private IGrabbable grabbable;
    private Transform referenceSpace;
    private Vector3 localAxis;
    private Quaternion initialLocalRotation;
    private Vector3 lastGrabDirection;
    private Quaternion lastGrabRotation;
    private float grabStartAngle;
    private bool hasGrabDirection;
    private bool hasGrabRotation;

    public void Initialize(IGrabbable grabbable)
    {
        this.grabbable = grabbable;
        referenceSpace = transform.parent != null ? transform.parent : transform;
        localAxis = Vector3.up;
        Debug.Log($"[SteeringWheel] Initialized on '{name}', axis={localAxis}.", this);
    }

    public void BeginTransform()
    {
        IsGrabbed = true;
        initialLocalRotation = transform.localRotation;
        grabStartAngle = Angle;
        hasGrabDirection = TryGetGrabDirection(out lastGrabDirection, out Vector3 _);
        hasGrabRotation = TryGetGrabRotation(out lastGrabRotation);
        Debug.Log(
            $"[SteeringWheel] Grab started. Points={(grabbable != null ? grabbable.GrabPoints.Count : -1)}, " +
            $"Direction={hasGrabDirection}, Rotation={hasGrabRotation}.",
            this);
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

        Angle += deltaAngle;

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

        transform.localRotation = initialLocalRotation * Quaternion.AngleAxis(Angle - grabStartAngle, localAxis);

        if (Time.frameCount % 30 == 0)
        {
            Debug.Log(
                $"[SteeringWheel] Angle={Angle:F1}, PositionDelta={positionDelta:F2}, " +
                $"RotationDelta={rotationDelta:F2}, Points={(grabbable != null ? grabbable.GrabPoints.Count : -1)}.",
                this);
        }
    }

    public void EndTransform()
    {
        Debug.Log($"[SteeringWheel] Grab ended at Angle={Angle:F1}.", this);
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
