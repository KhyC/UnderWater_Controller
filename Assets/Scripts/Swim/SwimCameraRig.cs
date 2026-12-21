using UnityEngine;

[RequireComponent(typeof(Camera))]
public class SwimCameraRig : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Transform de l'avatar à suivre.")]
    [SerializeField] private Transform target;
    [Tooltip("Composant SwimController de l'avatar (auto-alignement et FOV).")]
    [SerializeField] private SwimController swimmer;

    [Header("Orbit")]
    [Tooltip("Distance de la caméra derrière l'avatar.")]
    [SerializeField, Min(0.1f)] private float distance = 5f;
    [Tooltip("Hauteur du point de focus au-dessus de l'avatar.")]
    [SerializeField] private float heightOffset = 1f;
    [Tooltip("Sensibilité de la souris pour la caméra.")]
    [SerializeField, Min(0.0001f)] private float mouseSensitivity = 0.0025f;
    [Tooltip("Vitesse de rotation de la caméra au stick droit.")]
    [SerializeField, Min(0f)] private float stickSpeed = 2.5f;
    [Tooltip("Pitch minimal de la caméra.")]
    [SerializeField, Range(-89f, 0f)] private float minPitch = -60f;
    [Tooltip("Pitch maximal de la caméra.")]
    [SerializeField, Range(0f, 89f)] private float maxPitch = 60f;
    [Tooltip("Inverser l'axe X du stick droit (yaw caméra).")]
    [SerializeField] private bool invertRightStickX = false;
    [Tooltip("Inverser l'axe Y du stick droit (pitch caméra).")]
    [SerializeField] private bool invertRightStickY = false;

    [Header("Suivi")]
    [Tooltip("Active l'auto-alignement de la caméra sur l'avatar.")]
    [SerializeField] private bool enableAutoAlign = true;
    [Tooltip("La caméra suit le roll de l'avatar (pour tester).")]
    [SerializeField] private bool followAvatarRoll = false;
    [Tooltip("Influence du roll de l'avatar sur la caméra (0 à 1).")]
    [SerializeField, Range(0f, 1f)] private float rollFollowStrength = 1f;
    [Tooltip("Ne pas suivre le roll pendant le barrel roll 360°.")]
    [SerializeField] private bool ignoreBarrelRoll = true;
    [Tooltip("Réactivité du suivi du roll (plus petit = plus de retard).")]
    [SerializeField, Min(0.1f)] private float rollFollowSharpness = 4f;
    [Tooltip("Angle de roll en dessous duquel le suivi s'estompe en douceur.")]
    [SerializeField, Min(0f)] private float rollFollowMinAngle = 10f;
    [Tooltip("Angle de roll au-delà duquel la caméra accélère pour rattraper.")]
    [SerializeField, Min(1f)] private float rollFollowMaxAngle = 60f;
    [Tooltip("Réactivité de rattrapage au-delà de rollFollowMaxAngle.")]
    [SerializeField, Min(0.1f)] private float rollFollowCatchUpSharpness = 12f;
    [Tooltip("Retard de la position de la caméra (plus petit = plus de retard).")]
    [SerializeField, Min(0.1f)] private float followSharpness = 6f;
    [Tooltip("Lissage de la rotation caméra (plus petit = plus fluide).")]
    [SerializeField, Min(0.1f)] private float rotationSharpness = 6f;
    [SerializeField, Min(0f)] private float autoAlignSpeed = 1.5f;
    [SerializeField, Min(0f)] private float autoAlignDelay = 1.5f;
    [Tooltip("Mask de collision pour le sphere cast caméra (0 = désactivé).")]
    [SerializeField] private LayerMask collisionMask;

    [Header("Field of view")]
    [Tooltip("Active l'ouverture de FOV avec la vitesse.")]
    [SerializeField] private bool enableSpeedFov = true;
    [Tooltip("FOV de base de la caméra.")]
    [SerializeField, Min(1f)] private float baseFov = 60f;
    [Tooltip("Ouverture de FOV ajoutée avec la vitesse.")]
    [SerializeField, Min(0f)] private float speedFovAdd = 20f;
    [Tooltip("Vitesse de référence pour le FOV dynamique.")]
    [SerializeField, Min(0.1f)] private float fovSpeedReference = 5f;

    private Camera cam;
    private float yaw;
    private float pitch = 15f;
    private float lastLookTime = -10f;
    private float currentFov;
    private float cameraRollAngle;
    private Quaternion baseRotation;
    private float previousAvatarRoll;
    private bool hasPreviousAvatarRoll;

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
        baseRotation = transform.rotation;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        Vector2 mouse = SwimInput.ReadMouseDelta();
        Vector2 stick = SwimInput.ReadRightStick(invertRightStickX, invertRightStickY);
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

    private void UpdateRollFollow()
    {
        float targetRoll = 0f;
        float sharpness = rotationSharpness;

        float avatarRoll = 0f;
        bool valid = followAvatarRoll && target != null && TryGetAvatarRoll(out avatarRoll);
        if (!valid)
        {
            hasPreviousAvatarRoll = false;
        }
        else
        {
            if (hasPreviousAvatarRoll)
            {
                while (avatarRoll - previousAvatarRoll > 180f) avatarRoll -= 360f;
                while (avatarRoll - previousAvatarRoll < -180f) avatarRoll += 360f;
            }
            previousAvatarRoll = avatarRoll;
            hasPreviousAvatarRoll = true;

            bool barrelRoll = swimmer != null && swimmer.IsFlipping && !swimmer.IsVerticalFlip;

            if (!(ignoreBarrelRoll && barrelRoll))
            {
                float absRoll = Mathf.Abs(avatarRoll);
                float range = Mathf.Max(0.001f, rollFollowMaxAngle - rollFollowMinAngle);
                float followFactor = Mathf.Clamp01((absRoll - rollFollowMinAngle) / range);
                followFactor = followFactor * followFactor * (3f - 2f * followFactor);

                targetRoll = avatarRoll * rollFollowStrength * followFactor;
                sharpness = absRoll > rollFollowMaxAngle ? rollFollowCatchUpSharpness : rollFollowSharpness;
            }
        }

        float k = 1f - Mathf.Exp(-sharpness * Time.deltaTime);
        cameraRollAngle += Mathf.DeltaAngle(cameraRollAngle, targetRoll) * k;
        cameraRollAngle = Mathf.Repeat(cameraRollAngle + 180f, 360f) - 180f;

        if (Mathf.Abs(targetRoll) < 0.01f && Mathf.Abs(cameraRollAngle) < 0.05f)
            cameraRollAngle = 0f;
    }

    private bool TryGetAvatarRoll(out float rollAngle)
    {
        rollAngle = 0f;
        if (target == null) return false;

        Vector3 forward = target.forward;
        if (Mathf.Abs(Vector3.Dot(forward, Vector3.up)) > 0.95f) return false;

        Vector3 referenceUp = Vector3.ProjectOnPlane(Vector3.up, forward).normalized;
        if (referenceUp.sqrMagnitude < 0.0001f) return false;

        Vector3 up = target.up;
        rollAngle = Mathf.Atan2(
            Vector3.Dot(Vector3.Cross(referenceUp, up), forward),
            Vector3.Dot(referenceUp, up)) * Mathf.Rad2Deg;
        return true;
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
            Quaternion baseLook = Quaternion.LookRotation(toFocus);
            float rt = 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime);
            baseRotation = Quaternion.Slerp(baseRotation, baseLook, rt);

            UpdateRollFollow();

            Quaternion finalRotation = baseRotation;
            if (Mathf.Abs(cameraRollAngle) > 0.01f)
            {
                Vector3 camForward = baseRotation * Vector3.forward;
                finalRotation = Quaternion.AngleAxis(cameraRollAngle, camForward) * baseRotation;
            }
            transform.rotation = finalRotation;
        }

        float targetFov = baseFov;
        if (enableSpeedFov && swimmer != null) targetFov += speedFovAdd * Mathf.Clamp01(swimmer.Speed / fovSpeedReference);
        currentFov = Mathf.Lerp(currentFov, targetFov, 1f - Mathf.Exp(-3f * Time.deltaTime));
        cam.fieldOfView = currentFov;
    }
}
