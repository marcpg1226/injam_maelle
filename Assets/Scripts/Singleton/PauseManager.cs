using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance { get; private set; }
    public bool IsPaused { get; private set; } = false;

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void TogglePause()
    {
        if (IsPaused) Resume();
        else Pause();
    }

    public void KeyBind()
    {
        UIManager.Instance.OnMenuButton();
    }

    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        transform.GetChild(0).gameObject.SetActive(true);
    }

    public void Resume()
    {
        // Si el panel de controles quedó abierto, ciérralo
        if (UIManager.Instance != null && UIManager.Instance.m_isOpen)
            UIManager.Instance.OnMenuButton();

        IsPaused = false;
        Time.timeScale = 1f;
        transform.GetChild(0).gameObject.SetActive(false);
    }

    public void LoadMenuScene()
    {
        Resume();
        AudioManager.Instance.PlayMusic(GameManager.Instance.MainMenu);
        SceneManager.LoadScene("Menu");
    }

    public void RestartScene()
    {
        Resume();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ExitGame() => Application.Quit();
}