using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

/// <summary>
/// One place for all keyboard input. Works with both the old Input Manager
/// and the new Input System package, so the project compiles either way.
/// </summary>
public static class InputHelper
{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
    public static Vector2 GetMove()
    {
        Keyboard k = Keyboard.current;
        if (k == null) return Vector2.zero;
        float x = 0f, y = 0f;
        if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1f;
        if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1f;
        if (k.sKey.isPressed || k.downArrowKey.isPressed) y -= 1f;
        if (k.wKey.isPressed || k.upArrowKey.isPressed) y += 1f;
        return new Vector2(x, y);
    }

    public static bool InteractPressed => Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;

    public static bool WorkHeld => Keyboard.current != null && Keyboard.current.fKey.isPressed;

    public static bool WorkPressed => Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;

    public static bool PausePressed => Keyboard.current != null &&
        (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame);

    public static bool RecipesTogglePressed => Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;

    public static bool RotatePressed => Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;

    public static bool SubmitPressed => Keyboard.current != null &&
        (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame);

    /// <summary>Returns 1-3 when that number key was pressed this frame, otherwise 0.</summary>
    public static int NumberPressed()
    {
        Keyboard k = Keyboard.current;
        if (k == null) return 0;
        if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) return 1;
        if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) return 2;
        if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) return 3;
        return 0;
    }
#else
    public static Vector2 GetMove()
    {
        // "Horizontal" and "Vertical" cover both WASD and the arrow keys.
        return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
    }

    public static bool InteractPressed => Input.GetKeyDown(KeyCode.E);

    public static bool WorkHeld => Input.GetKey(KeyCode.F);

    public static bool WorkPressed => Input.GetKeyDown(KeyCode.F);

    public static bool PausePressed => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);

    public static bool RecipesTogglePressed => Input.GetKeyDown(KeyCode.Q);

    public static bool RotatePressed => Input.GetKeyDown(KeyCode.R);

    public static bool SubmitPressed => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);

    /// <summary>Returns 1-3 when that number key was pressed this frame, otherwise 0.</summary>
    public static int NumberPressed()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) return 1;
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) return 2;
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) return 3;
        return 0;
    }
#endif
}
