using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Jedino mesto gde se cita tastatura. Radi i sa starim Input Managerom i sa novim Input System paketom.
/// Dev B za efekat ogledala samo postavi InputReader.InvertX = true (i vrati na false kad efekat prodje).
///
/// Kontrole: strelice / WASD = kretanje i penjanje, Space = skok, X / E / J = uhvati-baci, Enter = start, Esc / P = pauza.
/// </summary>
public static class InputReader
{
    public static bool InvertX;

    public static float MoveX
    {
        get
        {
            float x = 0f;
            if (Held(Btn.Left)) x -= 1f;
            if (Held(Btn.Right)) x += 1f;
            return InvertX ? -x : x;
        }
    }

    public static float MoveY
    {
        get
        {
            float y = 0f;
            if (Held(Btn.Down)) y -= 1f;
            if (Held(Btn.Up)) y += 1f;
            return y;
        }
    }

    public static bool UpPressed { get { return Pressed(Btn.Up); } }
    public static bool JumpPressed { get { return Pressed(Btn.Jump); } }
    public static bool ActionPressed { get { return Pressed(Btn.Action); } }
    public static bool StartPressed { get { return Pressed(Btn.Start); } }
    public static bool PausePressed { get { return Pressed(Btn.Pause); } }

    enum Btn { Left, Right, Up, Down, Jump, Action, Start, Pause }

#if ENABLE_INPUT_SYSTEM
    static bool Held(Btn k)
    {
        var kb = Keyboard.current;
        if (kb == null) return false;
        switch (k)
        {
            case Btn.Left: return kb.leftArrowKey.isPressed || kb.aKey.isPressed;
            case Btn.Right: return kb.rightArrowKey.isPressed || kb.dKey.isPressed;
            case Btn.Up: return kb.upArrowKey.isPressed || kb.wKey.isPressed;
            case Btn.Down: return kb.downArrowKey.isPressed || kb.sKey.isPressed;
            case Btn.Jump: return kb.spaceKey.isPressed;
            case Btn.Action: return kb.xKey.isPressed || kb.eKey.isPressed || kb.jKey.isPressed;
            case Btn.Start: return kb.enterKey.isPressed || kb.numpadEnterKey.isPressed;
            case Btn.Pause: return kb.escapeKey.isPressed || kb.pKey.isPressed;
        }
        return false;
    }

    static bool Pressed(Btn k)
    {
        var kb = Keyboard.current;
        if (kb == null) return false;
        switch (k)
        {
            case Btn.Left: return kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame;
            case Btn.Right: return kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame;
            case Btn.Up: return kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
            case Btn.Down: return kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame;
            case Btn.Jump: return kb.spaceKey.wasPressedThisFrame;
            case Btn.Action: return kb.xKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame;
            case Btn.Start: return kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
            case Btn.Pause: return kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame;
        }
        return false;
    }
#else
    static bool Held(Btn k)
    {
        switch (k)
        {
            case Btn.Left: return Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A);
            case Btn.Right: return Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);
            case Btn.Up: return Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W);
            case Btn.Down: return Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S);
            case Btn.Jump: return Input.GetKey(KeyCode.Space);
            case Btn.Action: return Input.GetKey(KeyCode.X) || Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.J);
            case Btn.Start: return Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter);
            case Btn.Pause: return Input.GetKey(KeyCode.Escape) || Input.GetKey(KeyCode.P);
        }
        return false;
    }

    static bool Pressed(Btn k)
    {
        switch (k)
        {
            case Btn.Left: return Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
            case Btn.Right: return Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
            case Btn.Up: return Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
            case Btn.Down: return Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
            case Btn.Jump: return Input.GetKeyDown(KeyCode.Space);
            case Btn.Action: return Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.J);
            case Btn.Start: return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            case Btn.Pause: return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
        }
        return false;
    }
#endif
}
