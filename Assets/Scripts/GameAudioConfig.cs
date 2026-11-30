using UnityEngine;

[CreateAssetMenu(menuName = "DrunkenDrive/Game Audio Config", fileName = "GameAudioConfig")]
public class GameAudioConfig : ScriptableObject
{
    [Header("UI")]
    [Tooltip("Played when the start button on the UI panel is clicked.")]
    public AudioClip startButtonClick;
    [Range(0f, 1f)] public float startButtonClickVolume = 1f;

    [Tooltip("Played when the player enters a scene transition trigger.")]
    public AudioClip sceneTransition;
    [Range(0f, 1f)] public float sceneTransitionVolume = 1f;

    [Tooltip("Played when the story notification phone appears.")]
    public AudioClip phoneBuzz;
    [Range(0f, 1f)] public float phoneBuzzVolume = 1f;

    [Header("Player")]
    [Tooltip("Looped while the player is moving.")]
    public AudioClip playerMovement;
    [Range(0f, 1f)] public float playerMovementVolume = 0.6f;

    [Tooltip("Played when an alcohol item is consumed.")]
    public AudioClip drinking;
    [Range(0f, 1f)] public float drinkingVolume = 1f;

    [Header("Apartment")]
    [Tooltip("Looped while the apartment scene is active.")]
    public AudioClip apartmentAmbient;
    [Range(0f, 1f)] public float apartmentAmbientVolume = 0.6f;

    [Header("Party")]
    [Tooltip("Looped while the party scene is active.")]
    public AudioClip partyMusic;
    [Range(0f, 1f)] public float partyMusicVolume = 0.6f;

    [Tooltip("Looped while the party scene is active.")]
    public AudioClip partyChatter;
    [Range(0f, 1f)] public float partyChatterVolume = 0.5f;

    [Header("Car")]
    [Tooltip("Looped while driving before intoxication.")]
    public AudioClip carDrive;
    [Range(0f, 1f)] public float carDriveVolume = 0.8f;

    [Tooltip("Looped while driving intoxicated.")]
    public AudioClip carDriveIntoxicated;
    [Range(0f, 1f)] public float carDriveIntoxicatedVolume = 0.8f;

    [Tooltip("Played when the car crashes.")]
    public AudioClip crash;
    [Range(0f, 1f)] public float crashVolume = 1f;

    [Header("Master")]
    [Range(0f, 1f)] public float masterVolume = 1f;

    [Header("Intoxicated Audio")]
    [Tooltip("Low-pass cutoff when sober. Leave near 22000.")]
    [Range(150f, 22000f)] public float clearAudioCutoff = 22000f;

    [Tooltip("Low-pass cutoff at full intoxication. Lower = more muffled.")]
    [Range(150f, 22000f)] public float drunkAudioCutoff = 900f;

    [Tooltip("How much the cutoff wobbles while intoxicated.")]
    [Range(0f, 5000f)] public float audioWobbleCutoff = 500f;

    [Tooltip("Speed of the cutoff wobble.")]
    [Range(0f, 5f)] public float audioWobbleSpeed = 0.8f;
}
