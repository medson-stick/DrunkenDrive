using Oculus.Interaction;
using UnityEngine;

public class SteeringWheelHandGrabMovement : MonoBehaviour, IMovementProvider, IMovement
{
    private Pose pose;

    public Pose Pose => pose;
    public bool Stopped => true;

    public IMovement CreateMovement()
    {
        return this;
    }

    public void MoveTo(Pose target)
    {
        pose = target;
    }

    public void UpdateTarget(Pose target)
    {
        pose = target;
    }

    public void StopAndSetPose(Pose newPose)
    {
        pose = newPose;
    }

    public void Tick()
    {
    }
}
