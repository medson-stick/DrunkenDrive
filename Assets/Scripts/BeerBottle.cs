using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using UnityEngine;

public class BeerBottle : MonoBehaviour
{
    private bool collected;

    public void Initialize(GrabInteractable grabInteractable, HandGrabInteractable handGrabInteractable)
    {
        if (grabInteractable != null)
        {
            grabInteractable.WhenStateChanged += HandleStateChanged;
        }

        if (handGrabInteractable != null)
        {
            handGrabInteractable.WhenStateChanged += HandleStateChanged;
        }
    }

    private void HandleStateChanged(InteractableStateChangeArgs args)
    {
        if (collected || args.NewState != InteractableState.Select)
        {
            return;
        }

        collected = true;
        BeerDrunkEffect.BottleCollected();
    }
}
