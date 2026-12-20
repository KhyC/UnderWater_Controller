using UnityEngine;

[RequireComponent(typeof(Camera))]
public class SwimCameraRig : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform target;
    [SerializeField] private SwimController swimmer;

    [Header("Orbit")]
    [SerializeField, Min(0.1f)] private float distance = 5f;
    [SerializeField] private float heightOffset = 1f;
    [SerializeField, Min(0.0001f)] private float mouseSensitivity = 0.0025f;
    [SerializeField, Min(0f)] private float stickSpeed = 2.5f;
    [SerializeField, Range(-89f, 0f)] private float minPitch = -60f;
    [SerializeField, Range(0f, 89f)] private float maxPitch = 60f;

    [Header("Suivi")]
    [SerializeField] private bool enableAutoAlign = true;
    [SerializeField] private bool followAvatarRoll = false;
    [SerializeField, Range(0f, 1f)] private float rollFollowStrength = 1f;
    [SerializeField, Min(0.1f)] private float followSharpness = 6f;
    [SerializeField, Min(0.1f)] private float rotationSharpness = 6f;
    [SerializeField, Min(0f)] private float autoAlignSpeed = 1.5f;
    [SerializeField, Min(0f)] private float autoAlignDelay = 1.5f;
    [SerializeField] private LayerMask collisionMask;

    [Header("Field of view")]
    [SerializeField] private bool enableSpeedFov = true;
    [SerializeField, Min(1f)] private float baseFov = 60f;
    [SerializeField, Min(0f)] private float speedFovAdd = 20f;
    [SerializeField, Min(0.1f)] private float fovSpeedReference = 5f;

    private Camera cam;
    private float yaw;
    private float pitch = 15f;
    private float lastLookTime = -10f;
    private float currentFov;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        currentFov = baseFov;

        if (target != null)
        {
            Vector3 forward = target.forward;
            yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        }

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        Vector2 mouse = SwimInput.ReadMouseDelta();
        Vector2 stick = SwimInput.ReadRightStick();
        bool looked = false;

        if (mouse.sqrMagnitude > 0.0001f)
        {
            yaw += mouse.x * mouseSensitivity * Mathf.Rad2Deg;
            pitch -= mouse.y * mouseSensitivity * Mathf.Rad2Deg;
            looked = true;
        }

        if (stick.sqrMagnitude > 0.0001f)
        {
            yaw += stick.x * stickSpeed * dt * Mathf.Rad2Deg;
            pitch -= stick.y * stickSpeed * dt * Mathf.Rad2Deg;
            looked = true;
        }

        if (looked) lastLookTime = Time.time;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        if (enableAutoAlign && swimmer != null && !looked && Time.time - lastLookTime > autoAlignDelay)
        {
            Vector3 forward = swimmer.transform.forward;
            float targetYaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            float targetPitch = -Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            float t = 1f - Mathf.Exp(-autoAlignSpeed * dt);
            yaw = Mathf.LerpAngle(yaw, targetYaw, t);
            pitch = Mathf.Lerp(pitch, targetPitch, t);
        }
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 focus = target.position + Vector3.up * heightOffset;
        Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 offset = orbit * Vector3.forward * -distance;
        Vector3 desired = focus + offset;

        if (collisionMask.value != 0 && offset.sqrMagnitude > 0.0001f)
        {
            Vector3 dir = offset / distance;
            if (Physics.SphereCast(focus, 0.25f, dir, out RaycastHit hit, distance, collisionMask))
            {
                float shortened = Mathf.Max(0.5f, hit.distance - 0.25f);
                desired = focus + dir * shortened;
            }
        }

        float t = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desired, t);

        Vector3 toFocus = focus - transform.position;
        if (toFocus.sqrMagnitude > 0.0001f)
        {
            Vector3 up = Vector3.up;
            if (followAvatarRoll && target != null)
                up = Vector3.Lerp(Vector3.up, target.up, rollFollowStrength).normalized;

            Quaternion look = Quaternion.LookRotation(toFocus, up);
            float rt = 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, rt);
        }

        float targetFov = baseFov;
        if (enableSpeedFov && swimmer != null) targetFov += speedFovAdd * Mathf.Clamp01(swimmer.Speed / fovSpeedReference);
        currentFov = Mathf.Lerp(currentFov, targetFov, 1f - Mathf.Exp(-3f * Time.deltaTime));
        cam.fieldOfView = currentFov;
    }
}
