using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneTransitionContext
{
    public static string PreviousScene { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        PreviousScene = null;
    }

    public static void RecordCurrentScene()
    {
        PreviousScene = SceneManager.GetActiveScene().name;
    }

    public static bool ComingFrom(string sceneName)
    {
        return !string.IsNullOrEmpty(PreviousScene) && PreviousScene == sceneName;
    }

    public static void Clear()
    {
        PreviousScene = null;
    }
}
