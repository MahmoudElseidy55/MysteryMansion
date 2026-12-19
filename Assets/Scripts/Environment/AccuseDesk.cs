using UnityEngine;

/// <summary>The desk where the detective makes the final accusation.</summary>
public class AccuseDesk : MonoBehaviour, IInteractable
{
    public string Prompt => "Press E: Make an Accusation";

    public void Interact()
    {
        if (CaseManager.Instance != null && CaseManager.Instance.IsBusy) return;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(AudioManager.Instance.doorSfx);
        if (UIManager.Instance != null)
            UIManager.Instance.ShowAccuse();
    }
}
