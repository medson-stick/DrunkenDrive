using UnityEngine;
using UnityEngine.SceneManagement;

public static class FurnitureCollisionSetup
{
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
        foreach (GameObject furniture in GameObject.FindGameObjectsWithTag("Furniture"))
        {
            if (HasSolidCollider(furniture))
            {
                continue;
            }

            bool hasBounds = false;
            Bounds bounds = new Bounds();

            foreach (Renderer renderer in furniture.GetComponentsInChildren<Renderer>())
            {
                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            if (!hasBounds)
            {
                continue;
            }

            BoxCollider box = furniture.AddComponent<BoxCollider>();
            box.center = furniture.transform.InverseTransformPoint(bounds.center);

            Vector3 localSize = furniture.transform.InverseTransformVector(bounds.size);
            box.size = new Vector3(
                Mathf.Abs(localSize.x),
                Mathf.Abs(localSize.y),
                Mathf.Abs(localSize.z));
        }
    }

    private static bool HasSolidCollider(GameObject furniture)
    {
        foreach (Collider collider in furniture.GetComponentsInChildren<Collider>())
        {
            if (!collider.isTrigger)
            {
                return true;
            }
        }

        return false;
    }
}
