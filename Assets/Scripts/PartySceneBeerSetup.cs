using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PartySceneBeerSetup
{
    private const string PartySceneName = "PartyScene";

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

        if (BeerDrunkEffect.Instance == null)
        {
            return;
        }

        BindBottles();
    }

    private static void BindBottles()
    {
        foreach (Grabbable grabbable in Object.FindObjectsByType<Grabbable>(FindObjectsSortMode.None))
        {
            GameObject root = grabbable.gameObject;
            if (!root.name.Contains("Bottle", System.StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (root.GetComponent<BeerBottle>() != null)
            {
                continue;
            }

            GrabInteractable grabInteractable = root.GetComponentInChildren<GrabInteractable>(true);
            HandGrabInteractable handGrabInteractable = root.GetComponentInChildren<HandGrabInteractable>(true);

            BeerBottle bottle = root.AddComponent<BeerBottle>();
            bottle.Initialize(grabInteractable, handGrabInteractable);
        }
    }
}
