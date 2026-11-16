using System.Collections.Generic;
using Oculus.Interaction;
using Oculus.Interaction.Grab;
using Oculus.Interaction.GrabAPI;
using Oculus.Interaction.HandGrab;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PartySceneBeerSetup
{
    private const string PartySceneName = "PartyScene";
    private const int BottleCount = 6;

    private static readonly float[] BottleAngles =
    {
        22f, 75f, 130f, 186f, 242f, 300f,
        48f, 104f, 158f, 214f, 270f, 330f
    };

    private static readonly float[] BottleRadii = { 1.0f, 1.5f, 2.0f };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Setup(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Setup(scene);
    }

    private static void Setup(Scene scene)
    {
        if (!scene.IsValid() || scene.name != PartySceneName)
        {
            return;
        }

        if (Object.FindAnyObjectByType<BeerBottle>(FindObjectsInactive.Include) != null)
        {
            return;
        }

        if (BeerDrunkEffect.Instance == null)
        {
            return;
        }

        SpawnBottles();
    }

    private static void SpawnBottles()
    {
        OVRCameraRig rig = Object.FindAnyObjectByType<OVRCameraRig>(FindObjectsInactive.Include);
        Vector3 center = rig != null ? rig.transform.position : Vector3.zero;

        float floorY = center.y - 0.45f;
        if (Physics.Raycast(
                new Vector3(center.x, center.y + 0.6f, center.z),
                Vector3.down,
                out RaycastHit floorHit,
                3f,
                ~0,
                QueryTriggerInteraction.Ignore))
        {
            floorY = floorHit.point.y;
        }

        Material glass = CreateMaterial(new Color(0.28f, 0.12f, 0.03f), 0.85f, 0.1f);
        Material label = CreateMaterial(new Color(0.93f, 0.9f, 0.78f), 0.35f, 0f);
        Material cap = CreateMaterial(new Color(0.08f, 0.08f, 0.08f), 0.6f, 0.7f);

        int placed = 0;

        foreach (float angle in BottleAngles)
        {
            if (placed >= BottleCount)
            {
                break;
            }

            foreach (float radius in BottleRadii)
            {
                if (!TryFindSpot(center, floorY, angle, radius, out Vector3 spot))
                {
                    continue;
                }

                CreateBottle(spot, glass, label, cap);
                placed++;
                break;
            }
        }

        while (placed < BottleCount)
        {
            float angle = placed * (360f / BottleCount);
            Vector3 spot = center + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 1.5f;
            spot.y = floorY;
            CreateBottle(spot, glass, label, cap);
            placed++;
        }
    }

    private static bool TryFindSpot(Vector3 center, float floorY, float angle, float radius, out Vector3 spot)
    {
        Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
        Vector3 target = center + direction * radius;
        Vector3 origin = new Vector3(target.x, center.y + 0.75f, target.z);

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore)
            && Vector3.Dot(hit.normal, Vector3.up) > 0.55f
            && hit.point.y >= floorY - 0.05f
            && hit.point.y <= floorY + 1.1f)
        {
            spot = hit.point + Vector3.up * 0.01f;
            return true;
        }

        spot = default;
        return false;
    }

    private static Material CreateMaterial(Color color, float smoothness, float metallic)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material material = new Material(shader);
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        return material;
    }

    private static void CreateBottle(Vector3 position, Material glass, Material label, Material cap)
    {
        GameObject root = new GameObject("Beer Bottle");
        root.transform.position = position + Vector3.up * 0.01f;
        root.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        CreateCylinder(root.transform, "Body", new Vector3(0f, 0.09f, 0f), new Vector3(0.06f, 0.09f, 0.06f), glass);
        CreateCylinder(root.transform, "Neck", new Vector3(0f, 0.225f, 0f), new Vector3(0.021f, 0.045f, 0.021f), glass);
        CreateCylinder(root.transform, "Cap", new Vector3(0f, 0.278f, 0f), new Vector3(0.025f, 0.006f, 0.025f), cap);
        CreateCylinder(root.transform, "Label", new Vector3(0f, 0.09f, 0f), new Vector3(0.0615f, 0.032f, 0.0615f), label);

        CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
        collider.radius = 0.045f;
        collider.height = 0.3f;
        collider.center = new Vector3(0f, 0.15f, 0f);

        Rigidbody body = root.AddComponent<Rigidbody>();
        body.mass = 0.4f;
        body.linearDamping = 0.05f;
        body.angularDamping = 0.6f;
        body.useGravity = true;
        body.isKinematic = false;

        Grabbable grabbable = root.AddComponent<Grabbable>();
        grabbable.InjectOptionalRigidbody(body);

        GrabInteractable grabInteractable = root.AddComponent<GrabInteractable>();
        grabInteractable.InjectAllGrabInteractable(body);
        grabInteractable.InjectOptionalPointableElement(grabbable);

        HandGrabInteractable handGrabInteractable = root.AddComponent<HandGrabInteractable>();
        handGrabInteractable.InjectAllHandGrabInteractable(
            GrabTypeFlags.All,
            body,
            GrabbingRule.DefaultPinchRule,
            GrabbingRule.DefaultPalmRule);
        handGrabInteractable.InjectOptionalPointableElement(grabbable);

        GameObject grabPoint = new GameObject("Grab Point");
        grabPoint.transform.SetParent(root.transform, false);
        grabPoint.transform.localPosition = new Vector3(0f, 0.12f, 0f);

        HandGrabPose handGrabPose = grabPoint.AddComponent<HandGrabPose>();
        handGrabPose.InjectAllHandGrabPose(root.transform);
        handGrabPose.InjectOptionalHandPose(null);
        handGrabInteractable.InjectOptionalHandGrabPoses(new List<HandGrabPose> { handGrabPose });

        BeerBottle bottle = root.AddComponent<BeerBottle>();
        bottle.Initialize(grabInteractable, handGrabInteractable);
    }

    private static void CreateCylinder(
        Transform parent,
        string name,
        Vector3 localPosition,
        Vector3 localScale,
        Material material)
    {
        GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder.name = name;
        cylinder.transform.SetParent(parent, false);
        cylinder.transform.localPosition = localPosition;
        cylinder.transform.localScale = localScale;
        cylinder.layer = 0;

        Collider collider = cylinder.GetComponent<Collider>();
        if (collider != null)
        {
            Object.DestroyImmediate(collider);
        }

        MeshRenderer renderer = cylinder.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
        }
    }
}
