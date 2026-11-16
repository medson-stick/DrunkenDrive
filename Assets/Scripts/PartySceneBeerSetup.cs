using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PartySceneBeerSetup
{
    private const string PartySceneName = "PartyScene";

    private static ulong preparedSceneHandle = ulong.MaxValue;
    private static GameObject partyLeaveTrigger;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        preparedSceneHandle = ulong.MaxValue;
        partyLeaveTrigger = null;
    }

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
        if (!scene.IsValid())
        {
            return;
        }

        if (scene.name != PartySceneName)
        {
            preparedSceneHandle = ulong.MaxValue;
            return;
        }

        ulong sceneHandle = scene.handle.GetRawData();
        if (preparedSceneHandle == sceneHandle)
        {
            return;
        }

        preparedSceneHandle = sceneHandle;

        DrunkProgress.Reset();

        BeerDrunkEffect effect = BeerDrunkEffect.Instance;
        if (effect == null)
        {
            return;
        }

        FindLeaveTrigger();

        effect.BottleCountChanged -= HandleBottleCountChanged;
        effect.BottleCountChanged += HandleBottleCountChanged;
        HandleBottleCountChanged(effect.BottleCount);

        BindBottles();
    }

    private static void FindLeaveTrigger()
    {
        partyLeaveTrigger = null;

        foreach (SceneTransitionTrigger trigger in Object.FindObjectsByType<SceneTransitionTrigger>(
                     FindObjectsInactive.Include))
        {
            if (trigger.gameObject.name == "Leave Trigger")
            {
                partyLeaveTrigger = trigger.gameObject;
                return;
            }
        }
    }

    private static void HandleBottleCountChanged(int count)
    {
        if (partyLeaveTrigger != null)
        {
            partyLeaveTrigger.SetActive(count >= DrunkProgress.MaxBottles);
        }
    }

    private static void BindBottles()
    {
        foreach (Grabbable grabbable in Object.FindObjectsByType<Grabbable>(FindObjectsInactive.Exclude))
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
