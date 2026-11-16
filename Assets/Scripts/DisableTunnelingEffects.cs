using Oculus.Interaction;
using Oculus.Interaction.Locomotion;
using UnityEngine;

public class DisableTunnelingEffects : MonoBehaviour
{
    private void Awake()
    {
        foreach (LocomotionTunneling tunneling in UnityEngine.Object.FindObjectsByType<LocomotionTunneling>(
                     FindObjectsInactive.Include))
        {
            tunneling.enabled = false;
        }

        foreach (WallPenetrationTunneling tunneling in UnityEngine.Object.FindObjectsByType<WallPenetrationTunneling>(
                     FindObjectsInactive.Include))
        {
            tunneling.enabled = false;
        }

        foreach (TunnelingEffect effect in UnityEngine.Object.FindObjectsByType<TunnelingEffect>(
                     FindObjectsInactive.Include))
        {
            effect.enabled = false;

            foreach (MeshRenderer effectRenderer in effect.GetComponentsInChildren<MeshRenderer>(true))
            {
                effectRenderer.enabled = false;
            }
        }
    }
}
