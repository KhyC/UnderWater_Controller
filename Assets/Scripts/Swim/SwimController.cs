using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class SwimController : MonoBehaviour
{
    [Header("Nage")]
    [Tooltip("Vitesse de nage de base (right trigger à fond).")]
    [SerializeField, Min(0.1f)] private float swimSpeed = 4f;
    [Tooltip("Vitesse de recul (left trigger à l'arrêt).")]
    [SerializeField, Min(0.1f)] private float reverseSpeed = 1.5f;
    [Tooltip("Multiplicateur de vitesse en sprint (bouton sud maintenu).")]
    [SerializeField, Min(1f)] private float sprintMultiplier = 2f;
    [Tooltip("Réactivité de l'accélération de nage (plus grand = plus direct).")]
    [SerializeField, Min(0.1f)] private float swimResponse = 4f;
    [Tooltip("Décélération naturelle au relâchement (plus petit = plus de glisse).")]
    [SerializeField, Min(0.1f)] private float glideResponse = 0.8f;
    [Tooltip("Réactivité du frein (left trigger).")]
    [SerializeField, Min(0.1f)] private float brakeResponse = 6f;

    [Header("Rotation")]
    [Tooltip("Vitesse de pitch (degrés/seconde au stick à fond). Up = plonge.")]
    [SerializeField, Min(1f)] private float pitchSpeed = 90f;
    [Tooltip("Vitesse de roll (degrés/seconde au stick à fond).")]
    [SerializeField, Min(1f)] private float rollSpeed = 120f;
    [Tooltip("Inertie de la rotation (plus petit = plus d'inertie).")]
    [SerializeField, Min(0.1f)] private float rotationResponse = 8f;

    [Header("Inversions sticks")]
    [Tooltip("Inverser l'axe X du stick gauche (roll).")]
    [SerializeField] private bool invertLeftStickX = false;
    [Tooltip("Inverser l'axe Y du stick gauche (pitch).")]
    [SerializeField] private bool invertLeftStickY = false;

    [Header("Assistance caméra")]
    [Tooltip("Transform de la caméra. Si vide, utilise Camera.main.")]
    [SerializeField] private Transform cameraTransform;
    [Tooltip("Active l'assistance caméra (la caméra peut orienter l'avatar).")]
    [SerializeField] private bool enableCameraAssist = true;
    [Tooltip("Influence maximale de la caméra sur la direction (0 = désactivé).")]
    [SerializeField, Range(0f, 1f)] private float cameraSteerStrength = 1f;
    [Tooltip("Vitesse d'alignement caméra (degrés/seconde à influence maximale).")]
    [SerializeField, Min(1f)] private float cameraSteerSpeed = 120f;
    [Tooltip("Vitesse à partir de laquelle la caméra n'influence plus la direction.")]
    [SerializeField, Min(0.1f)] private float cameraSteerFullSpeed = 3f;

    [Header("Assistance environnement")]
    [Tooltip("Active l'assistance anti-mur (orientation + glissement).")]
    [SerializeField] private bool enableWallAvoid = true;
    [Tooltip("Active le guidage des ouvertures (vitesse uniquement). Désactivé par défaut.")]
    [SerializeField] private bool enableHoleGuidance = false;
    [Tooltip("Mask de collision utilisé par les capteurs.")]
    [SerializeField] private LayerMask envMask = ~0;
    [Tooltip("Portée des capteurs.")]
    [SerializeField, Min(0.1f)] private float envSenseDistance = 4f;
    [Tooltip("Distance d'activation de l'anti-mur.")]
    [SerializeField, Min(0.1f)] private float envAvoidDistance = 2.5f;
    [Tooltip("Distance de détection des ouvertures.")]
    [SerializeField, Min(0.1f)] private float envHoleDistance = 5f;
    [Tooltip("Ouverture du cône de capteurs.")]
    [SerializeField, Min(0.01f)] private float envCone = 0.6f;
    [Tooltip("Force de l'anti-mur (0 = désactivé).")]
    [SerializeField, Range(0f, 1f)] private float envAvoidStrength = 0.8f;
    [Tooltip("Force du guidage des ouvertures (0 = désactivé).")]
    [SerializeField, Range(0f, 1f)] private float envHoleStrength = 0.4f;
    [Tooltip("Vitesse de fermeture de référence pour l'anti-mur.")]
    [SerializeField, Min(0.1f)] private float envClosingSpeedRef = 3f;
    [Tooltip("Vitesse max de nudge d'orientation (degrés/seconde).")]
    [SerializeField, Min(1f)] private float envSteerSpeed = 90f;
    [Tooltip("Lissage temporel des pondérations/directions d'assistance.")]
    [SerializeField, Min(0.1f)] private float envSmooth = 3f;

    [Header("Wall U-turn")]
    [Tooltip("Déclenche automatiquement le demi-tour vertical + redressement à pleine vitesse sur un mur.")]
    [SerializeField] private bool enableWallUTurn = false;
    [Tooltip("Vitesse minimale pour déclencher le wall U-turn.")]
    [SerializeField, Min(0.1f)] private float wallUTurnMinSpeed = 3.5f;
    [Tooltip("Distance au mur pour déclencher le wall U-turn.")]
    [SerializeField, Min(0.1f)] private float wallUTurnDistance = 1.5f;
    [Tooltip("Direction du demi-tour : 1 = avant/plonge, -1 = arrière/monte.")]
    [SerializeField] private int wallUTurnDirection = 1;
    [Tooltip("Délai avant de pouvoir redéclencher un wall U-turn.")]
    [SerializeField, Min(0.1f)] private float wallUTurnCooldown = 1.5f;

    [Header("Limites & figures")]
    [Tooltip("Active les gestes de figures (barrel roll / looping).")]
    [SerializeField] private bool enableFlipGestures = true;
    [Tooltip("Active la limitation de l'angle de roll.")]
    [SerializeField] private bool enableRollClamp = true;
    [Tooltip("Active le redressement automatique du roll.")]
    [SerializeField] private bool enableRollAutoLevel = true;
    [Tooltip("Angle de roll maximal hors figures (0 = illimité).")]
    [SerializeField, Min(0f)] private float maxRollAngle = 90f;
    [Tooltip("Fenêtre max entre les deux flicks d'une figure.")]
    [SerializeField, Min(0.05f)] private float flipGestureDelay = 0.25f;
    [Tooltip("Durée d'un barrel roll / looping.")]
    [SerializeField, Min(0.1f)] private float flipDuration = 0.6f;
    [Tooltip("Durée du redressement roll après le 180° vertical du looping.")]
    [SerializeField, Min(0.05f)] private float flipLevelDuration = 0.35f;
    [Tooltip("Angle du looping vertical (défaut 180°).")]
    [SerializeField, Min(1f)] private float flipAngle = 180f;
    [Tooltip("Angle du barrel roll (défaut 360°).")]
    [SerializeField, Min(1f)] private float rollFlipAngle = 360f;
    [Tooltip("Délai sans input roll avant le redressement auto (0 = désactivé).")]
    [SerializeField, Min(0f)] private float rollAutoLevelDelay = 1.5f;
    [Tooltip("Vitesse de redressement du roll (degrés/seconde, 0 = désactivé).")]
    [SerializeField, Min(0f)] private float rollAutoLevelSpeed = 45f;

    private const float GestureThreshold = 0.7f;

    private Rigidbody body;
    private Vector3 angularVelocity;

    private float pitchInput;
    private float rollInput;
    private float throttle;
    private float brake;
    private bool sprintHeld;

    private int lastPitchDirection;
    private float lastPitchTime = -10f;
    private int lastRollDirection;
    private float lastRollTime = -10f;
    private float lastRollInputTime = -10f;

    private bool isFlipping;
    private float flipElapsed;
    private Quaternion flipStartRotation;
    private Vector3 flipLocalAxis;
    private float flipAngleSign = 1f;
    private bool flipVertical;
    private float flipLevelAngle;
    private Vector3 flipLevelAxis;
    private bool pendingWallUTurn;
    private float nextWallUTurnTime = -10f;

    private bool avoidActive;
    private Vector3 avoidDirection;
    private Vector3 avoidNormal;
    private float avoidWeight;
    private bool holeActive;
    private Vector3 holeDirection;
    private float holeWeight;
    private float nearestSurfaceDistance = float.MaxValue;
    private Vector3 nearestSurfaceNormal = Vector3.zero;

    public float Speed => body != null ? body.linearVelocity.magnitude : 0f;
    public Vector3 Velocity => body != null ? body.linearVelocity : Vector3.zero;
    public bool IsFlipping => isFlipping;
    public bool IsVerticalFlip => isFlipping && flipVertical;
    public bool AvoidActive => avoidActive;
    public float AvoidWeight => avoidWeight;
    public Vector3 AvoidNormal => avoidNormal;
    public float NearestSurfaceDistance => nearestSurfaceDistance;
    public Vector3 NearestSurfaceNormal => nearestSurfaceNormal;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.useGravity = false;
        body.freezeRotation = true;
        body.linearDamping = 0f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        pitchInput = SwimInput.ReadPitch(invertLeftStickY);
        rollInput = SwimInput.ReadRoll(invertLeftStickX);
        if (Mathf.Abs(rollInput) > 0.1f) lastRollInputTime = Time.time;
        throttle = SwimInput.ReadThrottle();
        brake = SwimInput.ReadBrake();
        sprintHeld = SwimInput.SprintHeld();

        if (pendingWallUTurn)
        {
            pendingWallUTurn = false;
            if (enableWallUTurn && !isFlipping) StartFlip(Vector3.right, wallUTurnDirection);
        }

        if (isFlipping)
        {
            UpdateFlip(dt);
            return;
        }

        DetectGestures();
        if (isFlipping)
        {
            UpdateFlip(dt);
            return;
        }

        Vector3 targetAngular = Vector3.ClampMagnitude(
            new Vector3(pitchInput * pitchSpeed, 0f, rollInput * rollSpeed), 720f);
        angularVelocity = Vector3.Lerp(angularVelocity, targetAngular, 1f - Mathf.Exp(-rotationResponse * dt));

        Quaternion rotation = body.rotation * Quaternion.Euler(angularVelocity * dt);

        SenseEnvironment(dt);
        ApplyCameraSteer(dt, ref rotation);
        ApplyEnvironmentSteer(dt, ref rotation);
        ClampRoll(ref rotation);
        AutoLevelRoll(dt, ref rotation);

        body.MoveRotation(rotation);
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        float sprintFactor = sprintHeld ? sprintMultiplier : 1f;

        Vector3 velocity = body.linearVelocity;
        float speed = velocity.magnitude;

        Vector3 targetVelocity = Vector3.zero;
        float response = glideResponse;

        if (throttle > 0.01f)
        {
            targetVelocity = body.transform.forward * (throttle * swimSpeed * sprintFactor);
            response = swimResponse;
        }
        else if (brake > 0.01f)
        {
            response = brakeResponse;
            if (speed > 0.05f) targetVelocity = Vector3.zero;
            else targetVelocity = -body.transform.forward * (brake * reverseSpeed);
        }

        if (targetVelocity.sqrMagnitude > 0.0001f)
        {
            if (holeActive && holeWeight > 0.001f)
            {
                Vector3 guided = holeDirection * targetVelocity.magnitude;
                targetVelocity = Vector3.Lerp(targetVelocity, guided, holeWeight * 0.6f);
            }
            else if (avoidActive && avoidWeight > 0.001f)
            {
                Vector3 deflected = avoidDirection * targetVelocity.magnitude;
                targetVelocity = Vector3.Lerp(targetVelocity, deflected, avoidWeight * 0.6f);
            }
        }

        float t = 1f - Mathf.Exp(-response * dt);
        body.linearVelocity = Vector3.Lerp(velocity, targetVelocity, t);

        if (avoidActive)
        {
            float intoNormal = Vector3.Dot(body.linearVelocity, avoidNormal);
            if (intoNormal < 0f) body.linearVelocity -= avoidNormal * intoNormal;
        }
    }

    private void ApplyCameraSteer(float dt, ref Quaternion rotation)
    {
        if (!enableCameraAssist || throttle < 0.01f || cameraSteerStrength <= 0f) return;

        Transform cam = cameraTransform;
        if (cam == null && Camera.main != null) cam = Camera.main.transform;
        if (cam == null) return;

        float speedFactor = Mathf.Clamp01(Speed / cameraSteerFullSpeed);
        float influence = cameraSteerStrength * (1f - speedFactor);
        if (influence < 0.001f) return;

        Quaternion delta = Quaternion.FromToRotation(rotation * Vector3.forward, cam.forward);
        delta.ToAngleAxis(out float angle, out Vector3 axis);
        if (angle < 0.01f) return;

        float step = Mathf.Min(angle, cameraSteerSpeed * influence * dt);
        rotation = Quaternion.AngleAxis(step, axis) * rotation;
    }

    private void SenseEnvironment(float dt)
    {
        float targetAvoidWeight = 0f;
        float targetHoleWeight = 0f;
        Vector3 targetAvoidDirection = avoidDirection;
        Vector3 targetAvoidNormal = avoidNormal;
        Vector3 targetHoleDirection = holeDirection;
        float nearestSurface = float.MaxValue;
        nearestSurfaceDistance = float.MaxValue;
        nearestSurfaceNormal = Vector3.zero;

        bool sensing = (enableWallAvoid || enableHoleGuidance) && (throttle > 0.01f || Speed > 0.2f);

        if (sensing)
        {
            Vector3 f = body.transform.forward;
            Vector3 r = body.transform.right;
            Vector3 u = body.transform.up;
            Vector3 origin = body.transform.position;

            float nearest = float.MaxValue;
            RaycastHit nearestHit = default;
            bool anyBlocked = false;
            Vector3 freeSum = Vector3.zero;
            int freeCount = 0;
            int total = 0;

            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    Vector3 dir = (f + r * (x * envCone) + u * (y * envCone)).normalized;
                    total++;

                    if (CastFree(origin, dir, envSenseDistance, out RaycastHit hit))
                    {
                        anyBlocked = true;
                        if (hit.distance < nearest)
                        {
                            nearest = hit.distance;
                            nearestHit = hit;
                            nearestSurface = hit.distance;
                            nearestSurfaceDistance = hit.distance;
                            nearestSurfaceNormal = hit.normal;
                        }
                    }
                    else
                    {
                        freeSum += dir;
                        freeCount++;
                    }
                }
            }

            float avoidThreshold = avoidActive ? envAvoidDistance * 1.25f : envAvoidDistance;

            if (enableWallAvoid && anyBlocked && nearest <= avoidThreshold)
            {
                Vector3 normal = nearestHit.normal;
                float closing = -Vector3.Dot(body.linearVelocity, normal);

                if (closing > 0.05f)
                {
                    float proximity = 1f - Mathf.Clamp01(nearest / envAvoidDistance);
                    float closingFactor = Mathf.Clamp01(closing / envClosingSpeedRef);
                    targetAvoidWeight = envAvoidStrength * proximity * closingFactor;

                    Vector3 velocity = body.linearVelocity;
                    Vector3 tangent = velocity - normal * Vector3.Dot(velocity, normal);

                    if (tangent.sqrMagnitude > 0.01f)
                    {
                        targetAvoidDirection = tangent.normalized;
                    }
                    else
                    {
                        bool leftFree = !CastFree(origin, (f - r * envCone).normalized, envSenseDistance, out _);
                        bool rightFree = !CastFree(origin, (f + r * envCone).normalized, envSenseDistance, out _);
                        targetAvoidDirection = leftFree && !rightFree ? -r : r;
                    }
                    targetAvoidNormal = normal;
                }
            }

            if (enableHoleGuidance && anyBlocked && freeCount > 0 && freeCount < total)
            {
                Vector3 center = freeSum.normalized;
                if (Vector3.Dot(center, f) > 0.5f)
                {
                    float proximity = 1f - Mathf.Clamp01(nearest / envHoleDistance);
                    targetHoleWeight = envHoleStrength * proximity;
                    targetHoleDirection = center;
                }
            }
        }

        float k = 1f - Mathf.Exp(-envSmooth * dt);
        avoidWeight = Mathf.Lerp(avoidWeight, targetAvoidWeight, k);
        holeWeight = Mathf.Lerp(holeWeight, targetHoleWeight, k);

        if (targetAvoidWeight > 0.001f)
        {
            avoidDirection = SmoothDirection(avoidDirection, targetAvoidDirection, k);
            avoidNormal = SmoothDirection(avoidNormal, targetAvoidNormal, k);
        }
        if (targetHoleWeight > 0.001f)
            holeDirection = SmoothDirection(holeDirection, targetHoleDirection, k);

        avoidActive = avoidWeight > 0.01f;
        holeActive = holeWeight > 0.01f;

        if (enableWallUTurn && !isFlipping && Time.time >= nextWallUTurnTime
            && targetAvoidWeight > 0.01f && nearestSurface <= wallUTurnDistance && Speed >= wallUTurnMinSpeed)
        {
            nextWallUTurnTime = Time.time + wallUTurnCooldown;
            pendingWallUTurn = true;
        }
    }

    private static Vector3 SmoothDirection(Vector3 current, Vector3 target, float k)
    {
        if (target.sqrMagnitude < 0.0001f) return current;
        if (current.sqrMagnitude < 0.0001f) return target;
        return Vector3.Lerp(current, target, k).normalized;
    }

    private bool CastFree(Vector3 origin, Vector3 direction, float maxDistance, out RaycastHit hit)
    {
        hit = default;
        Vector3 current = origin;
        float remaining = maxDistance;

        for (int i = 0; i < 3; i++)
        {
            if (!Physics.Raycast(current, direction, out RaycastHit h, remaining, envMask, QueryTriggerInteraction.Ignore))
                return false;

            if (h.collider != null && h.collider.transform.IsChildOf(transform))
            {
                float advance = h.distance + 0.05f;
                current += direction * advance;
                remaining -= advance;
                if (remaining <= 0f) return false;
                continue;
            }

            hit = h;
            return true;
        }

        return false;
    }

    private void ApplyEnvironmentSteer(float dt, ref Quaternion rotation)
    {
        if (!avoidActive || avoidWeight <= 0.001f) return;

        Quaternion delta = Quaternion.FromToRotation(rotation * Vector3.forward, avoidDirection);
        delta.ToAngleAxis(out float angle, out Vector3 axis);
        if (angle < 0.01f) return;

        float step = Mathf.Min(angle, envSteerSpeed * avoidWeight * dt);
        rotation = Quaternion.AngleAxis(step, axis) * rotation;
    }

    private void DetectGestures()
    {
        if (!enableFlipGestures) return;

        int pitchDirection = DirectionFromInput(pitchInput);
        if (pitchDirection != 0 && pitchDirection != lastPitchDirection)
        {
            if (lastPitchDirection != 0 && Time.time - lastPitchTime <= flipGestureDelay)
                RequestFlip(Vector3.right, pitchDirection);
            lastPitchDirection = pitchDirection;
            lastPitchTime = Time.time;
        }

        int rollDirection = DirectionFromInput(rollInput);
        if (rollDirection != 0 && rollDirection != lastRollDirection)
        {
            if (lastRollDirection != 0 && Time.time - lastRollTime <= flipGestureDelay)
                RequestFlip(Vector3.forward, rollDirection);
            lastRollDirection = rollDirection;
            lastRollTime = Time.time;
        }
    }

    private static int DirectionFromInput(float input)
    {
        if (input > GestureThreshold) return 1;
        if (input < -GestureThreshold) return -1;
        return 0;
    }

    private void RequestFlip(Vector3 localAxis, int direction)
    {
        if (!enableFlipGestures) return;
        StartFlip(localAxis, direction);
    }

    private void StartFlip(Vector3 localAxis, int direction)
    {
        if (isFlipping) return;
        isFlipping = true;
        flipElapsed = 0f;
        flipStartRotation = body.rotation;
        flipLocalAxis = localAxis;
        flipAngleSign = direction;
        flipVertical = localAxis == Vector3.right;
        flipLevelAngle = 0f;

        if (flipVertical)
        {
            Quaternion finalRotation = flipStartRotation * Quaternion.AngleAxis(flipAngle * direction, localAxis);
            if (TryGetRollAngle(finalRotation, out float rollAngle, out _))
            {
                flipLevelAngle = -rollAngle;
                flipLevelAxis = finalRotation * Vector3.forward;
            }
        }

        angularVelocity = Vector3.zero;
        avoidActive = false;
        avoidWeight = 0f;
        avoidDirection = Vector3.zero;
        holeActive = false;
        holeWeight = 0f;
        holeDirection = Vector3.zero;
        lastPitchDirection = 0;
        lastRollDirection = 0;
    }

    private void UpdateFlip(float dt)
    {
        flipElapsed += dt;

        float levelDuration = flipVertical && Mathf.Abs(flipLevelAngle) > 0.01f ? flipLevelDuration : 0f;
        float pitchT = Mathf.Clamp01(flipElapsed / flipDuration);
        float angle = flipVertical ? flipAngle : rollFlipAngle;
        Quaternion rotation = flipStartRotation * Quaternion.AngleAxis(angle * flipAngleSign * pitchT, flipLocalAxis);

        if (levelDuration > 0f)
        {
            float levelT = Mathf.Clamp01((flipElapsed - flipDuration) / levelDuration);
            levelT = levelT * levelT * (3f - 2f * levelT);
            rotation = Quaternion.AngleAxis(flipLevelAngle * levelT, flipLevelAxis) * rotation;
        }

        body.MoveRotation(rotation);

        if (flipElapsed >= flipDuration + levelDuration) isFlipping = false;
    }

    private void ClampRoll(ref Quaternion rotation)
    {
        if (!enableRollClamp || maxRollAngle <= 0f) return;
        if (!TryGetRollAngle(rotation, out float rollAngle, out Vector3 forward)) return;

        float excess = Mathf.Abs(rollAngle) - maxRollAngle;
        if (excess <= 0f) return;

        float correction = -Mathf.Sign(rollAngle) * excess;
        rotation = Quaternion.AngleAxis(correction, forward) * rotation;
    }

    private void AutoLevelRoll(float dt, ref Quaternion rotation)
    {
        if (!enableRollAutoLevel || rollAutoLevelDelay <= 0f || rollAutoLevelSpeed <= 0f) return;
        if (Time.time - lastRollInputTime < rollAutoLevelDelay) return;
        if (!TryGetRollAngle(rotation, out float rollAngle, out Vector3 forward)) return;
        if (Mathf.Abs(rollAngle) < 0.5f) return;

        float step = Mathf.Min(Mathf.Abs(rollAngle), rollAutoLevelSpeed * dt);
        float correction = -Mathf.Sign(rollAngle) * step;
        rotation = Quaternion.AngleAxis(correction, forward) * rotation;
    }

    private bool TryGetRollAngle(Quaternion rotation, out float rollAngle, out Vector3 forward)
    {
        rollAngle = 0f;
        forward = rotation * Vector3.forward;
        if (Mathf.Abs(Vector3.Dot(forward, Vector3.up)) > 0.95f) return false;

        Vector3 referenceUp = Vector3.ProjectOnPlane(Vector3.up, forward).normalized;
        if (referenceUp.sqrMagnitude < 0.0001f) return false;

        Vector3 up = rotation * Vector3.up;
        rollAngle = Mathf.Atan2(
            Vector3.Dot(Vector3.Cross(referenceUp, up), forward),
            Vector3.Dot(referenceUp, up)) * Mathf.Rad2Deg;
        return true;
    }
}
