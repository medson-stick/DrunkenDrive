using UnityEngine;
using UnityEngine.SceneManagement;

public static class DrivingSceneSpawnSetup
{
    private const string DrivingSceneName = "DrivingScene";
    private const string PartySceneName = "PartyScene";
    private const float PartySpawnOffset = 2f;
    private const float ReentrySuppressionSeconds = 2.5f;

    private static ulong preparedSceneHandle = ulong.MaxValue;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        preparedSceneHandle = ulong.MaxValue;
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
            preparedSceneHandle = ulong.MaxValue;
            return;
        }

        ulong sceneHandle = scene.handle.GetRawData();
        if (preparedSceneHandle == sceneHandle)
        {
            return;
        }

        preparedSceneHandle = sceneHandle;

        GameObject car = GameObject.FindWithTag("Car");
        if (car == null)
        {
            SceneTransitionContext.Clear();
            return;
        }

        DrivingSceneSpawnConfig config = Object.FindAnyObjectByType<DrivingSceneSpawnConfig>(
            FindObjectsInactive.Include);

        if (SceneTransitionContext.ComingFrom(PartySceneName))
        {
            Transform partySpawn = config != null ? config.PartySpawnPoint : null;
            Transform partyFacing = config != null ? config.PartyFacingTarget : null;

            if (partySpawn != null)
            {
                car.transform.SetPositionAndRotation(
                    partySpawn.position,
                    GetFacing(partySpawn.position, partyFacing, partySpawn.rotation));
            }
            else
            {
                Transform leaveTrigger = FindLeaveTrigger();
                Vector3 authoredPosition = car.transform.position;
                Quaternion authoredRotation = car.transform.rotation;

                if (leaveTrigger != null)
                {
                    Vector3 spawnPosition = leaveTrigger.position
                        + leaveTrigger.TransformDirection(Vector3.down) * PartySpawnOffset;
                    spawnPosition.y = authoredPosition.y;

                    car.transform.SetPositionAndRotation(
                        spawnPosition,
                        GetFacing(spawnPosition, partyFacing, authoredRotation));
                }
            }

            BeerDrunkEffect effect = BeerDrunkEffect.Instance;
            if (effect != null)
            {
                effect.SetBottleCount(DrunkProgress.BottlesConsumed);
            }

            DrivingController drivingController = car.GetComponent<DrivingController>();
            if (drivingController == null)
            {
                drivingController = Object.FindAnyObjectByType<DrivingController>(FindObjectsInactive.Include);
            }

            if (drivingController != null)
            {
                drivingController.EnableIntoxicatedSpeedRamp();
            }

            SceneTransitionTrigger.SuppressTriggers(ReentrySuppressionSeconds);
        }
        else
        {
            if (config != null && config.HomeSpawnPoint != null)
            {
                car.transform.SetPositionAndRotation(
                    config.HomeSpawnPoint.position,
                    GetFacing(
                        config.HomeSpawnPoint.position,
                        config.HomeFacingTarget,
                        config.HomeSpawnPoint.rotation));
            }

            DrunkProgress.Reset();
        }

        SceneTransitionContext.Clear();
    }

    private static Quaternion GetFacing(Vector3 spawnPosition, Transform facingTarget, Quaternion fallback)
    {
        if (facingTarget == null)
        {
            return fallback;
        }

        Vector3 forward = facingTarget.position - spawnPosition;
        forward.y = 0f;

        if (forward.sqrMagnitude < 0.0001f)
        {
            return fallback;
        }

        return Quaternion.LookRotation(forward.normalized, Vector3.up);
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
