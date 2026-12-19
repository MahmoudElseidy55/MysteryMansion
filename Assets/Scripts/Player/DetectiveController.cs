using UnityEngine;

/// <summary>
/// Top-down investigator movement: 8-way walking (WASD / arrows) inside
/// the mansion room, 4-direction animator (Idle/Walk per direction +
/// Examine), Y-sorting so he walks behind/in-front of furniture
/// correctly, and E-key interaction with trigger zones.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class DetectiveController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 4.5f;

    [Header("Room Bounds (position clamp)")]
    public float minX = 0.9f;
    public float maxX = 17.1f;
    public float minY = 0.9f;
    public float maxY = 9.4f;

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private IInteractable currentInteractable;

    private Vector2 moveInput;
    private float dirX;
    private float dirY = -1f; // face down (toward camera) by default

    private static readonly int SpeedParam = Animator.StringToHash("Speed");
    private static readonly int DirXParam = Animator.StringToHash("DirX");
    private static readonly int DirYParam = Animator.StringToHash("DirY");
    private static readonly int ExamineParam = Animator.StringToHash("Examine");

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        animator = GetComponentInChildren<Animator>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private bool BlockedByUI =>
        CaseManager.Instance != null && CaseManager.Instance.IsBusy;

    private void Update()
    {
        if (BlockedByUI)
        {
            moveInput = Vector2.zero;
        }
        else
        {
            moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();
        }

        float speed = moveInput.sqrMagnitude > 0.01f ? 1f : 0f;
        if (speed > 0f)
        {
            if (Mathf.Abs(moveInput.x) > Mathf.Abs(moveInput.y))
            {
                dirX = Mathf.Sign(moveInput.x);
                dirY = 0f;
            }
            else
            {
                dirX = 0f;
                dirY = Mathf.Sign(moveInput.y);
            }
        }

        if (animator != null)
        {
            animator.SetFloat(SpeedParam, speed);
            animator.SetFloat(DirXParam, dirX);
            animator.SetFloat(DirYParam, dirY);
        }

        if (!BlockedByUI && Input.GetKeyDown(KeyCode.E) && currentInteractable != null)
        {
            PlayExamineAnimation();
            currentInteractable.Interact();
        }
    }

    private void FixedUpdate()
    {
        Vector2 targetVelocity = moveInput * moveSpeed;
        rb.velocity = new Vector2(
            Mathf.Lerp(rb.velocity.x, targetVelocity.x, 0.35f),
            Mathf.Lerp(rb.velocity.y, targetVelocity.y, 0.35f));

        Vector2 pos = rb.position;
        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        pos.y = Mathf.Clamp(pos.y, minY, maxY);
        rb.position = pos;
    }

    private void LateUpdate()
    {
        // Y-sorting: the further north (higher Y) an object stands,
        // the more it is drawn behind objects south of it.
        if (spriteRenderer != null)
            spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.position.y * 10f);
    }

    public void PlayExamineAnimation()
    {
        if (animator != null) animator.SetTrigger(ExamineParam);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.layer != LayerMask.NameToLayer("Interactable")) return;
        var interactable = other.GetComponentInParent<IInteractable>();
        if (interactable == null) return;
        currentInteractable = interactable;
        if (UIManager.Instance != null)
            UIManager.Instance.SetPrompt(interactable.Prompt);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.gameObject.layer != LayerMask.NameToLayer("Interactable")) return;
        var interactable = other.GetComponentInParent<IInteractable>();
        if (interactable != null && ReferenceEquals(interactable, currentInteractable))
        {
            currentInteractable = null;
            if (UIManager.Instance != null) UIManager.Instance.SetPrompt("");
        }
    }
}
