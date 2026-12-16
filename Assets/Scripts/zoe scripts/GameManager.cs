using UnityEngine;
using TMPro;
using Unity.VisualScripting;

public class GameManager : MonoBehaviour
{
    public GameUIController gameUI;
    public int targetScore = 14;
    public int startingAttempts = 5;

    private int currentScore = 0;
    private int currentAttempts;

    public bool isPlaying = true;

    void Start()
    {
        currentAttempts = startingAttempts;

        UpdateUI();
    }

    public void AddScore()
    {
        if (!isPlaying)
            return;

        currentScore++;

        UpdateUI();

        Debug.Log(
             "Score: " +
             currentScore +
             " / " +
             targetScore
         );

        if (currentScore >= targetScore)
        {
            WinGame();
        }
    }

    void UpdateUI()
    {
        gameUI.PlayingUI(currentScore, targetScore, currentAttempts);

        if(!isPlaying && currentScore == targetScore)
        {
            gameUI.TriggerGameOver(true);
        }

        if(!isPlaying && currentAttempts == 0)
        {
            gameUI.TriggerGameOver(false);
        }
    }

    public void LoseAttempt()
    {
        if (!isPlaying)
            return;

        currentAttempts--;

        UpdateUI();

        Debug.Log(
             "Attempts: " +
             currentAttempts
         );

        if (currentAttempts <= 0)
        {
            LoseGame();
        }
    }

    void WinGame()
    {
        isPlaying = false;

        Debug.Log("YOU WIN!");
        UpdateUI();
    }

    void LoseGame()
    {
        isPlaying = false;

        Debug.Log("GAME OVER");
        UpdateUI();
    }
}
