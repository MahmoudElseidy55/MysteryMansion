using UnityEngine;

/// <summary>
/// A suspect standing in the mansion. Talking opens a dialogue; if a
/// specific clue was found first, a nervous second set of lines is used.
/// The suspect turns to face the detective and plays inspect ("talk")
/// frames while the dialogue is open.
/// </summary>
public class NPCSuspect : MonoBehaviour, IInteractable
{
    [Header("Suspect")]
    public string suspectName = "Suspect";

    [Header("Dialogue")]
    [TextArea(2, 6)] public string[] dialogueLines;
    [TextArea(2, 6)] public string[] dialogueAfterClue;
    public string requiredClueName;

    private Animator animator;

    private static readonly int TalkingParam = Animator.StringToHash("Talking");
    private static readonly int DirXParam = Animator.StringToHash("DirX");
    private static readonly int DirYParam = Animator.StringToHash("DirY");

    public string Prompt => $"Press E: Talk to {suspectName}";

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        // Face down (toward the room/camera) by default.
        SetDirection(0f, -1f);
    }

    private void SetDirection(float x, float y)
    {
        if (animator == null) return;
        animator.SetFloat(DirXParam, x);
        animator.SetFloat(DirYParam, y);
    }

    public void Interact()
    {
        if (CaseManager.Instance != null && CaseManager.Instance.IsBusy) return;
        if (UIManager.Instance == null) return;

        FaceDetective();

        bool nervous = !string.IsNullOrEmpty(requiredClueName)
            && CaseManager.Instance != null
            && CaseManager.Instance.HasClue(requiredClueName)
            && dialogueAfterClue != null
            && dialogueAfterClue.Length > 0;

        string[] lines = nervous ? dialogueAfterClue : dialogueLines;
        if (lines == null || lines.Length == 0) return;

        SetTalking(true);
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(AudioManager.Instance.talkSfx);
        UIManager.Instance.ShowDialogue(suspectName, lines, () => SetTalking(false));
    }

    public void SetTalking(bool talking)
    {
        if (animator != null) animator.SetBool(TalkingParam, talking);
    }

    private void FaceDetective()
    {
        var detective = FindObjectOfType<DetectiveController>();
        if (detective == null) return;
        Vector2 toDetective = detective.transform.position - transform.position;
        if (Mathf.Abs(toDetective.x) > Mathf.Abs(toDetective.y))
            SetDirection(Mathf.Sign(toDetective.x), 0f);
        else
            SetDirection(0f, Mathf.Sign(toDetective.y));
    }
}
