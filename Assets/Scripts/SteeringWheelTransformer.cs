using System.Collections.Generic;
using Oculus.Interaction;
using UnityEngine;

public class SteeringWheelTransformer : MonoBehaviour, ITransformer
{
    public float Angle { get; private set; }

    private IGrabbable grabbable;
    private Transform referenceSpace;
    private Vector3 localAxis;
    private Quaternion initialLocalRotation;
    private Vector3 lastGrabDirection;
    private float grabStartAngle;
    private bool hasGrabDirection;

    public void Initialize(IGrabbable grabbable)
    {
        this.grabbable = grabbable;
        referenceSpace = transform.parent != null ? transform.parent : transform;
        localAxis = DetectRotationAxis();
    }

    public void BeginTransform()
    {
        initialLocalRotation = transform.localRotation;
        grabStartAngle = Angle;
        hasGrabDirection = TryGetGrabDirection(out lastGrabDirection, out Vector3 _);
    }

    public void UpdateTransform()
    {
        if (!TryGetGrabDirection(out Vector3 currentDirection, out Vector3 axis))
        {
            return;
        }

        if (!hasGrabDirection)
        {
            lastGrabDirection = currentDirection;
            hasGrabDirection = true;
            return;
        }

        float deltaAngle = Vector3.SignedAngle(lastGrabDirection, currentDirection, axis);
        Angle += deltaAngle;
        lastGrabDirection = currentDirection;

        transform.localRotation = initialLocalRotation * Quaternion.AngleAxis(Angle - grabStartAngle, localAxis);
    }

    public void EndTransform()
    {
        hasGrabDirection = false;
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

    private Vector3 DetectRotationAxis()
    {
        bool hasBounds = false;
        Bounds localBounds = new Bounds();

        foreach (MeshFilter meshFilter in GetComponentsInChildren<MeshFilter>(true))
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
                Vector3 localCorner = transform.InverseTransformPoint(worldCorner);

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
            return Vector3.forward;
        }

        Vector3 size = localBounds.size;
        if (size.x <= size.y && size.x <= size.z)
        {
            return Vector3.right;
        }

        return size.y <= size.z ? Vector3.up : Vector3.forward;
    }
}
