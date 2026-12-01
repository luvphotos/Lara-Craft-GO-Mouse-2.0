using System.Reflection;
using Technology.Core;
using UnityEngine;

// Moves Lara when the mouse moves, as if you were clicking and dragging, without the click.
// Called at the start of InputManager.Update() every frame.
//
// Press M in a level to switch between:
//   mouse-move ON : pointer hidden and locked in place, so it can't wander onto buttons.
//                   Moving the mouse is read as a drag and Lara steps that way.
//   mouse-move OFF: pointer visible, mouse and clicking work normally.
//
// Clicking while mouse-move is on switches to mouse-move OFF, so the pointer appears
// and you can click what you want. That first click only brings the pointer back; the
// game doesn't see it. Press M to go back.
public static class LaraMouse
{
    static bool enabled = true;
    static bool init;
    static Vector3 last;
    static Vector2 acc;
    static bool armed = true;
    static float lastActivity;
    static float lastMove = -10f;
    static MethodInfo moveMethod;
    static bool captured;
    static float pixelsPerAxis = 10f; // "Mouse X/Y" units -> pixels; learned while the pointer is free
    static int settleFrames;          // frames to ignore after locking/unlocking (the OS moves the pointer)
    static bool swallowing;           // hiding the click that brought the pointer back from the game
    static FieldInfo inputMethodField;
    static object savedInputMethod;
    static MouseStateManager[] pausedClickers;

    const float ThresholdFraction = 0.04f; // drag needed for one step, as a share of screen height
    const float IdleToRearm = 0.10f;       // pause this long and the next movement is a new drag
    const float RepeatDelay = 0.30f;       // keep dragging and she steps again after this long

    static void SetCaptured(bool on)
    {
        if (on == captured) return;
        captured = on;
        UnityEngine.Cursor.visible = !on;
        UnityEngine.Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
        acc = Vector2.zero;
        init = false;
        settleFrames = 4;
    }

    // Keep the game from treating the pointer-revealing click as a tap or drag:
    // switch its input to touch-only and pause its click handler until the button is released.
    static void BeginSwallow(InputManager im)
    {
        if (swallowing) return;
        swallowing = true;
        if (inputMethodField == null)
            inputMethodField = typeof(InputManager).GetField("m_InputMethod", BindingFlags.Instance | BindingFlags.NonPublic);
        if (inputMethodField != null)
        {
            savedInputMethod = inputMethodField.GetValue(im);
            inputMethodField.SetValue(im, System.Enum.Parse(inputMethodField.FieldType, "Touches"));
        }
        pausedClickers = Object.FindObjectsOfType<MouseStateManager>();
        foreach (MouseStateManager m in pausedClickers) if (m != null) m.enabled = false;
    }

    static void EndSwallow(InputManager im)
    {
        swallowing = false;
        if (inputMethodField != null && savedInputMethod != null && im != null)
            inputMethodField.SetValue(im, savedInputMethod);
        savedInputMethod = null;
        if (pausedClickers != null)
            foreach (MouseStateManager m in pausedClickers) if (m != null) m.enabled = true;
        pausedClickers = null;
    }

    static PlayerPawn LivePawn()
    {
        if (!GameSingleton<GameManager>.IsInstantiated) return null;
        PlayerPawn pawn = GameSingleton<GameManager>.Instance.PlayerPawn;
        if (pawn == null || pawn.IsDying || pawn.IsDead) return null;
        return pawn;
    }

    public static void Tick(InputManager im)
    {
        try
        {
            PlayerPawn pawn = (im != null && im.IsActive) ? LivePawn() : null;

            if (swallowing && !Input.GetMouseButton(0) && !Input.GetMouseButton(1)
                && !Input.GetMouseButtonUp(0) && !Input.GetMouseButtonUp(1))
                EndSwallow(im);

            if (Input.GetKeyDown(KeyCode.M)) { enabled = !enabled; acc = Vector2.zero; }
            // A click while the pointer is hidden: bring the pointer back so you can aim.
            if (captured && (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)))
            {
                enabled = false;
                BeginSwallow(im);
            }

            SetCaptured(enabled && pawn != null);
            if (captured) { UnityEngine.Cursor.visible = false; UnityEngine.Cursor.lockState = CursorLockMode.Locked; }

            float ax = Input.GetAxisRaw("Mouse X");
            float ay = Input.GetAxisRaw("Mouse Y");

            if (!captured)
            {
                // Pointer is free: never move Lara, just learn how mouse units map to pixels.
                Vector3 p = Input.mousePosition;
                if (settleFrames > 0) { settleFrames--; last = p; init = true; return; }
                if (init)
                {
                    Vector2 pd = new Vector2(p.x - last.x, p.y - last.y);
                    float a = Mathf.Sqrt(ax * ax + ay * ay);
                    if (a > 0.05f && pd.magnitude > 2f)
                        pixelsPerAxis = Mathf.Lerp(pixelsPerAxis, Mathf.Clamp(pd.magnitude / a, 0.5f, 200f), 0.2f);
                }
                last = p;
                init = true;
                return;
            }

            // Just locked: the OS jumps the pointer to the centre. Don't read that as a swipe.
            if (settleFrames > 0) { settleFrames--; acc = Vector2.zero; armed = true; return; }

            Vector2 d = new Vector2(ax, ay) * pixelsPerAxis;
            float now = Time.unscaledTime;

            if (d.sqrMagnitude < 0.25f)
            {
                if (now - lastActivity > IdleToRearm) { acc = Vector2.zero; armed = true; }
                return;
            }
            lastActivity = now;
            if (!armed && now - lastMove > RepeatDelay) armed = true;
            if (!armed) return;

            acc += d;
            if (acc.magnitude < Screen.height * ThresholdFraction) return;

            Vector2 dir = acc.normalized;
            acc = Vector2.zero;
            armed = false;
            lastMove = now;

            // Same as a drag in that direction: the game's own direction-to-path move.
            Node node = pawn.GetNodeAtEndOfTurn();
            if (node == null) return;
            if (moveMethod == null)
                moveMethod = typeof(InputManager).GetMethod("PlayerMoveController", BindingFlags.Instance | BindingFlags.NonPublic);
            if (moveMethod == null) return;
            moveMethod.Invoke(im, new object[] { node, dir, false });
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("LaraMouse: " + e);
        }
    }
}
