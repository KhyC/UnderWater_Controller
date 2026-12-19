using UnityEngine;
using UnityEngine.InputSystem;

internal static class SwimInput
{
    public static Vector2 ReadSteering()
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

    public static float ReadThrottle()
    {
        float value = 0f;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.leftShiftKey.isPressed) value = 1f;

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null) value = Mathf.Max(value, gamepad.rightTrigger.ReadValue());

        return value;
    }

    public static float ReadBrake()
    {
        float value = 0f;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.leftCtrlKey.isPressed) value = 1f;

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null) value = Mathf.Max(value, gamepad.leftTrigger.ReadValue());

        return value;
    }

    public static float ReadRoll()
    {
        float value = 0f;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.eKey.isPressed) value += 1f;
            if (keyboard.qKey.isPressed) value -= 1f;
        }

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null)
        {
            if (gamepad.rightShoulder.isPressed) value += 1f;
            if (gamepad.leftShoulder.isPressed) value -= 1f;
        }

        return Mathf.Clamp(value, -1f, 1f);
    }

    public static bool SprintHeld()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;
        return (keyboard != null && keyboard.spaceKey.isPressed)
            || (gamepad != null && gamepad.buttonSouth.isPressed);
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
}
