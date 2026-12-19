using UnityEngine;

/// <summary>
/// An examinable piece of evidence in the room. Examining it (E) adds it
/// to the Evidence list, plays a sparkle burst + pickup sound and shows
/// its description in the dialogue box. Re-examining re-reads the description.
/// </summary>
public class ClueHotspot : MonoBehaviour, IInteractable
{
    [Header("Evidence")]
    public string clueName = "Clue";
    [TextArea(2, 5)] public string clueDescription = "...";
    public GameObject sparkleParticlesPrefab;

    private bool found;
    private SpriteRenderer spriteRenderer;

    public string Prompt => found ? $"Press E: Examine ({clueName})" : "Press E: Examine";

    private void Awake()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    public void Interact()
    {
        if (CaseManager.Instance != null && CaseManager.Instance.IsBusy) return;
        if (UIManager.Instance == null) return;

        bool isNew = CaseManager.Instance != null
            && CaseManager.Instance.AddClue(clueName, clueDescription);

        if (isNew)
        {
            found = true;
            if (spriteRenderer != null)
                spriteRenderer.color = new Color(0.75f, 0.75f, 0.8f);
            if (sparkleParticlesPrefab != null)
                Instantiate(sparkleParticlesPrefab,
                    transform.position + Vector3.up * 1.2f, Quaternion.identity);
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySfx(AudioManager.Instance.pickupSfx);
            var detective = FindObjectOfType<DetectiveController>();
            if (detective != null) detective.PlayExamineAnimation();
        }

        UIManager.Instance.ShowDialogue(isNew ? "New Evidence Found!" : "Evidence",
            new[] { $"{clueName}\n{clueDescription}" }, null);
    }
}
