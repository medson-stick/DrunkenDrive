using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using UnityEngine;

public class AlcoholConsumable : MonoBehaviour
{
    [SerializeField] private float consumeDistance = 0.35f;

    private GrabInteractable grabInteractable;
    private HandGrabInteractable handGrabInteractable;
    private OVRCameraRig cameraRig;
    private Transform centerEye;
    private Renderer[] renderers;
    private bool consumed;

    public void Initialize(GrabInteractable grab, HandGrabInteractable hand)
    {
        grabInteractable = grab;
        handGrabInteractable = hand;
    }

    private void Update()
    {
        if (consumed || !IsHeld())
        {
            return;
        }

        if (!EnsureCamera())
        {
            return;
        }

        Vector3 bottleCenter = GetBottleCenter();
        if (Vector3.Distance(centerEye.position, bottleCenter) <= consumeDistance)
        {
            consumed = true;
            BeerDrunkEffect.BottleCollected();
            GameAudio.PlayDrinking();
            Disappear();
        }
    }

    private void Disappear()
    {
        foreach (Renderer bottleRenderer in GetComponentsInChildren<Renderer>(true))
        {
            bottleRenderer.enabled = false;
        }

        foreach (Collider bottleCollider in GetComponentsInChildren<Collider>(true))
        {
            bottleCollider.enabled = false;
        }

        if (grabInteractable != null)
        {
            grabInteractable.enabled = false;
        }

        if (handGrabInteractable != null)
        {
            handGrabInteractable.enabled = false;
        }

        Destroy(gameObject, 0.15f);
    }

    private bool IsHeld()
    {
        return (grabInteractable != null && grabInteractable.State == InteractableState.Select)
            || (handGrabInteractable != null && handGrabInteractable.State == InteractableState.Select);
    }

    private bool EnsureCamera()
    {
        if (centerEye != null)
        {
            return true;
        }

        cameraRig = FindAnyObjectByType<OVRCameraRig>(FindObjectsInactive.Include);
        if (cameraRig == null)
        {
            return false;
        }

        centerEye = cameraRig.centerEyeAnchor;
        return centerEye != null;
    }

    private Vector3 GetBottleCenter()
    {
        if (renderers == null || renderers.Length == 0)
        {
            renderers = GetComponentsInChildren<Renderer>();
        }

        if (renderers.Length == 0)
        {
            return transform.position;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return bounds.center;
    }
}
