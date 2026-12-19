using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Owns all case UI (Arabic): HUD, pre-case Briefing, dialogue,
/// Evidence list, Accusation panel and the solved/failed screens.
/// All texts are switched to right-to-left Arabic in Awake.
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("HUD")]
    public TextMeshProUGUI caseTitleText;
    public TextMeshProUGUI evidenceText;
    public TextMeshProUGUI bannerText;
    public TextMeshProUGUI promptText;
    public Button hintButton;
    public Button evidenceButton;
    public Button pauseButton;

    [Header("Briefing (before each crime)")]
    public GameObject briefingPanel;
    public TextMeshProUGUI briefingTitleText;
    public TextMeshProUGUI briefingBodyText;
    public Button startInvestigationButton;

    [Header("Dialogue")]
    public GameObject dialoguePanel;
    public TextMeshProUGUI speakerNameText;
    public TextMeshProUGUI dialogueBodyText;
    public Button dialogueNextButton;

    [Header("Evidence List")]
    public GameObject evidencePanel;
    public TextMeshProUGUI evidenceBodyText;
    public Button evidenceCloseButton;

    [Header("Accusation")]
    public GameObject accusePanel;
    public TextMeshProUGUI accuseSubtitleText;
    public Button[] accuseButtons;
    public string[] accuseSuspectNames;
    public Button accuseCancelButton;

    [Header("End Screens")]
    public GameObject solvedPanel;
    public TextMeshProUGUI solvedStatsText;
    public Button nextCaseButton;
    public Button replaySolvedButton;
    public Button solvedMenuButton;
    public GameObject failedPanel;
    public TextMeshProUGUI failedBodyText;
    public Button failedRetryButton;
    public GameObject failedMenuButtonGO;
    public Button failedMenuButton;

    [Header("Pause")]
    public GameObject pausePanel;
    public Button resumeButton;
    public Button restartButton;
    public Button pauseMenuButton;

    private string[] dialogueLines;
    private int dialogueIndex;
    private Action dialogueOnClose;
    private float dialogueOpenedAt;
    private Coroutine bannerRoutine;

    public bool IsAnyPanelOpen =>
        IsOpen(briefingPanel) || IsOpen(dialoguePanel) || IsOpen(evidencePanel) ||
        IsOpen(accusePanel) || IsOpen(solvedPanel) || IsOpen(failedPanel) || IsOpen(pausePanel);

    private static bool IsOpen(GameObject panel) => panel != null && panel.activeSelf;

    /// <summary>Shape Arabic text (connect letters) before displaying it.</summary>
    private static string Ar(string s) => ArabicShaper.Shape(s);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // English LTR UI: make sure no text is stuck in RTL mode.
        foreach (var tmp in GetComponentsInChildren<TMP_Text>(true))
            tmp.isRightToLeftText = false;
    }

    private void Start()
    {
        WireButton(hintButton, () => CaseManager.Instance.ShowNextHint());
        WireButton(evidenceButton, ToggleEvidence);
        WireButton(pauseButton, () => CaseManager.Instance.PauseGame());

        WireButton(startInvestigationButton, HideBriefing);
        WireButton(dialogueNextButton, AdvanceDialogue);
        WireButton(evidenceCloseButton, () => SetEvidenceOpen(false));

        if (accuseButtons != null && accuseSuspectNames != null)
        {
            for (int i = 0; i < accuseButtons.Length && i < accuseSuspectNames.Length; i++)
            {
                string suspect = accuseSuspectNames[i];
                WireButton(accuseButtons[i], () => CaseManager.Instance.Accuse(suspect));
            }
        }
        WireButton(accuseCancelButton, () => SetOpen(accusePanel, false));

        WireButton(nextCaseButton, () => CaseManager.Instance.NextCase());
        WireButton(replaySolvedButton, () => CaseManager.Instance.RestartCase());
        WireButton(solvedMenuButton, () => CaseManager.Instance.GoToMainMenu());
        WireButton(failedRetryButton, () => CaseManager.Instance.RestartCase());
        WireButton(failedMenuButton, () => CaseManager.Instance.GoToMainMenu());

        WireButton(resumeButton, () => CaseManager.Instance.ResumeGame());
        WireButton(restartButton, () => CaseManager.Instance.RestartCase());
        WireButton(pauseMenuButton, () => CaseManager.Instance.GoToMainMenu());

        SetOpen(dialoguePanel, false);
        SetOpen(evidencePanel, false);
        SetOpen(accusePanel, false);
        SetOpen(solvedPanel, false);
        SetOpen(failedPanel, false);
        SetOpen(pausePanel, false);
        if (bannerText != null) bannerText.text = "";
        if (promptText != null) promptText.text = "";
        RefreshHUD();
    }

    private void Update()
    {
        if (IsOpen(dialoguePanel)
            && Time.unscaledTime > dialogueOpenedAt + 0.25f
            && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)))
        {
            AdvanceDialogue();
        }

        if (IsOpen(accusePanel) && accuseSuspectNames != null && CaseManager.Instance != null)
        {
            for (int i = 0; i < accuseSuspectNames.Length && i < 9; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    CaseManager.Instance.Accuse(accuseSuspectNames[i]);
                    break;
                }
            }
        }

        if (Input.GetKeyDown(KeyCode.Tab))
        {
            if (IsOpen(evidencePanel)) SetEvidenceOpen(false);
            else if (!IsAnyPanelOpen) ToggleEvidence();
        }
    }

    private void WireButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null) return;
        button.onClick.AddListener(() =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUiClick();
            action.Invoke();
        });
    }

    private static void SetOpen(GameObject panel, bool open)
    {
        if (panel != null) panel.SetActive(open);
    }

    // ---------- HUD ----------
    public void RefreshHUD()
    {
        var cm = CaseManager.Instance;
        if (cm == null) return;
        if (evidenceText != null)
            evidenceText.text = $"Evidence: {cm.CluesFound} / {cm.totalClues}";
        if (caseTitleText != null)
            caseTitleText.text = Ar(cm.caseTitle);
    }

    public void SetPrompt(string text)
    {
        if (promptText != null) promptText.text = Ar(text ?? "");
    }

    public void ShowBanner(string text)
    {
        if (bannerText == null) return;
        bannerText.text = Ar(text);
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        bannerRoutine = StartCoroutine(ClearBannerAfter(4f));
    }

    private IEnumerator ClearBannerAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if (bannerText != null) bannerText.text = "";
    }

    // ---------- Briefing ----------
    public void ShowBriefing(string title, string body)
    {
        if (briefingTitleText != null) briefingTitleText.text = Ar(title);
        if (briefingBodyText != null) briefingBodyText.text = Ar(body);
        SetOpen(briefingPanel, true);
    }

    public void HideBriefing()
    {
        SetOpen(briefingPanel, false);
    }

    // ---------- Dialogue ----------
    public void ShowDialogue(string speaker, string[] lines, Action onClose)
    {
        if (lines == null || lines.Length == 0) return;
        dialogueLines = lines;
        dialogueIndex = 0;
        dialogueOnClose = onClose;
        dialogueOpenedAt = Time.unscaledTime;
        if (speakerNameText != null) speakerNameText.text = Ar(speaker);
        ShowCurrentDialogueLine();
        SetOpen(dialoguePanel, true);
        SetPrompt("");
    }

    private void ShowCurrentDialogueLine()
    {
        if (dialogueBodyText != null && dialogueLines != null && dialogueIndex < dialogueLines.Length)
            dialogueBodyText.text = Ar(dialogueLines[dialogueIndex]);
    }

    public void AdvanceDialogue()
    {
        if (!IsOpen(dialoguePanel)) return;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(AudioManager.Instance.talkSfx);
        if (dialogueLines != null && dialogueIndex < dialogueLines.Length - 1)
        {
            dialogueIndex++;
            ShowCurrentDialogueLine();
            return;
        }
        CloseDialogue();
    }

    private void CloseDialogue()
    {
        SetOpen(dialoguePanel, false);
        dialogueLines = null;
        var callback = dialogueOnClose;
        dialogueOnClose = null;
        callback?.Invoke();
    }

    // ---------- Evidence ----------
    public void ToggleEvidence()
    {
        if (IsOpen(evidencePanel)) { SetEvidenceOpen(false); return; }
        // Never stack the evidence list over dialogue/briefing/accuse panels.
        if (IsOpen(dialoguePanel) || IsOpen(briefingPanel) || IsOpen(accusePanel)) return;
        SetEvidenceOpen(true);
    }

    private void SetEvidenceOpen(bool open)
    {
        if (open)
        {
            if (evidenceBodyText != null && CaseManager.Instance != null)
                evidenceBodyText.text = Ar(CaseManager.Instance.BuildEvidenceText());
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySfx(AudioManager.Instance.pageSfx);
        }
        SetOpen(evidencePanel, open);
    }

    // ---------- Accusation / end screens ----------
    public void ShowAccuse()
    {
        var cm = CaseManager.Instance;
        if (accuseSubtitleText != null && cm != null)
            accuseSubtitleText.text = Ar(
                $"Evidence collected: {cm.CluesFound} / {cm.totalClues}\nWho did it? (Press a number key)");

        // Bring the panel above every other panel and re-wire its buttons
        // every time it opens, so clicks always land (defensive fix).
        if (accusePanel != null) accusePanel.transform.SetAsLastSibling();
        if (accuseButtons != null && accuseSuspectNames != null)
        {
            for (int i = 0; i < accuseButtons.Length && i < accuseSuspectNames.Length; i++)
            {
                var btn = accuseButtons[i];
                if (btn == null) continue;
                string suspect = accuseSuspectNames[i];
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() =>
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayUiClick();
                    Debug.Log($"[MidnightManor] Accuse button clicked: {suspect}");
                    if (CaseManager.Instance != null) CaseManager.Instance.Accuse(suspect);
                });
            }
        }
        SetOpen(accusePanel, true);
    }

    public void ShowSolved()
    {
        var cm = CaseManager.Instance;
        if (solvedStatsText != null && cm != null)
        {
            solvedStatsText.text = Ar(cm.HasNextCase
                ? $"Evidence collected: {cm.CluesFound} / {cm.totalClues}\n\nThe culprit is caught! On to the next crime, detective."
                : $"Evidence collected: {cm.CluesFound} / {cm.totalClues}\n\nALL CRIMES SOLVED\nJustice is served, detective.");
        }
        SetOpen(accusePanel, false);
        SetOpen(solvedPanel, true);
        if (nextCaseButton != null)
            nextCaseButton.gameObject.SetActive(cm != null && cm.HasNextCase);
    }

    public void ShowFailed(string wrongSuspect)
    {
        if (failedBodyText != null)
            failedBodyText.text = Ar(
                $"You accused {wrongSuspect}...\n\nBut the evidence does not lie. The real culprit slips away into the night.\n\nThe crime must be reopened - from the very beginning.");
        SetOpen(accusePanel, false);
        SetOpen(failedPanel, true);
    }

    public void ShowPause(bool show)
    {
        SetOpen(pausePanel, show);
    }
}
