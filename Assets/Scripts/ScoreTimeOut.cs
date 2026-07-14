using TMPro;
using UnityEngine;

public class ScoreTimeOut : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI scoreText;

    private void Start()
    {
        PlayResultMusic();
        RefreshScoreText();
    }

    private void PlayResultMusic()
    {
        AudioManager audioManager = AudioManager.Instance;
        GameManager gameManager = GameManager.Instance;
        if (audioManager == null || gameManager == null)
        {
            return;
        }

        string musicName = gameManager.WinOrLose == "Win" ? SoundNames.Win : SoundNames.Lose;
        audioManager.PlayMusic(musicName, audioManager.MusicVolume);
    }

    private void RefreshScoreText()
    {
        if (scoreText == null)
        {
            return;
        }

        GameManager gameManager = GameManager.Instance;
        bool win = gameManager != null && gameManager.WinOrLose == "Win";
        int score = gameManager != null ? gameManager.Score : 0;

        scoreText.color = win ? new Color(0.18f, 0.78f, 0.82f, 1f) : new Color(1f, 0.32f, 0.18f, 1f);
        scoreText.alignment = TextAlignmentOptions.Center;
        scoreText.enableAutoSizing = true;
        scoreText.fontSizeMin = 18f;
        scoreText.fontSizeMax = 42f;
        scoreText.text = (win ? "MISSION COMPLETE" : "AIRCRAFT LOST") + "\n" +
                         "TOTAL SCORE  " + score + "\n" +
                         (win ? "Air superiority established" : "Return to hangar and rearm");
    }
}
