using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class AudioManager : Singleton<AudioManager>
{
    [SerializeField] public Sound[] musicSound, sfxSound;
    [SerializeField] public AudioSource musicSource, sfxSource, sfxMusic;

    [SerializeField] public Slider settingsMusic = null;
    [SerializeField] public Slider settingsSFX = null;

    public float MusicVolume;
    public float SFXVolume;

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
        if (Instance != this)
        {
            return;
        }

        DontDestroyOnLoad(gameObject);
        MusicVolume = musicSource != null ? musicSource.volume : 1f;
        SFXVolume = sfxSource != null ? sfxSource.volume : 1f;
        BindVolumeSliders();
        ApplySliderVolumes();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        BindVolumeSliders();
        ApplySliderVolumes();
    }

    public void PlaySfxMusic(string name, float volume)
    {
        Sound sound = FindSound(musicSound, name);
        if (sound == null || sfxMusic == null)
        {
            Debug.LogWarning($"Sound not found: {name}");
            return;
        }

        sfxMusic.clip = sound.clip;
        sfxMusic.volume = volume;
        sfxMusic.Play();
    }

    public void StopSfxMusic(string name, float volume)
    {
        Sound sound = FindSound(musicSound, name);
        if (sound == null || sfxMusic == null)
        {
            Debug.LogWarning($"Sound not found: {name}");
            return;
        }

        sfxMusic.clip = sound.clip;
        sfxMusic.volume = volume;
        sfxMusic.Stop();
    }

    public void PlayMusic(string name, float volume)
    {
        Sound sound = FindSound(musicSound, name);
        if (sound == null || musicSource == null)
        {
            Debug.LogWarning($"Sound not found: {name}");
            return;
        }

        musicSource.volume = volume;
        musicSource.loop = true;

        if (musicSource.clip == sound.clip && musicSource.isPlaying)
        {
            return;
        }

        musicSource.clip = sound.clip;
        musicSource.Play();
    }

    public void StopMusic(string name, float volume)
    {
        Sound sound = FindSound(musicSound, name);
        if (sound == null || musicSource == null)
        {
            Debug.LogWarning($"Sound not found: {name}");
            return;
        }

        if (musicSource.clip == sound.clip)
        {
            musicSource.volume = volume;
            musicSource.Stop();
        }
    }

    public void PlayeSFX(string name, float volume)
    {
        PlaySFX(name, volume);
    }

    public void PlaySFX(string name, float volume)
    {
        Sound sound = FindSound(sfxSound, name);
        if (sound == null || sfxSource == null)
        {
            Debug.LogWarning($"Sound not found: {name}");
            return;
        }

        sfxSource.PlayOneShot(sound.clip, volume);
    }

    private void Update()
    {
        ApplySliderVolumes();
    }

    private void BindVolumeSliders()
    {
        settingsMusic = null;
        settingsSFX = null;

        Slider[] sliders = FindObjectsOfType<Slider>(true);
        foreach (Slider slider in sliders)
        {
            if (slider.name == "Music")
            {
                settingsMusic = slider;
            }
            else if (slider.name == "SFX")
            {
                settingsSFX = slider;
            }
        }
    }

    private void ApplySliderVolumes()
    {
        if (settingsMusic != null)
        {
            MusicVolume = settingsMusic.value;
            if (musicSource != null)
            {
                musicSource.volume = MusicVolume;
            }
        }

        if (settingsSFX != null)
        {
            SFXVolume = settingsSFX.value;
            if (sfxSource != null)
            {
                sfxSource.volume = SFXVolume;
            }
        }
    }

    private Sound FindSound(Sound[] sounds, string soundName)
    {
        if (sounds == null)
        {
            return null;
        }

        return Array.Find(sounds, sound => sound != null && sound.name == soundName);
    }
}
