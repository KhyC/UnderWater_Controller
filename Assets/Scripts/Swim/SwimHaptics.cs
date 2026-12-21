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
    [Tooltip("Seuil d'activation de l'assistance anti-mur pour vibrer.")]
    [SerializeField, Min(0f)] private float hapticMinWeight = 0.15f;
    [Tooltip("Temps entre deux envois de rumble à la manette.")]
    [SerializeField, Min(0.01f)] private float hapticUpdateInterval = 0.05f;
    [Tooltip("Lissage des intensités de vibration.")]
    [SerializeField, Min(0.1f)] private float hapticSmooth = 6f;

    private SwimController swimmer;
    private float currentLeft;
    private float currentRight;
    private float sinceLastSend;

    private void Awake()
    {
        swimmer = GetComponent<SwimController>();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        float targetLeft = 0f;
        float targetRight = 0f;

        if (enableHaptics && swimmer != null && swimmer.AvoidActive && swimmer.AvoidWeight > hapticMinWeight)
        {
            float intensity = hapticStrength * Mathf.Clamp01(swimmer.AvoidWeight * 1.5f);
            float side = Mathf.Clamp(Vector3.Dot(swimmer.AvoidNormal, transform.right), -1f, 1f);
            targetLeft = intensity * (0.5f + 0.5f * side);
            targetRight = intensity * (0.5f - 0.5f * side);
        }

        float k = 1f - Mathf.Exp(-hapticSmooth * dt);
        currentLeft = Mathf.Lerp(currentLeft, targetLeft, k);
        currentRight = Mathf.Lerp(currentRight, targetRight, k);

        sinceLastSend += dt;
        if (sinceLastSend >= hapticUpdateInterval)
        {
            sinceLastSend = 0f;
            ApplyRumble(currentLeft, currentRight);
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
