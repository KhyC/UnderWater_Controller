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

    public static float ReadVertical()
    {
        float value = 0f;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.rKey.isPressed) value += 1f;
            if (keyboard.fKey.isPressed) value -= 1f;
        }

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null)
        {
            if (gamepad.dpad.up.isPressed) value += 1f;
            if (gamepad.dpad.down.isPressed) value -= 1f;
        }

        return Mathf.Clamp(value, -1f, 1f);
    }

    public static float ReadRoll()
    {
        float value = 0f;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.qKey.isPressed) value += 1f;
            if (keyboard.eKey.isPressed) value -= 1f;
        }

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null)
        {
            if (gamepad.leftShoulder.isPressed) value += 1f;
            if (gamepad.rightShoulder.isPressed) value -= 1f;
        }

        return Mathf.Clamp(value, -1f, 1f);
    }

    public static bool BrakeHeld()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;
        bool keyboardBrake = keyboard != null && (keyboard.spaceKey.isPressed || keyboard.leftCtrlKey.isPressed);
        bool gamepadBrake = gamepad != null && gamepad.leftTrigger.ReadValue() > 0.5f;
        return keyboardBrake || gamepadBrake;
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
