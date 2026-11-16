using UnityEngine;
using UnityEngine.SceneManagement;

public static class DrivingSceneSpawnSetup
{
    private const string DrivingSceneName = "DrivingScene";
    private const string PartySceneName = "PartyScene";
    private const float PartySpawnOffset = 2f;
    private const float ReentrySuppressionSeconds = 2.5f;

    private static int preparedSceneHandle = int.MinValue;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        preparedSceneHandle = int.MinValue;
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

        if (scene.name != DrivingSceneName)
        {
            preparedSceneHandle = int.MinValue;
            return;
        }

        if (preparedSceneHandle == scene.handle)
        {
            return;
        }

        preparedSceneHandle = scene.handle;

        GameObject car = GameObject.FindWithTag("Car");
        if (car == null)
        {
            SceneTransitionContext.Clear();
            return;
        }

        if (SceneTransitionContext.ComingFrom(PartySceneName))
        {
            Transform leaveTrigger = FindLeaveTrigger();
            Vector3 authoredPosition = car.transform.position;
            Quaternion authoredRotation = car.transform.rotation;

            if (leaveTrigger != null)
            {
                Vector3 spawnPosition = leaveTrigger.position
                    + leaveTrigger.TransformDirection(Vector3.down) * PartySpawnOffset;
                spawnPosition.y = authoredPosition.y;

                car.transform.SetPositionAndRotation(spawnPosition, authoredRotation);
            }

            BeerDrunkEffect effect = BeerDrunkEffect.Instance;
            if (effect != null)
            {
                effect.SetBottleCount(DrunkProgress.BottlesConsumed);
            }

            SceneTransitionTrigger.SuppressTriggers(ReentrySuppressionSeconds);
        }
        else
        {
            DrunkProgress.Reset();
        }

        SceneTransitionContext.Clear();
    }

    private static Transform FindLeaveTrigger()
    {
        foreach (SceneTransitionTrigger trigger in Object.FindObjectsByType<SceneTransitionTrigger>(
                     FindObjectsInactive.Include))
        {
            if (trigger.gameObject.name == "Leave Trigger")
            {
                return trigger.transform;
            }
        }

        return null;
    }
}
