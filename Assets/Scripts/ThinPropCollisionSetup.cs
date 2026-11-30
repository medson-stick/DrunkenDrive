using UnityEngine;
using UnityEngine.SceneManagement;

public static class ThinPropCollisionSetup
{
    private const float MinWorldThickness = 0.01f;

    private static readonly string[] ThinPropNames = { "Plate", "Spoon" };
    private static readonly string[] PhysicsPropNames = { "Cup", "Plate", "Spoon" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        SetupActiveScene();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SetupActiveScene();
    }

    private static void SetupActiveScene()
    {
        Scene activeScene = SceneManager.GetActiveScene();

        foreach (GameObject prop in UnityEngine.Object.FindObjectsByType<GameObject>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (prop.scene != activeScene)
            {
                continue;
            }

            string propName = prop.name;

            if (Matches(propName, ThinPropNames))
            {
                EnsureSolidThickness(prop, MinWorldThickness);
            }

            if (Matches(propName, PhysicsPropNames))
            {
                Rigidbody body = prop.GetComponent<Rigidbody>();
                if (body != null)
                {
                    body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                }
            }
        }
    }

    private static bool Matches(string name, string[] candidates)
    {
        foreach (string candidate in candidates)
        {
            if (name == candidate || name.StartsWith(candidate + " "))
            {
                return true;
            }
        }

        return false;
    }

    private static void EnsureSolidThickness(GameObject prop, float minWorldThickness)
    {
        Bounds localBounds;
        if (!TryGetLocalBounds(prop, out localBounds))
        {
            return;
        }

        Vector3 lossyScale = prop.transform.lossyScale;
        Vector3 minLocal = new Vector3(
            minWorldThickness / Mathf.Max(Mathf.Abs(lossyScale.x), 0.0001f),
            minWorldThickness / Mathf.Max(Mathf.Abs(lossyScale.y), 0.0001f),
            minWorldThickness / Mathf.Max(Mathf.Abs(lossyScale.z), 0.0001f));

        BoxCollider box = null;
        foreach (BoxCollider candidate in prop.GetComponents<BoxCollider>())
        {
            if (!candidate.isTrigger)
            {
                box = candidate;
                break;
            }
        }

        if (box == null)
        {
            box = prop.AddComponent<BoxCollider>();
        }

        box.isTrigger = false;
        box.center = localBounds.center;
        box.size = new Vector3(
            Mathf.Max(localBounds.size.x, minLocal.x),
            Mathf.Max(localBounds.size.y, minLocal.y),
            Mathf.Max(localBounds.size.z, minLocal.z));
    }

    private static bool TryGetLocalBounds(GameObject prop, out Bounds localBounds)
    {
        MeshFilter rootFilter = prop.GetComponent<MeshFilter>();
        if (rootFilter != null && rootFilter.sharedMesh != null)
        {
            localBounds = rootFilter.sharedMesh.bounds;
            return true;
        }

        bool hasBounds = false;
        localBounds = new Bounds();

        foreach (MeshFilter meshFilter in prop.GetComponentsInChildren<MeshFilter>())
        {
            if (meshFilter.sharedMesh == null)
            {
                continue;
            }

            Bounds meshBounds = meshFilter.sharedMesh.bounds;
            Matrix4x4 toLocal = prop.transform.worldToLocalMatrix * meshFilter.transform.localToWorldMatrix;
            Vector3 center = toLocal.MultiplyPoint3x4(meshBounds.center);
            Vector3 size = toLocal.MultiplyVector(meshBounds.size);

            Bounds childBounds = new Bounds(center, new Vector3(
                Mathf.Abs(size.x),
                Mathf.Abs(size.y),
                Mathf.Abs(size.z)));

            if (!hasBounds)
            {
                localBounds = childBounds;
                hasBounds = true;
            }
            else
            {
                localBounds.Encapsulate(childBounds);
            }
        }

        return hasBounds;
    }
}
