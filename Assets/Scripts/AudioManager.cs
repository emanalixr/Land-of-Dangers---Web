using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Plays music and sound effects. Sounds are loaded from Assets/Resources/Audio.
// Use it from any script:  AudioManager.Play("chest");
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public static float musicVolume = 0.6f;
    public static float sfxVolume = 1f;

    private AudioSource music;
    private AudioSource sfx;
    private AudioSource loop;
    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    // Time rooms: when time stops, the music and the place's sounds drop suddenly
    // to a low, muffled level (they never go fully silent, so the player always hears the game).
    public const float FrozenLevel = 0.3f;
    private bool musicFlowing = true;
    private float flow = 1f;
    private float loopVolume = 0.5f;
    private bool loopWanted;

    void Awake()
    {
        Instance = this;

        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = false;
        music.volume = musicVolume;

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;

        loop = gameObject.AddComponent<AudioSource>();
        loop.loop = true;
        loop.playOnAwake = false;

        foreach (AudioClip clip in Resources.LoadAll<AudioClip>("Audio"))
            clips[clip.name] = clip;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Update()
    {
        flow = Mathf.MoveTowards(flow, musicFlowing ? 1f : FrozenLevel, Time.unscaledDeltaTime * (musicFlowing ? 5f : 10f));
        music.volume = musicVolume * flow;
        loop.volume = loopVolume * sfxVolume * flow;
        if (music.clip != null && !music.isPlaying) music.UnPause();
        if (loop.clip != null && loopWanted && !loop.isPlaying) loop.UnPause();
    }

    public static void SetMusicFlow(bool flowing)
    {
        if (Instance != null) Instance.musicFlowing = flowing;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        musicFlowing = true;
        flow = 1f;
        StopLoop();
        PlayMusic(MusicFor(scene.name));
        AddClickSoundToButtons();
    }

    static string MusicFor(string sceneName)
    {
        switch (sceneName)
        {
            case "Stage1": return "music_room";
            case "Stage2": return "music_tension";
            case "Stage3": return "music_chase";
            case "Stage4": return "music_sea";
            case "Stage5": return "music_sad";
            case "FinalResult": return GameData.IsHappyEnding() ? "music_sea" : "music_sad";
            default: return "music_menu";
        }
    }

    // Every button in every scene makes a small click sound.
    void AddClickSoundToButtons()
    {
        foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            button.onClick.AddListener(() => Play("click", 0.5f));
    }

    public static void Play(string name, float volume = 1f)
    {
        if (Instance == null) return;
        if (Instance.clips.TryGetValue(name, out AudioClip clip))
            Instance.sfx.PlayOneShot(clip, volume * sfxVolume);
    }

    public static void PlayMusic(string name)
    {
        if (Instance == null) return;
        if (!Instance.clips.TryGetValue(name, out AudioClip clip)) return;
        if (Instance.music.clip == clip && Instance.music.isPlaying) return;

        Instance.music.clip = clip;
        Instance.music.volume = musicVolume;
        Instance.music.Play();
    }

    // A sound that repeats, like the fire crackling.
    public static void PlayLoop(string name, float volume = 0.5f)
    {
        if (Instance == null) return;
        if (!Instance.clips.TryGetValue(name, out AudioClip clip)) return;

        Instance.loopWanted = true;
        Instance.loopVolume = volume;
        if (Instance.loop.clip == clip && Instance.loop.isPlaying) return;
        Instance.loop.clip = clip;
        Instance.loop.volume = volume * sfxVolume * Instance.flow;
        Instance.loop.Play();
    }

    public static void SetLoopVolume(float volume)
    {
        if (Instance != null)
            Instance.loopVolume = volume;
    }

    public static void StopLoop()
    {
        if (Instance == null) return;
        Instance.loopWanted = false;
        Instance.loop.Stop();
    }
}
