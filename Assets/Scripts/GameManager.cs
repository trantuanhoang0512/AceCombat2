using UnityEngine;

public class GameManager : Singleton<GameManager>
{
    [SerializeField] public int Score;
    [SerializeField] public string WinOrLose;

    private void Start()
    {
        if (Instance != this)
        {
            return;
        }

        DontDestroyOnLoad(gameObject);
        ResetSession();
    }

    public void AddScore(int value)
    {
        Score += value;
    }

    public void ResetSession()
    {
        Score = 0;
        WinOrLose = string.Empty;
    }
}
