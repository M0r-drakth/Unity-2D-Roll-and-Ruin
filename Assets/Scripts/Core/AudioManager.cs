using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private const string MasterVolKey = "MasterVolume";
    private const string SfxVolKey = "SFXVolume";
    private const string MusicVolKey = "MusicVolume";

    [Header("Sources")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource uiSource;
    [SerializeField] private AudioSource musicSource;

    [Header("Music")]
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private AudioClip battleMusic;
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private bool playMusicOnStart = true;

    [Header("UI SFX")]
    [SerializeField] private AudioClip buttonClick;
    [SerializeField] private AudioClip cardHover;
    [SerializeField] private AudioClip diceSelect;
    [SerializeField] private AudioClip turnStartPlayer;
    [SerializeField] private AudioClip turnStartEnemy;
    [SerializeField] private AudioClip victoryClip;
    [SerializeField] private AudioClip defeatClip;

    [Header("Auto Hook")]
    [Tooltip("Automatically plays Button Click SFX on every UI Button in the scene (including inactive panels).")]
    [SerializeField] private bool autoHookAllButtons = true;

    [Header("Variation")]
    [SerializeField][Range(0f, 0.25f)] private float pitchJitter = 0.06f;
    [SerializeField] private float sameClipCooldown = 0.05f;

    public float MasterVolume { get; private set; } = 1f;
    public float SfxVolume { get; private set; } = 1f;
    public float MusicVolume { get; private set; } = 1f;

    private readonly Dictionary<AudioClip, float> lastPlayedTime = new Dictionary<AudioClip, float>();
    private Coroutine musicFadeRoutine;
    private float baseMusicVolume = 1f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (musicSource != null)
        {
            baseMusicVolume = musicSource.volume;
        }

        MasterVolume = PlayerPrefs.GetFloat(MasterVolKey, 1f);
        SfxVolume = PlayerPrefs.GetFloat(SfxVolKey, 1f);
        MusicVolume = PlayerPrefs.GetFloat(MusicVolKey, 1f);

        ApplyVolumes();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        if (playMusicOnStart)
        {
            PlayMusicForScene(SceneManager.GetActiveScene().name);
        }

        if (autoHookAllButtons)
        {
            HookAllButtonsInScene();
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (playMusicOnStart)
        {
            PlayMusicForScene(scene.name);
        }

        if (autoHookAllButtons)
        {
            HookAllButtonsInScene();
        }
    }

    public void HookAllButtonsInScene()
    {
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var btn in buttons)
        {
            if (btn == null) continue;
            // Skip dice and action cards so they don't play the UI button click SFX
            if (btn.GetComponent<DiceInstance>() != null || btn.GetComponent<BaseActionCard>() != null)
                continue;

            btn.onClick.RemoveListener(PlayButtonClick);
            btn.onClick.AddListener(PlayButtonClick);
        }
    }

    public void SetMasterVolume(float value)
    {
        MasterVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MasterVolKey, MasterVolume);
        PlayerPrefs.Save();
        ApplyVolumes();
    }

    public void SetSfxVolume(float value)
    {
        SfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxVolKey, SfxVolume);
        PlayerPrefs.Save();
        ApplyVolumes();
    }

    public void SetMusicVolume(float value)
    {
        MusicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicVolKey, MusicVolume);
        PlayerPrefs.Save();
        ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        AudioListener.volume = MasterVolume;

        if (sfxSource != null) sfxSource.volume = SfxVolume;
        if (uiSource != null) uiSource.volume = SfxVolume;
        if (musicSource != null && musicFadeRoutine == null)
        {
            musicSource.volume = baseMusicVolume * MusicVolume;
        }
    }

    public void PlayMusicForScene(string sceneName)
    {
        if (sceneName == mainMenuSceneName)
            PlayMusic(menuMusic);
        else
            PlayMusic(battleMusic);
    }

    public void PlayMusic(AudioClip clip, bool loop = true)
    {
        if (musicSource == null || clip == null) return;

        if (musicFadeRoutine != null)
        {
            StopCoroutine(musicFadeRoutine);
            musicFadeRoutine = null;
        }

        musicSource.volume = baseMusicVolume * MusicVolume;

        if (musicSource.clip == clip && musicSource.isPlaying) return;

        musicSource.clip = clip;
        musicSource.loop = loop;
        musicSource.Play();
    }

    public void StopMusic()
    {
        if (musicSource == null) return;

        if (musicFadeRoutine != null)
        {
            StopCoroutine(musicFadeRoutine);
            musicFadeRoutine = null;
        }

        musicSource.Stop();
        musicSource.volume = baseMusicVolume * MusicVolume;
    }

    public void FadeOutMusic(float duration = 0.4f)
    {
        if (musicSource == null || !musicSource.isPlaying) return;

        if (musicFadeRoutine != null)
        {
            StopCoroutine(musicFadeRoutine);
        }
        musicFadeRoutine = StartCoroutine(FadeOutRoutine(duration));
    }

    private IEnumerator FadeOutRoutine(float duration)
    {
        float startVolume = musicSource.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / duration);
            yield return null;
        }

        musicSource.Stop();
        musicSource.volume = baseMusicVolume * MusicVolume;
        musicFadeRoutine = null;
    }

    public void PlaySFX(AudioClip clip, float volumeScale = 1f) => Play(sfxSource, clip, volumeScale, true);
    public void PlayUI(AudioClip clip, float volumeScale = 1f) => Play(uiSource, clip, volumeScale, false);

    private void Play(AudioSource source, AudioClip clip, float volumeScale, bool useJitter)
    {
        if (source == null || clip == null) return;

        if (lastPlayedTime.TryGetValue(clip, out float lastTime) && Time.unscaledTime - lastTime < sameClipCooldown)
            return;

        lastPlayedTime[clip] = Time.unscaledTime;
        source.pitch = useJitter ? Random.Range(1f - pitchJitter, 1f + pitchJitter) : 1f;
        source.PlayOneShot(clip, volumeScale);
    }

    // Shortcuts for UI and battle flow
    public void PlayButtonClick() => PlayUI(buttonClick);
    public void PlayCardHover() => PlayUI(cardHover, 0.5f);
    public void PlayDiceSelect() => PlayUI(diceSelect);
    public void PlayTurnStart(bool isPlayer) => PlayUI(isPlayer ? turnStartPlayer : turnStartEnemy);
    public void PlayVictory() => PlayUI(victoryClip);
    public void PlayDefeat() => PlayUI(defeatClip);
}