using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Central case state: briefing -> explore & talk -> collect evidence ->
/// use hints -> accuse. Correct accusation moves to the next case;
/// a wrong accusation fails the case and it restarts from the beginning.
/// (All case content is in Arabic.)
/// </summary>
public class CaseManager : MonoBehaviour
{
    public static CaseManager Instance { get; private set; }

    [Header("Case Data (set by builder per scene)")]
    public string caseTitle = "Crime 1";
    [TextArea(3, 8)] public string briefingText = "";
    public string solutionSuspect = "";
    public string[] hints;
    public int totalClues = 5;

    [Header("Flow")]
    public string nextSceneName = "Crime2"; // empty = last case
    public AudioClip ambientMusic;
    public GameObject celebrationParticlesPrefab;

    public List<string> ClueNames { get; } = new List<string>();
    public List<string> ClueDescriptions { get; } = new List<string>();
    public int CluesFound => ClueNames.Count;
    public bool IsPaused { get; private set; }
    public bool CaseFinished { get; private set; }
    public bool HasNextCase => !string.IsNullOrEmpty(nextSceneName);

    public bool IsBusy =>
        CaseFinished || IsPaused ||
        (UIManager.Instance != null && UIManager.Instance.IsAnyPanelOpen);

    private int hintIndex;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        if (AudioManager.Instance != null && ambientMusic != null)
            AudioManager.Instance.PlayMusic(ambientMusic);
        if (UIManager.Instance != null)
        {
            UIManager.Instance.RefreshHUD();
            UIManager.Instance.ShowBriefing(caseTitle, briefingText);
        }
    }

    // ---------- Evidence ----------
    public bool AddClue(string clueName, string description)
    {
        if (ClueNames.Contains(clueName)) return false;
        ClueNames.Add(clueName);
        ClueDescriptions.Add(description);
        if (UIManager.Instance != null) UIManager.Instance.RefreshHUD();
        return true;
    }

    public bool HasClue(string clueName) => ClueNames.Contains(clueName);

    public string BuildEvidenceText()
    {
        if (ClueNames.Count == 0)
            return "No evidence collected yet.\n\nWalk to objects in the room and press E to examine them.";
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < ClueNames.Count; i++)
            sb.AppendLine($"{i + 1}. {ClueNames[i]}\n   {ClueDescriptions[i]}\n");
        return sb.ToString().Trim();
    }

    // ---------- Hints ----------
    public void ShowNextHint()
    {
        if (hints == null || hints.Length == 0) return;
        string hint = hints[Mathf.Min(hintIndex, hints.Length - 1)];
        hintIndex++;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(AudioManager.Instance.talkSfx);
        if (UIManager.Instance != null)
            UIManager.Instance.ShowBanner($"Hint {hintIndex}: {hint}");
    }

    // ---------- Accusation ----------
    public void Accuse(string suspectName)
    {
        Debug.Log($"[MidnightManor] Accuse('{suspectName}') solution='{solutionSuspect}' finished={CaseFinished}");
        if (CaseFinished) return;

        if (suspectName == solutionSuspect)
        {
            CaseFinished = true;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopMusic();
                AudioManager.Instance.PlaySfx(AudioManager.Instance.winSfx);
            }
            if (celebrationParticlesPrefab != null)
            {
                var detective = FindObjectOfType<DetectiveController>();
                Vector3 at = detective != null ? detective.transform.position + Vector3.up * 1.5f : Vector3.zero;
                Instantiate(celebrationParticlesPrefab, at, Quaternion.identity);
            }
            if (UIManager.Instance != null) UIManager.Instance.ShowSolved();
        }
        else
        {
            CaseFinished = true;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopMusic();
                AudioManager.Instance.PlaySfx(AudioManager.Instance.loseSfx);
            }
            if (UIManager.Instance != null) UIManager.Instance.ShowFailed(suspectName);
        }
    }

    // ---------- Pause / scenes ----------
    public void PauseGame()
    {
        if (CaseFinished) return;
        IsPaused = true;
        Time.timeScale = 0f;
        if (UIManager.Instance != null) UIManager.Instance.ShowPause(true);
    }

    public void ResumeGame()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        if (UIManager.Instance != null) UIManager.Instance.ShowPause(false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsPaused) ResumeGame();
            else if (UIManager.Instance != null && !UIManager.Instance.IsAnyPanelOpen) PauseGame();
        }
        if (Input.GetKeyDown(KeyCode.H) && !IsBusy) ShowNextHint();
    }

    public void RestartCase()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void NextCase()
    {
        Time.timeScale = 1f;
        if (HasNextCase) SceneManager.LoadScene(nextSceneName);
        else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    public void StartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Crime1");
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        Debug.Log("Quit pressed (in Editor the game keeps running).");
#else
        Application.Quit();
#endif
    }
}
