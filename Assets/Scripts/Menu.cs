using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Menu : MonoBehaviour
{
    [SerializeField] private GameObject settingsSound = null;
    private bool OnOff = false;

    [SerializeField] private Slider Music = null;
    [SerializeField] private Slider SFX = null;

    private float musicVolume = 1f;
    private float SFXVolume = 1f;

    public void QuitGame()
    {
        Application.Quit();
    }

    public void ToBattle()
    {
        SceneManager.LoadScene(SceneIndexes.Tutorial);
    }

    public void Settings()
    {
        if (settingsSound == null)
        {
            return;
        }

        OnOff = !OnOff;
        settingsSound.SetActive(OnOff);
    }

    public void PlayGame()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResetSession();
        }

        SceneManager.LoadScene(SceneIndexes.Game1);
    }

    public void Introduction()
    {
        SceneManager.LoadScene(SceneIndexes.Introduction);
    }

    public void BackToMenu()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResetSession();
        }

        AudioManager audioManager = AudioManager.Instance;
        if (audioManager != null)
        {
            audioManager.StopMusic(SoundNames.Win, audioManager.MusicVolume);
            audioManager.StopMusic(SoundNames.Lose, audioManager.MusicVolume);
        }

        SceneManager.LoadScene(SceneIndexes.Menu);
    }

    public void MuteMusic()
    {
        if (Music == null)
        {
            return;
        }

        if (Music.value > 0f)
        {
            musicVolume = Music.value;
            Music.value = 0f;
        }
        else
        {
            Music.value = musicVolume;
        }
    }

    public void MuteSFX()
    {
        if (SFX == null)
        {
            return;
        }

        if (SFX.value > 0f)
        {
            SFXVolume = SFX.value;
            SFX.value = 0f;
        }
        else
        {
            SFX.value = SFXVolume;
        }
    }
}
