using UnityEngine;
using TMPro;
using Unity.VisualScripting;

public class GameManager : MonoBehaviour
{
    public int targetScore = 3;
    public int startingAttempts = 3;

    public TMP_Text collectiblesText;
    public TMP_Text attemptsText;
    public TMP_Text instructionsText;
    public TMP_Text statusText;

    private int currentScore = 0;
    private int currentAttempts;

    public bool isPlaying = true;

    void Start()
    {
        currentAttempts = startingAttempts;

        UpdateUI();

        statusText.text = "";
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
        collectiblesText.text = "Collectibles Turned In: " + currentScore;
        attemptsText.text = "Attempts Remaining: 3";
    }

    public void LoseAttempt()
    {
        if (!isPlaying)
            return;

        currentAttempts--;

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
    }

    void LoseGame()
    {
        isPlaying = false;

        Debug.Log("GAME OVER");
    }
}
