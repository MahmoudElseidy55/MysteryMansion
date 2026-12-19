using UnityEngine;

/// <summary>
/// Startup enforcement for the whole game:
/// - Forces true fullscreen at the display's native resolution.
/// - Applies the themed magnifying-glass cursor (32x32 texture) in
///   ForceSoftware mode, which renders reliably on Windows where
///   hardware cursors silently reject custom textures.
/// Runs in Awake of the main menu (first scene) and persists globally.
/// </summary>
public class CursorManager : MonoBehaviour
{
    public Texture2D cursorTexture;
    public Vector2 hotspot = new Vector2(15f, 13f); // centre of the lens (32px texture)

    private void Awake()
    {
        ApplySettings();
    }

    private void Start()
    {
        ApplySettings();
    }

    private void ApplySettings()
    {
        var display = Display.main;
        Screen.SetResolution(display.systemWidth, display.systemHeight, FullScreenMode.FullScreenWindow);

        if (cursorTexture != null)
        {
            Cursor.SetCursor(cursorTexture, hotspot, CursorMode.ForceSoftware);
            Debug.Log($"[MidnightManor] Magnifier cursor applied: {cursorTexture.name} {cursorTexture.width}x{cursorTexture.height}");
        }
        else
        {
            Debug.LogWarning("[MidnightManor] Cursor texture is null, keeping default cursor.");
        }
        Cursor.visible = true;
    }
}
