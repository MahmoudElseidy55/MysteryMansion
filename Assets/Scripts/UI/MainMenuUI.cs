using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Main menu buttons: Start Case, How to Play, Quit.</summary>
public class MainMenuUI : MonoBehaviour
{
    public Button startButton;
    public Button howToButton;
    public Button quitButton;
    public GameObject howToPanel;
    public Button closeHowToButton;

    [Header("Music (plays as soon as the menu opens)")]
    public AudioClip menuMusic;

    private void Start()
    {
        // Always launch in fullscreen at the display's native resolution.
        Screen.SetResolution(
            Screen.currentResolution.width,
            Screen.currentResolution.height,
            FullScreenMode.FullScreenWindow);

        if (AudioManager.Instance != null && menuMusic != null)
            AudioManager.Instance.PlayMusic(menuMusic);

        if (howToPanel != null) howToPanel.SetActive(false);
        if (startButton != null) startButton.onClick.AddListener(StartGame);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
        if (howToButton != null) howToButton.onClick.AddListener(() => ToggleHowTo(true));
        if (closeHowToButton != null) closeHowToButton.onClick.AddListener(() => ToggleHowTo(false));
    }

    private void Click()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayUiClick();
    }

    public void StartGame()
    {
        Click();
        Time.timeScale = 1f;
        SceneManager.LoadScene("Crime1");
    }

    public void QuitGame()
    {
        Click();
#if UNITY_EDITOR
        Debug.Log("Quit pressed (in Editor the game keeps running).");
#else
        Application.Quit();
#endif
    }

    public void ToggleHowTo(bool show)
    {
        Click();
        if (howToPanel != null) howToPanel.SetActive(show);
    }
}
