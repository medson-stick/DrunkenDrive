using UnityEngine;

[CreateAssetMenu(menuName = "DrunkenDrive/Game Audio Config", fileName = "GameAudioConfig")]
public class GameAudioConfig : ScriptableObject
{
    [Header("UI")]
    [Tooltip("Played when the start button on the UI panel is clicked.")]
    public AudioClip startButtonClick;

    [Tooltip("Played when the player enters a scene transition trigger.")]
    public AudioClip sceneTransition;

    [Header("Player")]
    [Tooltip("Looped while the player is moving.")]
    public AudioClip playerMovement;

    [Tooltip("Played when an alcohol item is consumed.")]
    public AudioClip drinking;

    [Header("Apartment")]
    [Tooltip("Looped while the apartment scene is active.")]
    public AudioClip apartmentAmbient;

    [Header("Party")]
    [Tooltip("Looped while the party scene is active.")]
    public AudioClip partyMusic;

    [Tooltip("Looped while the party scene is active.")]
    public AudioClip partyChatter;

    [Header("Car")]
    [Tooltip("Looped while driving before intoxication.")]
    public AudioClip carDrive;

    [Tooltip("Looped while driving intoxicated.")]
    public AudioClip carDriveIntoxicated;

    [Tooltip("Played when the car crashes.")]
    public AudioClip crash;

    [Header("Levels")]
    [Range(0f, 1f)] public float masterVolume = 1f;
    [Range(0f, 1f)] public float uiVolume = 1f;
    [Range(0f, 1f)] public float playerVolume = 0.6f;
    [Range(0f, 1f)] public float ambientVolume = 0.6f;
    [Range(0f, 1f)] public float partyMusicVolume = 0.6f;
    [Range(0f, 1f)] public float partyChatterVolume = 0.5f;
    [Range(0f, 1f)] public float carVolume = 0.8f;
    [Range(0f, 1f)] public float crashVolume = 1f;
}
