/// <summary>
/// Anything the detective can examine with the E key:
/// suspects (NPCSuspect), evidence (ClueHotspot) and the accusation desk.
/// </summary>
public interface IInteractable
{
    string Prompt { get; }
    void Interact();
}
