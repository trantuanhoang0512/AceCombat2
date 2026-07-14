using UnityEngine;
using UnityEngine.SceneManagement;

public class TimeOut : MonoBehaviour
{
    [SerializeField] private float timeOut;
    [SerializeField] private float timeRemain;
    [SerializeField] private int Scene;

    [SerializeField] private GameObject plane;

    private bool finished;

    private void Start()
    {
        timeRemain = timeOut;
        if (plane == null && Plane.Instance != null)
        {
            plane = Plane.Instance.gameObject;
        }
    }

    private void Update()
    {
        if (finished)
        {
            return;
        }

        if (IsPlaneDead())
        {
            FinishLevel(SceneIndexes.EndGame, "Lose");
            return;
        }

        timeRemain -= Time.deltaTime;
        if (timeRemain <= 0f)
        {
            string result = Scene == SceneIndexes.EndGame ? "Win" : string.Empty;
            FinishLevel(Scene, result);
        }
    }

    private bool IsPlaneDead()
    {
        return plane == null || !plane.activeSelf;
    }

    private void FinishLevel(int nextScene, string result)
    {
        finished = true;

        GameManager gameManager = GameManager.Instance;
        if (gameManager != null && Plane.Instance != null)
        {
            gameManager.AddScore(Plane.Instance.score);
            if (!string.IsNullOrEmpty(result))
            {
                gameManager.WinOrLose = result;
            }
        }

        AudioManager audioManager = AudioManager.Instance;
        if (audioManager != null && nextScene == SceneIndexes.EndGame)
        {
            audioManager.StopMusic(SoundNames.Fly, audioManager.MusicVolume);
        }

        SceneManager.LoadScene(nextScene);
    }
}
