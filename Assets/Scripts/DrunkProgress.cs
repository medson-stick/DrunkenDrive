using UnityEngine;

public static class DrunkProgress
{
    public const int MaxBottles = 6;

    public static int BottlesConsumed { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        BottlesConsumed = 0;
    }

    public static void SetBottles(int count)
    {
        BottlesConsumed = Mathf.Clamp(count, 0, MaxBottles);
    }

    public static void AddBottle()
    {
        SetBottles(BottlesConsumed + 1);
    }

    public static void Reset()
    {
        BottlesConsumed = 0;
    }
}
