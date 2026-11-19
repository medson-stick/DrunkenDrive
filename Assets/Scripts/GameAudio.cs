using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameAudio : MonoBehaviour
{
    private const string ConfigResourcePath = "GameAudioConfig";
    private const string PrefabResourcePath = "GameAudio";
    private const string HomeSceneName = "homescene";
    private const string PartySceneName = "PartyScene";
    private const string DrivingSceneName = "DrivingScene";
    private const float MovementSpeedThreshold = 0.35f;
    private const float MovementHoldTime = 0.2f;

    private static GameAudio instance;

    [SerializeField] private GameAudioConfig config;

    private AudioSource sfxSource;
    private AudioSource movementSource;
    private AudioSource ambientSource;
    private AudioSource musicSource;
    private AudioSource chatterSource;
    private AudioSource carSource;
    private AudioSource crashSource;
    private readonly List<AudioLowPassFilter> muffleFilters = new List<AudioLowPassFilter>();
    private Transform playerRoot;
    private Vector3 lastPlayerPosition;
    private float movementHold;
    private float nextPlayerSearchTime;
    private bool hasPlayerPosition;
    private string activeSceneName;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        GetOrCreate();
    }

    private static GameAudio GetOrCreate()
    {
        if (instance != null)
        {
            return instance;
        }

        GameObject prefab = Resources.Load<GameObject>(PrefabResourcePath);
        if (prefab != null)
        {
            GameObject host = Instantiate(prefab);
            instance = host.GetComponent<GameAudio>();

            if (instance != null)
            {
                DontDestroyOnLoad(host);
                return instance;
            }

            Destroy(host);
        }

        GameObject fallback = new GameObject("Game Audio");
        instance = fallback.AddComponent<GameAudio>();
        DontDestroyOnLoad(fallback);
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        if (config == null)
        {
            config = Resources.Load<GameAudioConfig>(ConfigResourcePath);
        }

        if (config == null)
        {
            Debug.LogWarning(
                "[GameAudio] GameAudioConfig was not found in a Resources folder; audio will be silent.",
                this);
        }

        sfxSource = CreateSource("SFX");
        movementSource = CreateSource("Movement", true);
        ambientSource = CreateSource("Ambient", true);
        musicSource = CreateSource("Party Music", true);
        chatterSource = CreateSource("Party Chatter", true);
        carSource = CreateSource("Car", true);
        crashSource = CreateSource("Impact", false, false);
    }

    private void Start()
    {
        HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void Update()
    {
        UpdateMovementAudio();
    }

    private static AudioSource CreateSource(string sourceName, bool loop = false, bool muffle = true)
    {
        GameObject child = new GameObject(sourceName);
        child.transform.SetParent(instance.transform, false);

        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;

        if (muffle)
        {
            AudioLowPassFilter filter = child.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = 22000f;
            filter.lowpassResonanceQ = 1f;
            instance.muffleFilters.Add(filter);
        }

        return source;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        activeSceneName = scene.name;
        movementHold = 0f;
        hasPlayerPosition = false;
        nextPlayerSearchTime = 0f;

        StopLoop(movementSource);
        StopLoop(ambientSource);
        StopLoop(musicSource);
        StopLoop(chatterSource);

        if (scene.name != DrivingSceneName)
        {
            StopLoop(carSource);
        }

        CachePlayerRoot();

        if (config == null)
        {
            return;
        }

        if (scene.name == HomeSceneName)
        {
            PlayLoop(ambientSource, config.apartmentAmbient, config.apartmentAmbientVolume);
        }
        else if (scene.name == PartySceneName)
        {
            PlayLoop(musicSource, config.partyMusic, config.partyMusicVolume);
            PlayLoop(chatterSource, config.partyChatter, config.partyChatterVolume);
        }
    }

    private void CachePlayerRoot()
    {
        OVRCameraRig rig = FindAnyObjectByType<OVRCameraRig>(FindObjectsInactive.Include);
        playerRoot = rig != null ? rig.transform : null;

        if (playerRoot != null)
        {
            lastPlayerPosition = playerRoot.position;
            hasPlayerPosition = true;
        }
    }

    private void UpdateMovementAudio()
    {
        if (activeSceneName == DrivingSceneName)
        {
            StopLoop(movementSource);
            return;
        }

        if (playerRoot == null)
        {
            if (Time.unscaledTime < nextPlayerSearchTime)
            {
                return;
            }

            nextPlayerSearchTime = Time.unscaledTime + 0.5f;
            CachePlayerRoot();

            if (playerRoot == null)
            {
                return;
            }
        }

        if (!hasPlayerPosition)
        {
            lastPlayerPosition = playerRoot.position;
            hasPlayerPosition = true;
            return;
        }

        Vector3 position = playerRoot.position;
        Vector3 delta = position - lastPlayerPosition;
        lastPlayerPosition = position;

        float speed = new Vector2(delta.x, delta.z).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);

        if (speed > MovementSpeedThreshold)
        {
            movementHold = MovementHoldTime;
        }
        else
        {
            movementHold -= Time.deltaTime;
        }

        if (movementHold > 0f && config != null)
        {
            PlayLoop(movementSource, config.playerMovement, config.playerMovementVolume);
        }
        else
        {
            StopLoop(movementSource);
        }
    }

    public static void PlayStartButton()
    {
        GameAudio audio = GetOrCreate();
        if (audio.config != null)
        {
            audio.PlayOneShot(audio.config.startButtonClick, audio.config.startButtonClickVolume);
        }
    }

    public static void PlaySceneTransition()
    {
        GameAudio audio = GetOrCreate();
        if (audio.config != null)
        {
            audio.PlayOneShot(audio.config.sceneTransition, audio.config.sceneTransitionVolume);
        }
    }

    public static void PlayDrinking()
    {
        GameAudio audio = GetOrCreate();
        if (audio.config != null)
        {
            audio.PlayOneShot(audio.config.drinking, audio.config.drinkingVolume);
        }
    }

    public static void PlayPhoneBuzz()
    {
        GameAudio audio = GetOrCreate();
        if (audio.config != null)
        {
            audio.PlayOneShot(audio.config.phoneBuzz, audio.config.phoneBuzzVolume);
        }
    }

    public static void PlayCrash()
    {
        GameAudio audio = GetOrCreate();
        if (audio.config != null)
        {
            audio.PlayOneShot(audio.crashSource, audio.config.crash, audio.config.crashVolume);
        }
    }

    public static void SetIntoxicationMuffle(float cutoffFrequency, float resonanceQ)
    {
        if (instance == null)
        {
            return;
        }

        instance.ApplyMuffle(cutoffFrequency, resonanceQ);
    }

    public static void SetCarAudio(bool intoxicated)
    {
        GameAudio audio = GetOrCreate();
        if (audio.config == null)
        {
            return;
        }

        AudioClip clip = intoxicated ? audio.config.carDriveIntoxicated : audio.config.carDrive;
        float volume = intoxicated ? audio.config.carDriveIntoxicatedVolume : audio.config.carDriveVolume;
        audio.PlayLoop(audio.carSource, clip, volume);
    }

    public static void StopCarAudio()
    {
        if (instance == null)
        {
            return;
        }

        StopLoop(instance.carSource);
    }

    private void PlayOneShot(AudioClip clip, float volume)
    {
        PlayOneShot(sfxSource, clip, volume);
    }

    private void PlayOneShot(AudioSource source, AudioClip clip, float volume)
    {
        if (clip == null || source == null)
        {
            return;
        }

        float finalVolume = volume * (config != null ? config.masterVolume : 1f);
        source.PlayOneShot(clip, Mathf.Clamp01(finalVolume));
    }

    private void ApplyMuffle(float cutoffFrequency, float resonanceQ)
    {
        float cutoff = Mathf.Clamp(cutoffFrequency, 150f, 22000f);
        float resonance = Mathf.Max(1f, resonanceQ);

        foreach (AudioLowPassFilter filter in muffleFilters)
        {
            if (filter == null)
            {
                continue;
            }

            filter.cutoffFrequency = cutoff;
            filter.lowpassResonanceQ = resonance;
        }
    }

    private void PlayLoop(AudioSource source, AudioClip clip, float volume)
    {
        if (source == null)
        {
            return;
        }

        if (clip == null)
        {
            StopLoop(source);
            return;
        }

        if (source.clip == clip && source.isPlaying)
        {
            return;
        }

        source.Stop();
        source.clip = clip;
        source.loop = true;
        source.volume = Mathf.Clamp01(volume * (config != null ? config.masterVolume : 1f));
        source.Play();
    }

    private static void StopLoop(AudioSource source)
    {
        if (source == null)
        {
            return;
        }

        source.Stop();
        source.clip = null;
    }
}
