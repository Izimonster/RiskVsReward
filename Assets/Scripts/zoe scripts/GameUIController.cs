using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;
public class GameUIController : MonoBehaviour
{
    public enum GameState { Menu, Playing, Paused, GameOver }
    public TMP_Text collectiblesText;
    public TMP_Text attemptsText;

    public TMP_Text statusText;
    public GameObject mainMenuPanel;
    public GameObject pausePanel;
    public GameObject gameOverPanel;
    public GameObject howToPlayPanel;
    public TMP_Text gameOverDetailText;
    public GameState state = GameState.Menu;
    private static bool playImmediatelyAfterReload = false;
    private bool showingInstructions;

    public List<GameObject> stuffToEnableWhenTheGameStarts;
    void Awake()
    {
        // Pause before the first physics update in this scene.
        bool startPlaying = playImmediatelyAfterReload;
        playImmediatelyAfterReload = false;
        SetState(startPlaying ? GameState.Playing : GameState.Menu);
    }
    void Update()
    {
        if (Keyboard.current == null ||
        !Keyboard.current.escapeKey.wasPressedThisFrame)
            return;
        if (showingInstructions) CloseHowToPlay();
        else if (state == GameState.Playing) PauseGame();
        else if (state == GameState.Paused) ResumeGame();
    }
    void SetState(GameState next)
    {
        state = next;
        showingInstructions = false;
        Time.timeScale = next == GameState.Playing ? 1f : 0f;
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(next == GameState.Menu);
        if (pausePanel != null)
            pausePanel.SetActive(next == GameState.Paused);
        if (gameOverPanel != null)
            gameOverPanel.SetActive(next == GameState.GameOver);
        if (howToPlayPanel != null)
            howToPlayPanel.SetActive(false);
    }

    public void PlayGame()
    {
        SetState(GameState.Playing);
        foreach (GameObject inst in stuffToEnableWhenTheGameStarts)
        {
            inst.SetActive(true);
        }
        
        FindFirstObjectByType<DialogueDriver>().ShowDialogue("MOTHER is hungry.");
    }
    public void PauseGame()
    {
        if (state == GameState.Playing) SetState(GameState.Paused);
    }
    public void ResumeGame()
    {
        if (state == GameState.Paused) SetState(GameState.Playing);
    }
    public void ShowHowToPlay()
    {
        if (state != GameState.Menu || howToPlayPanel == null) return;
        showingInstructions = true;
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        howToPlayPanel.SetActive(true);
    }
    public void CloseHowToPlay()
    {
        showingInstructions = false;
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        if (mainMenuPanel != null && state == GameState.Menu)
            mainMenuPanel.SetActive(true);
    }
    public void RestartGame()
    {
        Time.timeScale = 1f;
        playImmediatelyAfterReload = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        playImmediatelyAfterReload = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    public void TriggerGameOver(bool winning)
    {
        if (winning)
        {
            gameOverDetailText.text = "YOU WIN!!!";
        }
        if (!winning)
        {
            gameOverDetailText.text = "You lose...";
        }

        SetState(GameState.GameOver);
    }

    public void PlayingUI(int score, int target, int attempts)
    {
        collectiblesText.text = "Collectibles Turned In: " + score + " / " + target;
        attemptsText.text = "Attempts Remaining: " + attempts;
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        Debug.Log("Quit selected. Test quitting in a built game.");
#else
Application.Quit();
#endif
    }
}