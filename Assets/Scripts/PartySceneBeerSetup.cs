using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PartySceneBeerSetup
{
    private const string PartySceneName = "PartyScene";
    private const string AlcoholTag = "Alcohol";
    private const string LastCallPhoneName = "Last Call Phone Story";

    private static ulong preparedSceneHandle = ulong.MaxValue;
    private static GameObject partyLeaveTrigger;
    private static PhoneStory lastCallPhone;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        preparedSceneHandle = ulong.MaxValue;
        partyLeaveTrigger = null;
        lastCallPhone = null;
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
        FindLastCallPhone();

        effect.BottleCountChanged -= HandleBottleCountChanged;
        effect.BottleCountChanged += HandleBottleCountChanged;
        HandleBottleCountChanged(effect.BottleCount);

        BindAlcohol();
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

    private static void FindLastCallPhone()
    {
        lastCallPhone = null;

        foreach (PhoneStory story in Object.FindObjectsByType<PhoneStory>(FindObjectsInactive.Include))
        {
            if (story.gameObject.name == LastCallPhoneName)
            {
                lastCallPhone = story;
                return;
            }
        }
    }

    private static void HandleBottleCountChanged(int count)
    {
        bool allConsumed = count >= DrunkProgress.MaxBottles;

        if (partyLeaveTrigger != null)
        {
            partyLeaveTrigger.SetActive(allConsumed);
        }

        if (allConsumed && lastCallPhone != null)
        {
            lastCallPhone.BeginStory();
        }
    }

    private static void BindAlcohol()
    {
        foreach (GameObject tagged in GameObject.FindGameObjectsWithTag(AlcoholTag))
        {
            Grabbable grabbable = tagged.GetComponent<Grabbable>();

            if (grabbable == null)
            {
                grabbable = tagged.GetComponentInParent<Grabbable>();
            }

            if (grabbable == null)
            {
                grabbable = tagged.GetComponentInChildren<Grabbable>(true);
            }

            if (grabbable == null)
            {
                continue;
            }

            GameObject root = grabbable.gameObject;
            if (root.GetComponent<AlcoholConsumable>() != null)
            {
                continue;
            }

            GrabInteractable grabInteractable = root.GetComponentInChildren<GrabInteractable>(true);
            HandGrabInteractable handGrabInteractable = root.GetComponentInChildren<HandGrabInteractable>(true);

            AlcoholConsumable consumable = root.AddComponent<AlcoholConsumable>();
            consumable.Initialize(grabInteractable, handGrabInteractable);
        }
    }
}
