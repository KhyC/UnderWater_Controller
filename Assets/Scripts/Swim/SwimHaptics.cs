using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(SwimController))]
public class SwimHaptics : MonoBehaviour
{
    [Header("Haptique")]
    [Tooltip("Active la vibration basique de la manette (rumble stéréo).")]
    [SerializeField] private bool enableHaptics = true;
    [Tooltip("Intensité maximale de la vibration (0 à 1).")]
    [SerializeField, Range(0f, 1f)] private float hapticStrength = 0.7f;
    [Tooltip("Distance de surface qui active la vibration.")]
    [SerializeField, Min(0.1f)] private float hapticSurfaceDistance = 2.5f;
    [Tooltip("Vitesse minimale pour vibrer en passant près d'une surface.")]
    [SerializeField, Min(0f)] private float hapticMinSpeed = 0.5f;
    [Tooltip("Vitesse de référence pour l'intensité de vibration.")]
    [SerializeField, Min(0.1f)] private float hapticSpeedReference = 4f;
    [Tooltip("Temps entre deux envois de rumble à la manette.")]
    [SerializeField, Min(0.01f)] private float hapticUpdateInterval = 0.05f;
    [Tooltip("Lissage des intensités de vibration.")]
    [SerializeField, Min(0.1f)] private float hapticSmooth = 6f;
    [Tooltip("Log les infos de diagnostic haptique.")]
    [SerializeField] private bool debugHaptics = true;

    private SwimController swimmer;
    private float currentLeft;
    private float currentRight;
    private float sinceLastSend;
    private bool loggedActive;
    private float testRumbleUntil = -10f;

    private void Start()
    {
        if (debugHaptics)
            Debug.Log("SwimHaptics : gamepad=" + (Gamepad.current != null ? Gamepad.current.GetType().Name : "aucun"));
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        float targetLeft = 0f;
        float targetRight = 0f;
        float intensity = 0f;

        if (enableHaptics && swimmer != null)
        {
            float distance = swimmer.NearestSurfaceDistance;
            float speed = swimmer.Speed;

            if (distance < hapticSurfaceDistance && speed > hapticMinSpeed)
            {
                float proximity = 1f - Mathf.Clamp01(distance / hapticSurfaceDistance);
                float speedFactor = Mathf.Clamp01(speed / hapticSpeedReference);
                intensity = hapticStrength * proximity * speedFactor;

                float side = Mathf.Clamp(Vector3.Dot(swimmer.NearestSurfaceNormal, transform.right), -1f, 1f);
                targetLeft = intensity * (0.5f + 0.5f * side);
                targetRight = intensity * (0.5f - 0.5f * side);
            }
        }

        if (debugHaptics)
        {
            if (intensity > 0.01f && !loggedActive)
            {
                loggedActive = true;
                Debug.Log("SwimHaptics : vibration active intensity=" + intensity.ToString("0.00"));
            }
            else if (intensity <= 0.01f)
            {
                loggedActive = false;
            }
        }

        if (debugHaptics && Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame)
        {
            testRumbleUntil = Time.time + 0.5f;
            Debug.Log("SwimHaptics : test rumble F8");
        }

        float k = 1f - Mathf.Exp(-hapticSmooth * dt);
        currentLeft = Mathf.Lerp(currentLeft, targetLeft, k);
        currentRight = Mathf.Lerp(currentRight, targetRight, k);

        sinceLastSend += dt;
        if (sinceLastSend >= hapticUpdateInterval)
        {
            sinceLastSend = 0f;
            if (Time.time < testRumbleUntil) ApplyRumble(0.6f, 0.6f);
            else ApplyRumble(currentLeft, currentRight);
        }
    }

    private void ApplyRumble(float left, float right)
    {
        Gamepad gamepad = Gamepad.current;
        if (gamepad != null)
            gamepad.SetMotorSpeeds(left, right);
    }

    private void OnDisable()
    {
        ApplyRumble(0f, 0f);
    }

    private void OnDestroy()
    {
        ApplyRumble(0f, 0f);
    }
}
