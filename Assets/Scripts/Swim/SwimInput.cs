using UnityEngine;
using UnityEngine.InputSystem;

internal static class SwimInput
{
    public static Vector2 ReadMove()
    {
        float x = 0f;
        float y = 0f;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) x -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) x += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) y -= 1f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) y += 1f;
        }

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null)
        {
            Vector2 stick = gamepad.leftStick.ReadValue();
            x += stick.x;
            y += stick.y;
        }

        return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
    }

    public static Vector2 ReadMouseDelta()
    {
        Mouse mouse = Mouse.current;
        return mouse != null ? mouse.delta.ReadValue() : Vector2.zero;
    }

    public static Vector2 ReadRightStick()
    {
        Gamepad gamepad = Gamepad.current;
        return gamepad != null ? gamepad.rightStick.ReadValue() : Vector2.zero;
    }

    public static bool BurstPressed()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;
        return (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            || (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame);
    }

    public static bool BrakeHeld()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;
        bool keyboardBrake = keyboard != null && keyboard.leftCtrlKey.isPressed;
        bool gamepadBrake = gamepad != null && gamepad.leftTrigger.ReadValue() > 0.5f;
        return keyboardBrake || gamepadBrake;
    }

    public static bool FlipPressed()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;
        return (keyboard != null && keyboard.fKey.wasPressedThisFrame)
            || (gamepad != null && gamepad.buttonEast.wasPressedThisFrame);
    }

    public static int DoubleTappedDirection()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return 0;
        if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame) return 1;
        if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame) return 2;
        if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame) return 3;
        if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame) return 4;
        return 0;
    }
}
