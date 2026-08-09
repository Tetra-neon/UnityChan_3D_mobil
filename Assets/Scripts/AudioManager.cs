using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Música")]
    public AudioClip menuTheme;
    public AudioClip explorationTheme;
    public AudioClip battleTheme;
    public AudioClip gameOverTheme;
    public AudioClip victoryTheme;

    private AudioClip currentMusic;
    private bool _returnToExploration = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        // Cuando la música de victoria termina (no hace loop), volver a exploración
        if (_returnToExploration && !musicSource.isPlaying)
        {
            _returnToExploration = false;
            currentMusic = null;
            PlayExplorationMusic();
        }
    }

    public void PlayMusic(AudioClip clip, bool loop = true)
    {
        if (clip == null) return;
        if (currentMusic == clip) return;

        currentMusic = clip;
        musicSource.clip = clip;
        musicSource.loop = loop;
        musicSource.Play();
    }

    public void PlayMenuMusic()
    {
        PlayMusic(menuTheme, true);
    }

    public void PlayExplorationMusic()
    {
        PlayMusic(explorationTheme, true);
    }

    public void PlayBattleMusic()
    {
        PlayMusic(battleTheme, true);
    }

    public void PlayGameOverMusic()
    {
        _returnToExploration = false;
        PlayMusic(gameOverTheme, false);
    }

    public void PlayVictoryMusic()
    {
        PlayMusic(victoryTheme, false);
        _returnToExploration = true;
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip == null) return;
        sfxSource.PlayOneShot(clip);
    }
}